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
        }
    }
}
