using System;

namespace GooGlory
{
    public enum BufferedAction { Dodge, Attack, LaunchA, LaunchB }

    /// <summary>
    /// Remembers recent button presses so an input slightly too early still fires.
    /// Pure logic (time is passed in), so it is unit-testable.
    /// </summary>
    public class ActionBuffer
    {
        static readonly int Count = Enum.GetValues(typeof(BufferedAction)).Length;
        readonly float[] expiry = new float[Count];

        public ActionBuffer() => Clear();

        public void Press(BufferedAction action, float now, float window) => expiry[(int)action] = now + window;

        public bool Has(BufferedAction action, float now) => now <= expiry[(int)action];

        /// <summary>Returns true and clears the press if one is still buffered.</summary>
        public bool TryConsume(BufferedAction action, float now)
        {
            if (!Has(action, now)) return false;
            expiry[(int)action] = -1f;
            return true;
        }

        public void Clear()
        {
            for (int i = 0; i < expiry.Length; i++) expiry[i] = -1f;
        }
    }
}
