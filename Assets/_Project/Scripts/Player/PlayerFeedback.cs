using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.Rendering;

namespace GooGlory
{
    /// <summary>
    /// Juice for one hunter: dodge trail, dust puffs, controller rumble, and hit feedback
    /// (rumble + camera shake + hit-stop). Everything is built in code from placeholder materials,
    /// and every number comes from the shared PlayerTuning asset.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    public class PlayerFeedback : MonoBehaviour
    {
        [SerializeField, Tooltip("Unlit material for trail and dust (Sprites/Default). Falls back to a runtime material if empty.")]
        Material effectMaterial;

        static Texture2D softCircle;

        PlayerController controller;
        PlayerHealth health;
        PlayerInput input;

        TrailRenderer trail;
        ParticleSystem dust;
        Material fallbackMat;
        Material dustMat;

        GameObject swingGo;
        Mesh swingMesh;
        Material swingMat;
        float swingHideAt;

        Gamepad rumblePad;
        bool lightBarApplied;
        bool rumbling;
        float rumbleEnd;

        void Awake()
        {
            controller = GetComponent<PlayerController>();
            health = GetComponent<PlayerHealth>();
            input = GetComponent<PlayerInput>();
            BuildTrail();
            BuildDust();
            BuildSwing();
        }

        void OnEnable()
        {
            controller.DodgeStarted += OnDodgeStarted;
            controller.DodgeEnded += OnDodgeEnded;
            controller.AttackActiveStarted += OnAttackActive;
            controller.AttackEnded += OnAttackEnded;
            controller.MeleeHitLanded += OnMeleeHit;
            controller.Downed += OnDowned;
            controller.Revived += OnRevived;
            controller.Launched += OnLaunched;
            controller.LaunchFailed += OnLaunchFailed;
            if (health != null) health.Damaged += OnDamaged;
        }

        void OnDisable()
        {
            controller.DodgeStarted -= OnDodgeStarted;
            controller.DodgeEnded -= OnDodgeEnded;
            controller.AttackActiveStarted -= OnAttackActive;
            controller.AttackEnded -= OnAttackEnded;
            controller.MeleeHitLanded -= OnMeleeHit;
            controller.Downed -= OnDowned;
            controller.Revived -= OnRevived;
            controller.Launched -= OnLaunched;
            controller.LaunchFailed -= OnLaunchFailed;
            if (health != null) health.Damaged -= OnDamaged;
            StopRumble();
            ResetLightBar();
        }

        void OnDestroy()
        {
            if (dustMat != null) Destroy(dustMat);
            if (swingMat != null) Destroy(swingMat);
            if (swingMesh != null) Destroy(swingMesh);
            if (fallbackMat != null) Destroy(fallbackMat);
        }

        void Update()
        {
            if (!lightBarApplied) ApplyLightBar();   // after the controller has picked its color
            if (rumbling && Time.unscaledTime >= rumbleEnd) StopRumble();
            if (swingGo.activeSelf && Time.time >= swingHideAt) swingGo.SetActive(false);
        }

        // ---------- events ----------

        void OnDodgeStarted()
        {
            var t = controller.Tuning;

            Color c = controller.BaseColor;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(c, 0f), new GradientColorKey(c, 1f) },
                new[] { new GradientAlphaKey(0.7f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.Clear();
            trail.colorGradient = g;
            trail.time = Mathf.Max(0.01f, t.trailTime);
            trail.emitting = t.trailTime > 0f;

            EmitDust(t.dustBurstStart);
            Rumble(t.dodgeRumbleLow, t.dodgeRumbleHigh, t.dodgeRumbleDuration);
        }

        void OnDodgeEnded()
        {
            trail.emitting = false;   // existing trail fades out on its own
            EmitDust(controller.Tuning.dustBurstEnd);
        }

        void OnDamaged(DamageInfo info)
        {
            var t = controller.Tuning;
            Rumble(t.hitRumbleLow, t.hitRumbleHigh, t.hitRumbleDuration);
            IsometricCameraRig.Shake(t.hitShakeAmplitude * info.shakeMultiplier, t.hitShakeDuration);
            HitStop.Freeze(t.hitStopDuration * info.hitStopMultiplier);
        }

        void OnAttackActive()
        {
            var t = controller.Tuning;
            RebuildSwingMesh(t.attackRange, t.attackArcDegrees);
            swingGo.SetActive(true);
            swingHideAt = Time.time + t.attackActive + 0.06f;
        }

        void OnAttackEnded() => swingGo.SetActive(false);

        /// <summary>The hunter's swing connected: small freeze, shake, and rumble so hits feel solid.</summary>
        void OnMeleeHit(int hits)
        {
            var t = controller.Tuning;
            HitStop.Freeze(t.attackHitStop);
            IsometricCameraRig.Shake(t.attackShake, 0.12f);
            Rumble(0.2f, 0.4f, 0.08f);
        }

        void OnDowned() => Rumble(0.8f, 0.8f, 0.4f);
        void OnRevived() => Rumble(0.3f, 0.3f, 0.2f);

        void OnLaunched(Reaction reaction)
        {
            IsometricCameraRig.Shake(controller.Tuning.launchShake, 0.08f);
            Rumble(0.15f, 0.3f, 0.07f);
        }

        void OnLaunchFailed() => Rumble(0.05f, 0.05f, 0.04f);

        // ---------- PlayStation light bar ----------

        /// <summary>DualShock 4 / DualSense light bars take the hunter's color, so players can tell pads apart.</summary>
        void ApplyLightBar()
        {
            lightBarApplied = true;
            foreach (var d in input.devices)
                if (d is DualShockGamepad ds && ds.added) ds.SetLightBarColor(controller.BaseColor);
        }

        void ResetLightBar()
        {
            if (!lightBarApplied || input == null) return;
            lightBarApplied = false;
            foreach (var d in input.devices)
                if (d is DualShockGamepad ds && ds.added) ds.SetLightBarColor(new Color(0f, 0.25f, 1f));
        }

        // ---------- rumble ----------

        /// <summary>Vibrates this hunter's controller (no-op on keyboard).</summary>
        public void Rumble(float low, float high, float duration)
        {
            if ((low <= 0f && high <= 0f) || duration <= 0f) return;

            Gamepad pad = null;
            foreach (var d in input.devices)
                if (d is Gamepad g) { pad = g; break; }
            if (pad == null) return;

            pad.SetMotorSpeeds(low, high);
            rumblePad = pad;
            rumbling = true;
            rumbleEnd = Time.unscaledTime + duration;
        }

        void StopRumble()
        {
            if (!rumbling) return;
            rumbling = false;
            if (rumblePad != null) rumblePad.SetMotorSpeeds(0f, 0f);
        }

        // ---------- effect construction ----------

        Material EffectMat()
        {
            if (effectMaterial != null) return effectMaterial;
            if (fallbackMat == null) fallbackMat = new Material(Shader.Find("Sprites/Default"));
            return fallbackMat;
        }

        void BuildTrail()
        {
            var go = new GameObject("DodgeTrail");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.6f, 0f);

            trail = go.AddComponent<TrailRenderer>();
            trail.emitting = false;
            trail.minVertexDistance = 0.05f;
            trail.numCapVertices = 4;
            trail.widthMultiplier = 0.7f;
            trail.widthCurve = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(1f, 0f));
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            trail.sharedMaterial = EffectMat();
        }

