using UnityEngine;
using UnityEngine.InputSystem;

namespace GooGlory
{
    /// <summary>
    /// Live tuning panel (F2): sliders for the shared PlayerTuning asset, plus a dodge timeline showing
    /// startup / i-frames / recovery / cooldown with a playhead for each hunter.
    /// In the editor, edits are written to the asset (marked dirty). Use "Revert" to undo this session's edits.
    /// </summary>
    public class TuningPanel : MonoBehaviour
    {
        const float PanelWidth = 400f;

        /// <summary>True while the mouse is over the open panel, so clicks on it don't trigger attacks.</summary>
        public static bool PointerOverUi { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => PointerOverUi = false;

        static Rect PanelRect() => new Rect(Screen.width - PanelWidth - 10f, 10f, PanelWidth, Screen.height - 20f);

        public PlayerTuning tuning;
        [SerializeField] bool visible;

        PlayerTuning snapshotTarget;
        string snapshot;
        Vector2 scroll;
        GUIStyle small, richSmall, header;

        static readonly Color StartupCol = new Color(0.55f, 0.55f, 0.6f);
        static readonly Color IFrameCol = new Color(0.4f, 0.9f, 1f);
        static readonly Color RecoveryCol = new Color(1f, 0.6f, 0.25f);
        static readonly Color CooldownCol = new Color(0.25f, 0.25f, 0.3f);

        PlayerTuning Active
        {
            get
            {
                if (tuning != null) return tuning;
                return PlayerController.All.Count > 0 ? PlayerController.All[0].Tuning : null;
            }
        }

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f2Key.wasPressedThisFrame) visible = !visible;

            var mouse = Mouse.current;
            if (visible && mouse != null)
            {
                Vector2 m = mouse.position.ReadValue();
                PointerOverUi = PanelRect().Contains(new Vector2(m.x, Screen.height - m.y));   // GUI space has y pointing down
            }
            else PointerOverUi = false;

            var t = Active;
            if (t != null && t != snapshotTarget)
            {
                snapshotTarget = t;
                snapshot = JsonUtility.ToJson(t);   // values at Play start, for "Revert"
            }
        }

        void OnGUI()
        {
            var t = Active;
            if (!visible || t == null) return;
            small ??= new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };

            GUILayout.BeginArea(PanelRect(), GUI.skin.box);
            scroll = GUILayout.BeginScrollView(scroll);

            GUILayout.Label("TUNING  (F2 to hide)");
            GUILayout.Label("Edits apply instantly to both hunters and are saved to the asset in the editor.", small);

            DrawTimeline(t);
            DrawAttackTimeline(t);

            GUI.changed = false;

            Header("Movement");
            t.moveSpeed = Row("Move speed", t.moveSpeed, 2f, 12f);
            t.acceleration = Row("Acceleration", t.acceleration, 10f, 150f, "0");
            t.turnSpeed = Row("Turn speed", t.turnSpeed, 200f, 1800f, "0");

            Header("Dodge");
            t.dodgeDuration = Row("Duration", t.dodgeDuration, 0.1f, 0.8f);
            t.dodgeSpeed = Row("Speed", t.dodgeSpeed, 6f, 30f, "0.0");
            t.startSpeedMultiplier = Row("Start speed x", t.startSpeedMultiplier, 0.3f, 2.5f);
            t.endSpeedMultiplier = Row("End speed x", t.endSpeedMultiplier, 0f, 2f);
            t.iFrameStart = Row("I-frame start", t.iFrameStart, 0f, 0.3f);
            t.iFrameDuration = Row("I-frame length", t.iFrameDuration, 0f, 0.6f);
            t.dodgeCooldown = Row("Cooldown", t.dodgeCooldown, 0f, 1f);
            t.inputBuffer = Row("Input buffer", t.inputBuffer, 0f, 0.4f);

