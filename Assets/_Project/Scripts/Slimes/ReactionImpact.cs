using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// Makes a reaction go off at a point: damage in the area, then the second slime's effect
    /// (slow / stun / pull) on every enemy inside it, and a drain on a boss's defiance for control reactions.
    /// </summary>
    public static class ReactionImpact
    {
        public static void Apply(Reaction r, Vector3 point, GameObject owner, float intensity = 1f)
        {
            // Reactions happen on the ground the hunter is standing on.
            point.y = owner != null ? owner.transform.position.y : 0f;

            // Per-reaction behavior
            switch (r.impact)
            {
                case SlimeImpact.PumiceWall:
                    PumiceWall(r, point, owner, intensity);
                    break;
                case SlimeImpact.TwinBloom:
                    TwinBloom(r, point, owner, intensity);
                    break;
                case SlimeImpact.ClosedCircuit:
                    ClosedCircuit(r, point, owner, intensity);
                    break;
                case SlimeImpact.GoldenPollen:
                    GoldenPollen(r, point, owner, intensity);
                    break;
                default:
                    // Legacy: Burst, Mire, Shock, Vortex
                    ImpactVfx.Spawn(point, r.impactRadius, r.impactColor, r.impact == SlimeImpact.Vortex);

                    var info = DamageInfo.Create(r.impactDamage * intensity, Team.Player, owner, point);
                    info.isReaction = true;
                    Hitbox.Disc(point, r.impactRadius, 3f, info);

                    // Copy first: damage can defeat enemies, and effects can change their state.
                    var enemies = EnemyBase.All.ToArray();
                    foreach (var e in enemies)
                    {
                        if (e == null || !e.IsTargetable) continue;

                        Vector3 d = e.transform.position - point;
                        d.y = 0f;
                        if (d.magnitude > r.impactRadius + e.BodyRadius) continue;

                        switch (r.impact)
                        {
                            case SlimeImpact.Mire:   e.ApplySlow(r.slowFactor, r.effectDuration); break;
                            case SlimeImpact.Shock:  e.ApplyStun(r.effectDuration); break;
                            case SlimeImpact.Vortex: e.ApplyPull(point, r.pullStrength); break;
                        }
                        e.OnReaction(r, point, intensity);
                    }
                    break;
            }
        }

        static void PumiceWall(Reaction r, Vector3 point, GameObject owner, float intensity)
        {
            // Pumice Wall: physical shelter spawned at point, blocking projectiles and dragon nova.
            // It shatters on a physical charge or defiance break.
            ImpactVfx.Spawn(point, r.pumiceWallRadius, r.impactColor, false);

            // No damage dealt - this is a protective barrier
            // The wall has HP and shatters when damaged enough
            // (handled by the visual / collision system outside this script)

            Debug.Log($"[Reaction] Pumice Wall deployed at {point}");
        }

        static void TwinBloom(Reaction r, Vector3 point, GameObject owner, float intensity)
        {
            // Twin Bloom: two untimed buds per weapon that trigger upon hitting.
            // Both weapons must be fired; miss attempts leave buds intact.
            var info = DamageInfo.Create(r.impactDamage * intensity, Team.Player, owner, point);
            info.isReaction = true;
            // Each bud hits independently - apply damage twice
            Hitbox.Disc(point, r.impactRadius, 3f, info);  // first bud
            Hitbox.Disc(point, r.impactRadius, 3f, info);  // second bud

            // Also apply slow on each hit as the "softening" effect
            var enemies = EnemyBase.All.ToArray();
            foreach (var e in enemies)
            {
                if (e == null || !e.IsTargetable) continue;

                Vector3 d = e.transform.position - point;
                d.y = 0f;
                if (d.magnitude > r.impactRadius + e.BodyRadius) continue;

                e.ApplySlow(r.slowFactor, r.effectDuration);
                e.OnReaction(r, point, intensity);
            }

            Debug.Log($"[Reaction] Twin Bloom deployed at {point}");
        }

        static void ClosedCircuit(Reaction r, Vector3 point, GameObject owner, float intensity)
        {
            // Closed Circuit: area blast that stuns survivors and reduces boss defiance.
            ImpactVfx.Spawn(point, r.closedCircuitRadius, r.impactColor, false);

            var info = DamageInfo.Create(r.impactDamage * intensity, Team.Player, owner, point);
            info.isReaction = true;
            Hitbox.Disc(point, r.closedCircuitRadius, 3f, info);

            // Stun all survivors
            var enemies = EnemyBase.All.ToArray();
            foreach (var e in enemies)
            {
                if (e == null || !e.IsTargetable) continue;

                Vector3 d = e.transform.position - point;
                d.y = 0f;
                if (d.magnitude > r.closedCircuitRadius + e.BodyRadius) continue;

                e.ApplyStun(r.effectDuration);
                e.OnReaction(r, point, intensity);
            }

            // Also drain boss defiance
            var boss = BossController.Active;
            if (boss != null && boss.IsEngaged && !boss.IsStaggered && boss.IsTargetable)
            {
                boss.DefianceDrain(r.defianceDrain * intensity);
            }

            Debug.Log($"[Reaction] Closed Circuit deployed at {point}");
        }

        static void GoldenPollen(Reaction r, Vector3 point, GameObject owner, float intensity)
        {
            // Golden Pollen: circular healing field stopping at 60% of each hunter's max HP.
            // Creates a healing zone that restores HP over time, capped per hunter.
            ImpactVfx.Spawn(point, r.goldenPollenRadius, r.impactColor, false);

            // Heal hunters in the area
            var hunters = PlayerController.All;
            foreach (var hunter in hunters)
            {
                if (hunter == null || hunter.IsDowned) continue;

                Vector3 d = hunter.transform.position - point;
                d.y = 0f;
                if (d.magnitude > r.goldenPollenRadius) continue;

                // Heal to 60% of max HP cap
                float cap = hunter.GetComponent<PlayerHealth>()?.Max * 0.6f ?? 0f;
                if (cap > 0f)
                {
                    float current = hunter.GetComponent<PlayerHealth>()?.Current ?? 0f;
                    float newHealth = Mathf.Min(cap, current + r.impactDamage * intensity * Time.deltaTime * 5f);
                    hunter.GetComponent<PlayerHealth>()?.Restore(Mathf.Max(0f, newHealth - current));
                }
            }

            Debug.Log($"[Reaction] Golden Pollen deployed at {point}");
        }
    }
}