namespace GooGlory
{
    /// <summary>
    /// Tracks chained dodges (Hades-style double dash). Pure logic, unit-testable.
    /// With a chain count of 1 it behaves like a normal dodge with a cooldown.
    /// </summary>
    public class DodgeChain
    {
        int counter;
        float expire;

        /// <summary>Dodges completed in the current chain.</summary>
        public int Counter => counter;

        public void OnDodgeStart(float now)
        {
            if (now > expire) counter = 0;   // chain window lapsed, start fresh
        }

        /// <summary>While a dodge is in progress: is another one allowed to follow it?</summary>
        public bool CanChainAgain(int chainCount) => counter + 1 < chainCount;

        /// <returns>The time at which the next dodge may start.</returns>
        public float OnDodgeEnd(float now, int chainCount, float gap, float window, float cooldown)
        {
            counter++;
            if (counter < chainCount)
            {
                expire = now + window;
                return now + gap;
            }
            counter = 0;
            return now + cooldown;
        }

        public void Reset()
        {
            counter = 0;
            expire = 0f;
        }
    }
}