            Header("Melee attack");
            t.attackWindup = Row("Wind-up", t.attackWindup, 0f, 0.4f);
            t.attackActive = Row("Active", t.attackActive, 0f, 0.4f);
            t.attackRecovery = Row("Recovery", t.attackRecovery, 0f, 0.6f);
            t.attackRange = Row("Range", t.attackRange, 0.5f, 5f);
            t.attackArcDegrees = Row("Arc (degrees)", t.attackArcDegrees, 20f, 360f, "0");
            t.attackDamage = Row("Damage", t.attackDamage, 1f, 50f, "0");
            t.attackLungeSpeed = Row("Lunge speed", t.attackLungeSpeed, 0f, 15f);
            t.attackDodgeCancelFrom = Row("Dodge-cancel from", t.attackDodgeCancelFrom, 0f, 0.4f);

            Header("Slime launcher");
            t.maxCharges = Row("Max charges", t.maxCharges, 1f, 6f, "0.0");
            t.startCharges = Row("Start charges", t.startCharges, 0f, t.maxCharges, "0.0");
            t.chargePerMeleeHit = Row("Charge / melee hit", t.chargePerMeleeHit, 0f, 1.5f);
            t.launchCooldown = Row("Launch cooldown", t.launchCooldown, 0f, 1f);
            t.castDuration = Row("Cast time", t.castDuration, 0.05f, 0.6f);
            t.castMoveMultiplier = Row("Cast move speed", t.castMoveMultiplier, 0f, 1f);
            t.aimAssistAngle = Row("Aim assist (deg)", t.aimAssistAngle, 0f, 90f, "0");

            Header("Downed / revive");
            t.reviveTime = Row("Revive time", t.reviveTime, 0.3f, 4f);
            t.reviveRange = Row("Revive range", t.reviveRange, 0.5f, 5f);
            t.reviveInvulnerability = Row("Revive invuln", t.reviveInvulnerability, 0f, 4f);

            Header("Chaining (1 = off)");
            t.dodgeChainCount = Mathf.RoundToInt(Row("Chain count", t.dodgeChainCount, 1f, 4f, "0"));
            t.chainGap = Row("Chain gap", t.chainGap, 0f, 0.3f);
            t.chainWindow = Row("Chain window", t.chainWindow, 0.1f, 1f);

            Header("Dodge feedback");
            t.trailTime = Row("Trail time", t.trailTime, 0f, 0.6f);
            t.dustBurstStart = Mathf.RoundToInt(Row("Dust (start)", t.dustBurstStart, 0f, 20f, "0"));
            t.dustBurstEnd = Mathf.RoundToInt(Row("Dust (end)", t.dustBurstEnd, 0f, 20f, "0"));

            Header("Hit feedback");
            t.hitStopDuration = Row("Hit-stop", t.hitStopDuration, 0f, 0.2f, "0.000");
            t.hitShakeAmplitude = Row("Shake amount", t.hitShakeAmplitude, 0f, 1f);
            t.hitShakeDuration = Row("Shake length", t.hitShakeDuration, 0f, 0.6f);

            bool changed = GUI.changed;

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Test hit feedback"))
            {
                IsometricCameraRig.Shake(t.hitShakeAmplitude, t.hitShakeDuration);
                HitStop.Freeze(t.hitStopDuration);
            }
            if (GUILayout.Button("Revert to Play-start values") && !string.IsNullOrEmpty(snapshot))
            {
                JsonUtility.FromJsonOverwrite(snapshot, t);
                changed = true;
            }
            GUILayout.EndHorizontal();

            GUILayout.EndScrollView();
            GUILayout.EndArea();

