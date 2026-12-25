using UnityEngine;

namespace GooGlory
{
    public enum TetherMode
    {
        Off,
        /// <summary>Rubber-band pull-back near the limit, plus a hard stop.</summary>
        Soft,
        /// <summary>Hunters simply can't move further apart than one screen.</summary>
        Hard
    }

    /// <summary>
    /// Fixed-angle isometric camera. The rotation never changes at runtime; the rig only
    /// translates to frame all active players, zooms to fit them, shakes on request, and can
    /// stay inside an arena rectangle. It also enforces the co-op tether (max separation = one screen).
    /// Hierarchy: CameraRig (this) > Main Camera.
    /// </summary>
    [DisallowMultipleComponent]
    public class IsometricCameraRig : MonoBehaviour
    {
        public static IsometricCameraRig Instance { get; private set; }
        const float DefaultYaw = 45f;

        [SerializeField] Camera cam;

        [Header("Fixed angle")]
        [SerializeField] float yaw = 45f;
        [SerializeField, Tooltip("35.264 = true isometric. Use 30 for a 'game isometric' look.")]
        float pitch = 35.264f;
        [SerializeField] float distance = 40f;

        [Header("Follow")]
        [SerializeField] float followSmoothTime = 0.15f;
        [SerializeField, Tooltip("Where the camera looks when no hunters are in the scene.")]
        Vector3 fallbackFocus = Vector3.zero;

        [Header("Zoom to fit players")]
        [SerializeField] float minOrthoSize = 7f;
        [SerializeField] float maxOrthoSize = 13f;
        [SerializeField, Tooltip("Extra world-units of margin around the outermost hunter.")]
        float edgePadding = 3.5f;
        [SerializeField] float zoomSmoothTime = 0.3f;

        [Header("Co-op tether (hunters can't leave the screen)")]
        [SerializeField, Tooltip("Off / Soft (rubber-band then hard stop) / Hard (hard stop only).")]
        TetherMode tetherMode = TetherMode.Soft;
        [SerializeField, Tooltip("Soft only: how far (world units) before the hard limit the pull-back starts.")]
        float softBand = 3f;
        [SerializeField, Tooltip("Soft only: pull-back strength per second. Higher = stiffer.")]
        float softPull = 8f;

        [Header("Arena bounds (camera never shows past the arena edge)")]
        [SerializeField] bool useArenaBounds;
        [SerializeField, Tooltip("Arena corner in world X/Z.")] Vector2 arenaMin = new Vector2(-50f, -50f);
        [SerializeField, Tooltip("Arena corner in world X/Z.")] Vector2 arenaMax = new Vector2(50f, 50f);

        [Header("Shake")]
        [SerializeField, Range(0f, 1f), Tooltip("Accessibility: global multiplier for camera shake.")]
        float shakeIntensity = 1f;
        [SerializeField] float shakeFrequency = 35f;

        Vector3 followVel;
        float zoomVel;
        float shakeAmp, shakeDuration, shakeTimeLeft;

        public float Yaw => yaw;
        public Camera Camera => cam;
        public TetherMode Tether { get => tetherMode; set => tetherMode = value; }
        float AspectRatio => cam != null ? cam.aspect : 16f / 9f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        /// <summary>Converts a 2D input vector (x = right, y = up-screen) to a world-space ground direction.</summary>
        public static Vector3 ToWorld(Vector2 input)
        {
            float y = Instance != null ? Instance.yaw : DefaultYaw;
            return Quaternion.Euler(0f, y, 0f) * new Vector3(input.x, 0f, input.y);
        }

        /// <summary>Camera shake hook for combat. Amplitude is in world units; safe to call with no camera in the scene.</summary>
        public static void Shake(float amplitude, float duration)
        {
            if (Instance != null) Instance.AddShake(amplitude, duration);
        }

        /// <summary>Limits the camera to an arena rectangle (world X/Z). Used by the sandbox builder.</summary>
        public void SetArenaBounds(Vector2 min, Vector2 max)
        {
            arenaMin = min;
            arenaMax = max;
            useArenaBounds = true;
        }

