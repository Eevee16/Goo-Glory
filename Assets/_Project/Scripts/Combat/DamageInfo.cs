using UnityEngine;

namespace GooGlory
{
    public enum Team
    {
        /// <summary>Environment / hazards. Damages everyone.</summary>
        Neutral,
        Player,
        Enemy
    }

    /// <summary>Anything that can take damage. Implemented by PlayerHealth and enemies.</summary>
    public interface IDamageable
    {
        Team Team { get; }

        /// <returns>true if damage was actually applied (false if blocked, dodged, or already dead).</returns>
        bool TakeDamage(in DamageInfo info);
    }

    /// <summary>
    /// Everything a hit carries. Build it with <see cref="Create"/> (a plain "new DamageInfo()" has zeroed
    /// feedback multipliers, which means no hit-stop and no shake).
    /// </summary>
    public struct DamageInfo
    {
        public float amount;
        public Team sourceTeam;
        public GameObject source;
        public Vector3 sourcePosition;
        /// <summary>Knockback speed (units/sec) pushed away from sourcePosition. 0 = none.</summary>
        public float knockback;
        /// <summary>Scales the target's hit-stop. 1 = tuning default, 0 = none.</summary>
        public float hitStopMultiplier;
        /// <summary>Scales the target's camera shake. 1 = tuning default, 0 = none.</summary>
        public float shakeMultiplier;
        /// <summary>True for damage from slime reactions (bosses take bonus damage from these at their weak point).</summary>
        public bool isReaction;

        public static DamageInfo Create(float amount, Team sourceTeam, GameObject source,
            Vector3 sourcePosition, float knockback = 0f) => new DamageInfo
        {
            amount = amount,
            sourceTeam = sourceTeam,
            source = source,
            sourcePosition = sourcePosition,
            knockback = knockback,
            hitStopMultiplier = 1f,
            shakeMultiplier = 1f
        };

        /// <summary>Flat (XZ) direction from the source to a target position, or zero if they overlap.</summary>
        public Vector3 KnockbackDirection(Vector3 targetPosition)
        {
            Vector3 d = targetPosition - sourcePosition;
            d.y = 0f;
            return d.sqrMagnitude < 1e-4f ? Vector3.zero : d.normalized;
        }
    }
}
