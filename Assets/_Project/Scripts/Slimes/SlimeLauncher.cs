using System;
using System.Collections.Generic;
using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// The wrist launcher. Holds the hunter's two equipped slimes and the charges.
    /// Mixing order matters: "A" launches slot 1 then slot 2, "B" launches slot 2 then slot 1.
    /// Charges are spent on launches and restored by landing melee hits.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(PlayerController))]
    public class SlimeLauncher : MonoBehaviour
    {
        [Serializable]
        public struct Loadout
        {
            public SlimeData slot1, slot2;
        }

        [SerializeField, Tooltip("Every slime that can be cycled into a slot (testing, until the lobby exists).")]
        SlimeData[] roster;
        [SerializeField, Tooltip("Starting slimes per player (index 0 = P1, 1 = P2).")]
        Loadout[] defaultLoadouts;

        PlayerController controller;
        float nextLaunchTime;

        public SlimeData Slot1 { get; private set; }
        public SlimeData Slot2 { get; private set; }
        /// <summary>Slot 1 first, then slot 2.</summary>
        public Reaction ReactionAB { get; private set; }
        /// <summary>Slot 2 first, then slot 1.</summary>
        public Reaction ReactionBA { get; private set; }
        public float Charges { get; private set; }
        public float MaxCharges => controller.Tuning.maxCharges;

        void Awake() => controller = GetComponent<PlayerController>();
        void OnEnable() => controller.MeleeHitLanded += OnMeleeHit;
        void OnDisable() => controller.MeleeHitLanded -= OnMeleeHit;

        void Start()
        {
            ApplyDefaultLoadout();
            ResetCharges();
        }

        // ---------------------------------------------------------------- loadout

        void ApplyDefaultLoadout()
        {
            int i = controller.PlayerIndex;
            if (defaultLoadouts != null && i >= 0 && i < defaultLoadouts.Length
                && defaultLoadouts[i].slot1 != null && defaultLoadouts[i].slot2 != null)
            {
                SetLoadout(defaultLoadouts[i].slot1, defaultLoadouts[i].slot2);
            }
            else if (roster != null && roster.Length >= 2)
            {
                SetLoadout(roster[0], roster[1]);
            }
        }

        /// <summary>Equips two slimes. The future lobby will call this.</summary>
        public void SetLoadout(SlimeData a, SlimeData b)
        {
            Slot1 = a;
            Slot2 = b;
            ReactionAB = Reaction.Mix(a, b);
            ReactionBA = Reaction.Mix(b, a);
        }

        /// <summary>Swaps the slime in slot 1 or 2 for the next one in the roster (never the same as the other slot).</summary>
        public void CycleSlot(int slot)
        {
            if (roster == null || roster.Length < 2) return;
            var current = slot == 1 ? Slot1 : Slot2;
            var other = slot == 1 ? Slot2 : Slot1;
            int start = Mathf.Max(0, Array.IndexOf(roster, current));

            for (int step = 1; step <= roster.Length; step++)
            {
                var candidate = roster[(start + step) % roster.Length];
                if (candidate == null || candidate == other || candidate == current) continue;
                if (slot == 1) SetLoadout(candidate, Slot2); else SetLoadout(Slot1, candidate);
                return;
            }
        }

        // ---------------------------------------------------------------- charges

        public void ResetCharges() => Charges = Mathf.Min(controller.Tuning.startCharges, controller.Tuning.maxCharges);

        public void AddCharge(float amount) => Charges = Mathf.Clamp(Charges + amount, 0f, MaxCharges);

        void OnMeleeHit(int hits) => AddCharge(controller.Tuning.chargePerMeleeHit);

        // ---------------------------------------------------------------- launching

        public bool CanLaunch(float now) => ReactionAB != null && Charges >= 1f && now >= nextLaunchTime;

        /// <param name="reversed">false = slot 1 then slot 2, true = slot 2 then slot 1.</param>
        /// <param name="aimDistance">Distance to the aimed target, or 0 if none (lobs land there).</param>
        public Reaction Launch(bool reversed, Vector3 muzzle, Vector3 direction, float aimDistance)
        {
            var reaction = reversed ? ReactionBA : ReactionAB;
            if (reaction == null || Charges < 1f) return null;

            Charges -= 1f;
            nextLaunchTime = Time.time + controller.Tuning.launchCooldown;
            Fire(reaction, muzzle, direction, aimDistance);
            return reaction;
        }

        void Fire(Reaction r, Vector3 muzzle, Vector3 dir, float aimDistance)
        {
            int count = r.travel == SlimeTravel.Scatter ? r.projectileCount : 1;

            for (int i = 0; i < count; i++)
            {
                float angle = count == 1 ? 0f : Mathf.Lerp(-r.spreadDegrees * 0.5f, r.spreadDegrees * 0.5f, i / (float)(count - 1));
                Vector3 d = Quaternion.Euler(0f, angle, 0f) * dir;

                var spec = new ProjectileSpec
                {
                    team = Team.Player,
                    owner = gameObject,
                    speed = r.projectileSpeed,
                    range = r.range,
                    radius = r.projectileRadius,
                    damage = r.directDamage / count,
                    knockback = 2f,
                    pierce = r.travel == SlimeTravel.Pierce,
                    lob = r.travel == SlimeTravel.Lob,
                    lobHeight = r.lobHeight,
                    landDistance = aimDistance,
                    color = r.travelColor,
                    isReaction = true,
                    reaction = r,
                    intensity = 1f / count   // pellets share the impact between them
                };
                Projectile.Spawn(muzzle, d, spec);
            }
        }
    }
}
