using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// A boss's defiance bar. Control reactions drain it; at zero it "breaks" (the boss staggers).
    /// It slowly regenerates if left alone, and after a break it refills with a short immunity window so
    /// the boss can't be stagger-locked. Pure logic (time is passed in), so it is unit-testable.
    /// </summary>
    public class DefianceMeter
    {
        float lastDrainTime = -999f;
        float immuneUntil = -1f;

        public float Max { get; }
        public float Value { get; private set; }
        public float Normalized => Max <= 0f ? 0f : Value / Max;

        public DefianceMeter(float max)
        {
            Max = Mathf.Max(1f, max);
            Value = Max;
        }

        /// <returns>true if THIS drain broke the bar.</returns>
        public bool Drain(float amount, float now)
        {
            if (now < immuneUntil || Value <= 0f || amount <= 0f) return false;
            Value = Mathf.Max(0f, Value - amount);
            lastDrainTime = now;
            return Value <= 0f;
        }

        /// <summary>Slow regeneration after <paramref name="regenDelay"/> seconds without being drained.</summary>
        public void Tick(float now, float dt, float regenDelay, float regenPerSecond)
        {
            if (Value <= 0f || Value >= Max || now - lastDrainTime < regenDelay) return;
            Value = Mathf.Min(Max, Value + regenPerSecond * dt);
        }

        /// <summary>Refill after a stagger, with a window where it can't be drained again.</summary>
        public void Refill(float now, float immunitySeconds)
        {
            Value = Max;
            immuneUntil = now + immunitySeconds;
        }

        public void Reset()
        {
            Value = Max;
            immuneUntil = -1f;
            lastDrainTime = -999f;
        }
    }
}
