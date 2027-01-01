using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// The result of mixing two slimes: travel from the first, impact from the second.
    /// Immutable; the launcher caches one per mixing order. Pure data, so it is unit-testable.
    /// </summary>
    public sealed class Reaction
    {
        public readonly SlimeData first, second;

        // travel (from the first slime)
        public readonly SlimeTravel travel;
        public readonly float projectileSpeed, range, projectileRadius, spreadDegrees, directDamage, lobHeight;
        public readonly int projectileCount;
        public readonly Color travelColor;

        // impact (from the second slime)
        public readonly SlimeImpact impact;
        public readonly float impactRadius, impactDamage, effectDuration, slowFactor, pullStrength, defianceDrain;
        public readonly Color impactColor;

        public string Name => $"{first.displayName} > {second.displayName}";

        /// <summary>Control reactions (slow / stun / pull) are the ones that drain a boss's defiance.</summary>
        public bool IsControl => impact != SlimeImpact.Burst;

        // Per-reaction data keyed by impact type
        float pumiceWallRadius;
        int twinBloomBudCount;
        float closedCircuitRadius;
        float goldenPollenRadius;

        Reaction(SlimeData first, SlimeData second)
        {
            this.first = first;
            this.second = second;

            travel = first.travel;
            projectileSpeed = first.projectileSpeed;
            range = first.range;
            projectileRadius = first.projectileRadius;
            spreadDegrees = first.spreadDegrees;
            directDamage = first.directDamage;
            lobHeight = first.lobHeight;
            projectileCount = first.travel == SlimeTravel.Scatter ? Mathf.Max(1, first.projectileCount) : 1;
            travelColor = first.color;

            impact = second.impact;
            impactRadius = second.impactRadius;
            impactDamage = second.impactDamage;
            effectDuration = second.effectDuration;
            slowFactor = second.slowFactor;
            pullStrength = second.pullStrength;
            defianceDrain = second.defianceDrain;
            impactColor = second.color;

            // Per-reaction data
            switch (impact)
            {
                case SlimeImpact.PumiceWall:
                    pumiceWallRadius = impactRadius;
                    break;
                case SlimeImpact.TwinBloom:
                    twinBloomBudCount = 2;
                    break;
                case SlimeImpact.ClosedCircuit:
                    closedCircuitRadius = impactRadius;
                    break;
                case SlimeImpact.GoldenPollen:
                    goldenPollenRadius = impactRadius;
                    break;
            }
        }

        /// <returns>The reaction for "first, then second", or null if either slime is missing.</returns>
        public static Reaction Mix(SlimeData first, SlimeData second) =>
            first == null || second == null ? null : new Reaction(first, second);

        public string Describe() => $"{travel} + {impact}";
    }
}
