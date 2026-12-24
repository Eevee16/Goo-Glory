using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace GooGlory
{
    public enum PadStyle { Xbox, PlayStation, Switch }

    /// <summary>
    /// Works out which kind of controller a device is, and the names to show for it. All bindings use the
    /// generic Gamepad layout, so Xbox, PlayStation, Switch, and most other pads already control identically
    /// (south = A / Cross, east = B / Circle, west = X / Square, RT = R2, RB = R1). This only affects the text on screen.
    /// </summary>
    public static class ControllerGlyphs
    {
        public static PadStyle StyleOf(InputDevice device)
        {
            if (device == null) return PadStyle.Xbox;
            if (device is DualShockGamepad) return PadStyle.PlayStation;   // DualShock 4, DualSense
            return StyleFromName($"{device.displayName} {device.description.product} {device.description.manufacturer}");
        }

        /// <summary>Guesses the style from a device name. Unknown pads are treated as Xbox-style.</summary>
        public static PadStyle StyleFromName(string name)
        {
            if (string.IsNullOrEmpty(name)) return PadStyle.Xbox;
            string n = name.ToLowerInvariant();

            // Xbox first: "Xbox Wireless Controller" also contains "wireless controller".
            if (n.Contains("xbox") || n.Contains("xinput")) return PadStyle.Xbox;
            if (n.Contains("dualsense") || n.Contains("dualshock") || n.Contains("playstation")
                || n.Contains("ps4") || n.Contains("ps5") || n.Contains("wireless controller"))
                return PadStyle.PlayStation;
            if (n.Contains("pro controller") || n.Contains("nintendo") || n.Contains("switch") || n.Contains("joy-con"))
                return PadStyle.Switch;
            return PadStyle.Xbox;
        }

        public static string PadName(PadStyle style) =>
            style == PadStyle.PlayStation ? "PlayStation controller"
            : style == PadStyle.Switch ? "Switch controller"
            : "Xbox controller";

        /// <summary>The buttons that join the game (south face button or Start).</summary>
        public static string JoinLabel(PadStyle style) =>
            style == PadStyle.PlayStation ? "Cross / Options"
            : style == PadStyle.Switch ? "B / +"
            : "A / Start";

        /// <summary>The button that leaves the game (the pad's back/select button).</summary>
        public static string LeaveLabel(PadStyle style) =>
            style == PadStyle.PlayStation ? "Create / Share"
            : style == PadStyle.Switch ? "-"
            : "View";

        /// <summary>Join text for the prompt, based on which pads are connected (or all styles if none are).</summary>
        public static string JoinHint(IEnumerable<PadStyle> connected)
        {
            var seen = new List<PadStyle>();
            if (connected != null)
                foreach (var s in connected)
                    if (!seen.Contains(s)) seen.Add(s);

            if (seen.Count == 0)
                return $"{JoinLabel(PadStyle.Xbox)} (Xbox) or {JoinLabel(PadStyle.PlayStation)} (PlayStation)";
            if (seen.Count == 1) return JoinLabel(seen[0]);

            var parts = new List<string>();
            foreach (var s in seen) parts.Add($"{JoinLabel(s)} ({PadName(s).Replace(" controller", "")})");
            return string.Join(" or ", parts);
        }

        /// <summary>Styles of every connected gamepad.</summary>
        public static List<PadStyle> ConnectedStyles()
        {
            var list = new List<PadStyle>();
            foreach (var pad in Gamepad.all) list.Add(StyleOf(pad));
            return list;
        }
    }
}
