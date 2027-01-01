using UnityEngine;

namespace GooGlory
{
    /// <summary>How a shot travels (decided by the slime mixed FIRST).</summary>
    public enum SlimeTravel
    {
        /// <summary>Fast straight shot. Impacts on the first thing it hits.</summary>
        Bolt,
        /// <summary>Slow arc that flies over obstacles and lands at the aimed distance.</summary>
        Lob,
        /// <summary>A fan of small pellets.</summary>
        Scatter,
        /// <summary>Passes through everything, triggering the impact on each target.</summary>
        Pierce
    }

    /// <summary>What happens where a shot lands (decided by the slime mixed SECOND).</summary>
    public enum SlimeImpact
    {
        /// <summary>Area explosion. Damage only.</summary>
        Burst,
        /// <summary>Control: slows enemies in the area.</summary>
        Mire,
        /// <summary>Control: stuns enemies in the area.</summary>
        Shock,
        /// <summary>Control: drags enemies toward the center.</summary>
        Vortex,
        /// <summary>Physical shelter that blocks projectiles and dragon nova. Shatters on charge or defiance break.</summary>
        PumiceWall,
        /// <summary>Two untimed buds per weapon that trigger upon hitting.</summary>
        TwinBloom,
        /// <summary>Area blast that stuns survivors and reduces boss defiance.</summary>
        ClosedCircuit,
        /// <summary>Circular healing field stopping at 60% of each hunter's max HP.</summary>
        GoldenPollen
    }

    /// <summary>
    /// A pet slime. Every slime carries BOTH a travel half and an impact half. Mixing two slimes uses the
    /// travel of the first and the impact of the second, so Ember > Volt and Volt > Ember are different attacks.
    /// Control impacts (everything except Burst) also drain a boss's defiance bar.
    /// </summary>
    [CreateAssetMenu(fileName = "Slime", menuName = "GooGlory/Slime")]
    public class SlimeData : ScriptableObject
    {
        public string displayName = "Slime";
        public Color color = Color.white;
        [TextArea] public string description;

        [Header("Travel half (used when this slime is mixed FIRST)")]
        public SlimeTravel travel = SlimeTravel.Bolt;
        public float projectileSpeed = 16f;
        public float range = 14f;
        public float projectileRadius = 0.3f;
        [Tooltip("Scatter only: number of pellets. Damage and impact are split between them.")]
        public int projectileCount = 1;
        [Tooltip("Scatter only: total fan width in degrees.")]
        public float spreadDegrees = 28f;
        [Tooltip("Damage of the shot itself (total across pellets).")]
        public float directDamage = 8f;
        [Tooltip("Lob only: arc height.")]
        public float lobHeight = 3f;

        [Header("Impact half (used when this slime is mixed SECOND)")]
        public SlimeImpact impact = SlimeImpact.Burst;
        public float impactRadius = 2.5f;
        public float impactDamage = 10f;
        [Tooltip("Mire: slow length. Shock: stun length.")]
        public float effectDuration = 2.5f;
        [Range(0.05f, 1f), Tooltip("Mire: enemy speed multiplier while slowed.")]
        public float slowFactor = 0.4f;
        [Tooltip("Vortex: pull speed toward the center.")]
        public float pullStrength = 12f;
        [Tooltip("Control impacts: how much of a boss's defiance bar one impact drains.")]
        public float defianceDrain = 20f;

        void OnValidate()
        {
            projectileSpeed = Mathf.Max(1f, projectileSpeed);
            range = Mathf.Max(1f, range);
            projectileRadius = Mathf.Max(0.05f, projectileRadius);
            projectileCount = Mathf.Clamp(projectileCount, 1, 9);
            spreadDegrees = Mathf.Clamp(spreadDegrees, 0f, 180f);
            directDamage = Mathf.Max(0f, directDamage);
            impactRadius = Mathf.Max(0.5f, impactRadius);
            impactDamage = Mathf.Max(0f, impactDamage);
            effectDuration = Mathf.Max(0f, effectDuration);
            pullStrength = Mathf.Max(0f, pullStrength);
            defianceDrain = Mathf.Max(0f, defianceDrain);
        }
    }
}
