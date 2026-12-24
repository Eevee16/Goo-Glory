using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GooGlory
{
    /// <summary>
    /// Throwaway on-screen readout for testing movement, dodge, and the launcher. F1 toggles it.
    /// The button names shown for each hunter come from their own device, so a PlayStation pad shows
    /// Cross / Circle / R2 and an Xbox pad shows A / B / RT.
    /// </summary>
    public class DebugHUD : MonoBehaviour
    {
        [SerializeField] bool visible = true;

        GUIStyle style;
        readonly Dictionary<PlayerController, string> promptCache = new Dictionary<PlayerController, string>();
        float nextPromptRefresh;

        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame) visible = !visible;

            if (Time.unscaledTime >= nextPromptRefresh)
            {
                nextPromptRefresh = Time.unscaledTime + 1f;
                promptCache.Clear();
                foreach (var p in PlayerController.All) promptCache[p] = BuildPrompt(p);
            }
        }

        static string BuildPrompt(PlayerController p)
        {
            string aim = p.UsesMouse ? "mouse cursor" : p.Prompt("Aim");
            return $"Dodge {p.Prompt("Dodge")}   Melee {p.Prompt("Attack")}   Launch {p.Prompt("LaunchA")} / {p.Prompt("LaunchB")}" +
                   $"   Aim {aim}   Revive (hold) {p.Prompt("Interact")}   Swap slimes {p.Prompt("CycleSlot1")} / {p.Prompt("CycleSlot2")}";
        }

        void OnGUI()
        {
            if (!visible) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 15 };

            float y = 10f;
            GUI.Label(new Rect(10, y, 1500, 22), "F1: hide this HUD   F2: tuning panel   |   keyboard + mouse, Xbox, and PlayStation controllers supported", style);
            y += 28f;

            foreach (var p in PlayerController.All)
            {
                var hp = p.GetComponent<PlayerHealth>();
                if (hp == null) continue;

                string iframes = p.IsInvulnerable && !p.IsDowned ? "  << I-FRAMES >>" : "";
                GUI.Label(new Rect(10, y, 1500, 22),
                    $"P{p.PlayerIndex + 1} [{p.ControlScheme}]  HP {hp.Current:0}/{hp.Max:0}  {p.CurrentState}{iframes}  |  " +
                    $"hit: {hp.HitsTaken}  dodged: {hp.HitsAvoided}", style);
                y += 20f;

                if (promptCache.TryGetValue(p, out string prompt))
                {
                    GUI.Label(new Rect(30, y, 1500, 22), prompt, style);
                    y += 20f;
                }

                var l = p.Launcher;
                if (l != null && l.ReactionAB != null)
                {
                    GUI.Label(new Rect(30, y, 1500, 22),
                        $"charges {l.Charges:0.0}/{l.MaxCharges:0}   A: {l.ReactionAB.Name} ({l.ReactionAB.Describe()})   " +
                        $"B: {l.ReactionBA.Name} ({l.ReactionBA.Describe()})", style);
                    y += 24f;
                }
            }
        }
    }
}