            if (changed)
            {
                t.Validate();
                MarkDirty(t);
            }
        }

        // ---------- timeline ----------

        void DrawTimeline(PlayerTuning t)
        {
            GUILayout.Label("Dodge timeline", small);
            Rect r = GUILayoutUtility.GetRect(1f, 26f, GUILayout.ExpandWidth(true));
            float total = Mathf.Max(0.01f, t.dodgeDuration + t.dodgeCooldown);

            if (Event.current.type == EventType.Repaint)
            {
                float i0 = t.iFrameStart, i1 = t.iFrameStart + t.iFrameDuration;
                Seg(r, 0f, i0, total, StartupCol);
                Seg(r, i0, i1, total, IFrameCol);
                Seg(r, i1, t.dodgeDuration, total, RecoveryCol);
                Seg(r, t.dodgeDuration, total, total, CooldownCol);

                foreach (var p in PlayerController.All)
                {
                    float e = p.DodgeElapsed;
                    if (e < 0f || e > total) continue;
                    float x = r.x + r.width * (e / total);
                    var c = p.BaseColor;
                    Fill(new Rect(x - 1.5f, r.y - 3f, 3f, r.height + 6f), new Color(c.r, c.g, c.b, 1f));
                }
            }

            GUILayout.Label(
                $"<color=#8888aa>startup {t.iFrameStart:0.00}s</color>  " +
                $"<color=#66e6ff>i-frames {t.iFrameDuration:0.00}s</color>  " +
                $"<color=#ff9940>recovery {t.RecoveryTime:0.00}s</color>  " +
                $"<color=#aaaaaa>cooldown {t.dodgeCooldown:0.00}s</color>", RichSmall());
        }

        static readonly Color WindupCol = new Color(0.55f, 0.55f, 0.6f);
        static readonly Color ActiveCol = new Color(1f, 0.35f, 0.3f);

        void DrawAttackTimeline(PlayerTuning t)
        {
            GUILayout.Label("Attack timeline", small);
            Rect r = GUILayoutUtility.GetRect(1f, 20f, GUILayout.ExpandWidth(true));
            float total = Mathf.Max(0.01f, t.AttackTotalTime);

            if (Event.current.type == EventType.Repaint)
            {
                float a0 = t.attackWindup, a1 = t.attackWindup + t.attackActive;
                Seg(r, 0f, a0, total, WindupCol);
                Seg(r, a0, a1, total, ActiveCol);
                Seg(r, a1, total, total, RecoveryCol);

                // Where a dodge can cancel the swing.
                if (t.attackCanDodgeCancel)
                    Fill(new Rect(r.x + r.width * (t.attackDodgeCancelFrom / total), r.y + r.height - 3f,
                        r.width * (1f - t.attackDodgeCancelFrom / total), 3f), IFrameCol);

                foreach (var p in PlayerController.All)
                {
                    float e = p.AttackElapsed;
                    if (e < 0f || e > total) continue;
                    var c = p.BaseColor;
                    Fill(new Rect(r.x + r.width * (e / total) - 1.5f, r.y - 3f, 3f, r.height + 6f), new Color(c.r, c.g, c.b, 1f));
                }
            }

            GUILayout.Label(
                $"<color=#8888aa>wind-up {t.attackWindup:0.00}s</color>  <color=#ff5950>active {t.attackActive:0.00}s</color>  " +
                $"<color=#ff9940>recovery {t.attackRecovery:0.00}s</color>  <color=#66e6ff>(cyan = dodge can cancel)</color>", RichSmall());
        }

        GUIStyle RichSmall() => richSmall ??= new GUIStyle(small) { richText = true };

        static void Seg(Rect bar, float t0, float t1, float total, Color c)
        {
            if (t1 <= t0) return;
            float x0 = bar.x + bar.width * (t0 / total);
            float x1 = bar.x + bar.width * (t1 / total);
            Fill(new Rect(x0, bar.y, Mathf.Max(1f, x1 - x0), bar.height), c);
        }

        static void Fill(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = prev;
        }

        // ---------- widgets ----------

        void Header(string text)
        {
            header ??= new GUIStyle(GUI.skin.label) { richText = true };
            GUILayout.Space(6f);
            GUILayout.Label($"<b>{text}</b>", header);
        }

        static float Row(string label, float value, float min, float max, string fmt = "0.00")
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, GUILayout.Width(120f));
            value = GUILayout.HorizontalSlider(value, min, max, GUILayout.ExpandWidth(true));
            GUILayout.Label(value.ToString(fmt), GUILayout.Width(52f));
            GUILayout.EndHorizontal();
            return value;
        }

        static void MarkDirty(Object o)
        {
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(o);
#endif
        }
    }
}