        void Awake()
        {
            Instance = this;
            if (cam == null) cam = GetComponentInChildren<Camera>();
            if (cam == null)
            {
                Debug.LogError("IsometricCameraRig needs a Camera as a child object.", this);
                enabled = false;
                return;
            }
            ApplyRigPose();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            cam.orthographicSize = ComputeOrthoSize();
            transform.position = ClampFocusToArena(ComputeFocus(), cam.orthographicSize);
        }

        /// <summary>Applies the fixed rotation and places the camera behind the rig. Safe in edit mode.</summary>
        [ContextMenu("Apply Camera Pose")]
        public void ApplyRigPose()
        {
            if (cam == null) cam = GetComponentInChildren<Camera>();
            if (cam == null) return;

            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
            cam.orthographic = true;
            cam.transform.localPosition = new Vector3(0f, 0f, -distance);
            cam.transform.localRotation = Quaternion.identity;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = distance + 80f;
        }

        void LateUpdate()
        {
            Vector3 target = ClampFocusToArena(ComputeFocus(), cam.orthographicSize);
            transform.position = Vector3.SmoothDamp(transform.position, target, ref followVel, followSmoothTime);
            cam.orthographicSize = Mathf.SmoothDamp(cam.orthographicSize, ComputeOrthoSize(), ref zoomVel, zoomSmoothTime);
            ApplyShake();
        }

        // ---------------- framing ----------------

        Vector3 ComputeFocus()
        {
            var players = PlayerController.All;
            if (players.Count == 0) return fallbackFocus;

            var b = new Bounds(players[0].transform.position, Vector3.zero);
            for (int i = 1; i < players.Count; i++) b.Encapsulate(players[i].transform.position);
            return b.center;
        }

        float ComputeOrthoSize()
        {
            var players = PlayerController.All;
            if (players.Count < 2) return minOrthoSize;

            Quaternion inv = Quaternion.Inverse(Quaternion.Euler(pitch, yaw, 0f));
            Vector3 focus = ComputeFocus();
            float extX = 0f, extY = 0f;
            foreach (var p in players)
            {
                Vector3 local = inv * (p.transform.position + Vector3.up - focus);
                extX = Mathf.Max(extX, Mathf.Abs(local.x));
                extY = Mathf.Max(extY, Mathf.Abs(local.y));
            }
            float needed = Mathf.Max(extY, extX / AspectRatio) + edgePadding;
            return Mathf.Clamp(needed, minOrthoSize, maxOrthoSize);
        }

        // ---------------- arena bounds ----------------

        /// <summary>
        /// The visible ground area of this camera is a rectangle rotated by yaw. We keep its world-axis
        /// bounding box inside the arena (conservative, so no empty space is ever shown).
        /// If the arena is smaller than the view, the camera just centers on it.
        /// </summary>
        Vector3 ClampFocusToArena(Vector3 focus, float orthoSize)
        {
            if (!useArenaBounds) return focus;

            float halfWidth = orthoSize * AspectRatio;
            float halfDepth = orthoSize / Mathf.Max(0.1f, Mathf.Sin(pitch * Mathf.Deg2Rad));
            float rad = yaw * Mathf.Deg2Rad;
            float c = Mathf.Abs(Mathf.Cos(rad)), s = Mathf.Abs(Mathf.Sin(rad));
            float hx = halfWidth * c + halfDepth * s;
            float hz = halfWidth * s + halfDepth * c;

            focus.x = ClampRange(focus.x, arenaMin.x + hx, arenaMax.x - hx);
            focus.z = ClampRange(focus.z, arenaMin.y + hz, arenaMax.y - hz);
            return focus;
        }

        static float ClampRange(float v, float lo, float hi) =>
            lo > hi ? (lo + hi) * 0.5f : Mathf.Clamp(v, lo, hi);

        // ---------------- co-op tether ----------------

