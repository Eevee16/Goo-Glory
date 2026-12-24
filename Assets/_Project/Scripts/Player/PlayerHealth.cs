using System;
using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// Health + the single damage entry point for hunters. Respects i-frames, being downed, and team rules
    /// (no friendly fire). At 0 health the hunter goes down instead of dying; a partner can revive them.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] float maxHealth = 100f;

        PlayerController controller;

        public Team Team => Team.Player;
        public float Current { get; private set; }
        public float Max => maxHealth;
        public int HitsTaken { get; private set; }
        public int HitsAvoided { get; private set; }

        /// <summary>Raised only when damage actually lands (not when dodged).</summary>
        public event Action<DamageInfo> Damaged;

        void Awake()
        {
            controller = GetComponent<PlayerController>();
            Current = maxHealth;
        }

        /// <summary>Convenience for simple hazards and tests: neutral damage with no knockback.</summary>
        public bool TakeDamage(float amount) =>
            TakeDamage(DamageInfo.Create(amount, Team.Neutral, null, transform.position));

        /// <returns>true if damage was applied, false if blocked (friendly fire, downed, or i-frames).</returns>
        public bool TakeDamage(in DamageInfo info)
        {
            if (!Hitbox.CanDamage(info.sourceTeam, Team)) return false;
            if (controller.IsDowned) return false;

            if (controller.IsInvulnerable)
            {
                if (controller.IsDodgeInvulnerable)
                {
                    HitsAvoided++;
                    Debug.Log($"[{name}] DODGED a hit ({info.amount}).");
                }
                return false;
            }

            Current = Mathf.Max(0f, Current - info.amount);
            HitsTaken++;
            Debug.Log($"[{name}] HIT for {info.amount}. HP: {Current}/{maxHealth}");

            Vector3 dir = info.KnockbackDirection(transform.position);
            if (info.knockback > 0f && dir != Vector3.zero)
                controller.ApplyKnockback(dir * info.knockback);

            Damaged?.Invoke(info);

            if (Current <= 0f) controller.GoDown();
            return true;
        }

        /// <summary>Heals to a fraction of max health (used by revive). Never below 1.</summary>
        public void Restore(float fraction) => Current = Mathf.Clamp(maxHealth * fraction, 1f, maxHealth);

        /// <summary>Sandbox helper: refill health and clear counters.</summary>
        public void ResetStats()
        {
            Current = maxHealth;
            HitsTaken = 0;
            HitsAvoided = 0;
        }
    }
}