        void BuildDust()
        {
            var go = new GameObject("DodgeDust");
            go.transform.SetParent(transform, false);
            dust = go.AddComponent<ParticleSystem>();

            var main = dust.main;
            main.loop = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = 0.4f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.6f);
            main.startColor = new Color(0.85f, 0.8f, 0.7f, 0.8f);
            main.gravityModifier = -0.05f;   // drift upward slightly
            main.maxParticles = 80;

            var emission = dust.emission;
            emission.enabled = false;        // we only Emit() bursts manually

            var shape = dust.shape;          // flat ring on the ground, spreading outward
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.3f;
            shape.rotation = new Vector3(-90f, 0f, 0f);

            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0.8f, 0f), new GradientAlphaKey(0f, 1f) });
            var col = dust.colorOverLifetime;
            col.enabled = true;
            col.color = grad;

            var sol = dust.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 0.5f), new Keyframe(1f, 1.4f)));

            dustMat = new Material(EffectMat()) { mainTexture = GetSoftCircle() };
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = dustMat;
            pr.shadowCastingMode = ShadowCastingMode.Off;
            pr.receiveShadows = false;

            dust.Clear();
        }

        void BuildSwing()
        {
            swingGo = new GameObject("SwingFX");
            swingGo.transform.SetParent(transform, false);
            swingGo.transform.localPosition = new Vector3(0f, 0.1f, 0f);

            swingMesh = new Mesh { name = "SwingArc" };
            swingGo.AddComponent<MeshFilter>().sharedMesh = swingMesh;

            swingMat = new Material(EffectMat()) { color = new Color(1f, 1f, 1f, 0.45f) };
            var mr = swingGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = swingMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            swingGo.SetActive(false);
        }

        /// <summary>Flat fan on the ground matching the real hit arc.</summary>
        void RebuildSwingMesh(float range, float arcDegrees)
        {
            const int segments = 20;
            var verts = new Vector3[segments + 2];
            var tris = new int[segments * 3];
            float half = arcDegrees * 0.5f * Mathf.Deg2Rad;

            verts[0] = Vector3.zero;
            for (int i = 0; i <= segments; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)segments);
                verts[i + 1] = new Vector3(Mathf.Sin(a) * range, 0f, Mathf.Cos(a) * range);
            }
            for (int i = 0; i < segments; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = i + 2;
            }

            swingMesh.Clear();
            swingMesh.vertices = verts;
            swingMesh.triangles = tris;
            swingMesh.RecalculateBounds();
        }

        void EmitDust(int count)
        {
            if (dust == null || count <= 0) return;
            dust.transform.position = transform.position + Vector3.up * 0.05f;
            dust.Emit(count);
        }

        static Texture2D GetSoftCircle()
        {
            if (softCircle != null) return softCircle;

            const int size = 32;
            softCircle = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "SoftCircle",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                    float a = Mathf.Clamp01(1f - d);
                    softCircle.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            softCircle.Apply();
            return softCircle;
        }
    }
}