        /// <summary>
        /// Returns where <paramref name="mover"/> is allowed to be so that all hunters still fit in one
        /// max-zoom screen. Only the mover is pushed back, so a hunter standing still is never dragged.
        /// Works in camera space so it doesn't depend on the camera's smoothing.
        /// </summary>
        public Vector3 ConstrainToFrame(PlayerController mover, Vector3 pos, float dt)
        {
            if (tetherMode == TetherMode.Off) return pos;

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Quaternion inv = Quaternion.Inverse(rot);

            // Screen-space bounds of everyone else.
            bool any = false;
            float minX = 0f, maxX = 0f, minY = 0f, maxY = 0f;
            foreach (var o in PlayerController.All)
            {
                if (o == mover) continue;
                Vector3 l = inv * o.transform.position;
                if (!any) { minX = maxX = l.x; minY = maxY = l.y; any = true; }
                else
                {
                    minX = Mathf.Min(minX, l.x); maxX = Mathf.Max(maxX, l.x);
                    minY = Mathf.Min(minY, l.y); maxY = Mathf.Max(maxY, l.y);
                }
            }
            if (!any) return pos;

            // Largest spread that still fits at max zoom (matches ComputeOrthoSize).
            float spanY = 2f * Mathf.Max(0.5f, maxOrthoSize - edgePadding);
            float spanX = spanY * AspectRatio;

            Vector3 p = pos;
            if (tetherMode == TetherMode.Soft && dt > 0f)
            {
                Vector3 inner = ClampSpan(p, rot, inv, minX, maxX, minY, maxY,
                    Mathf.Max(0.5f, spanX - softBand), Mathf.Max(0.5f, spanY - softBand));
                p = Vector3.Lerp(p, inner, 1f - Mathf.Exp(-softPull * dt));
            }
            return ClampSpan(p, rot, inv, minX, maxX, minY, maxY, spanX, spanY);
        }

        static Vector3 ClampSpan(Vector3 p, Quaternion rot, Quaternion inv,
            float minX, float maxX, float minY, float maxY, float spanX, float spanY)
        {
            Vector3 l = inv * p;
            float nx = ClampRange(l.x, maxX - spanX, minX + spanX);
            float ny = ClampRange(l.y, maxY - spanY, minY + spanY);
            if (Mathf.Approximately(nx, l.x) && Mathf.Approximately(ny, l.y)) return p;

            // Put the corrected screen position back onto the player's ground plane.
            Vector3 a = rot * new Vector3(nx, ny, 0f);
            Vector3 f = rot * Vector3.forward;
            float z = (p.y - a.y) / f.y;
            return a + f * z;
        }

        // ---------------- shake ----------------

        void AddShake(float amplitude, float duration)
        {
            if (amplitude <= 0f || duration <= 0f) return;
            float current = shakeTimeLeft > 0f ? shakeAmp * (shakeTimeLeft / shakeDuration) : 0f;
            if (amplitude < current) return;   // don't let a weak shake cut a strong one short
            shakeAmp = amplitude;
            shakeDuration = duration;
            shakeTimeLeft = duration;
        }

        void ApplyShake()
        {
            Vector2 offset = Vector2.zero;
            if (shakeTimeLeft > 0f && shakeDuration > 0f)
            {
                shakeTimeLeft -= Time.unscaledDeltaTime;   // unscaled so shake still plays during hit-stop
                float k = Mathf.Max(0f, shakeTimeLeft) / shakeDuration;
                float amp = shakeAmp * k * shakeIntensity;
                float t = Time.unscaledTime * shakeFrequency;
                offset = new Vector2(
                    (Mathf.PerlinNoise(t, 0.37f) - 0.5f) * 2f,
                    (Mathf.PerlinNoise(0.91f, t) - 0.5f) * 2f) * amp;
            }
            cam.transform.localPosition = new Vector3(offset.x, offset.y, -distance);
        }

        void OnDrawGizmosSelected()
        {
            if (!useArenaBounds) return;
            Gizmos.color = Color.yellow;
            Vector3 c = new Vector3((arenaMin.x + arenaMax.x) * 0.5f, 0f, (arenaMin.y + arenaMax.y) * 0.5f);
            Vector3 s = new Vector3(arenaMax.x - arenaMin.x, 0.1f, arenaMax.y - arenaMin.y);
            Gizmos.DrawWireCube(c, s);
        }
    }
}
