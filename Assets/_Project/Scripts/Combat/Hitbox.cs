using System.Collections.Generic;
using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// Instant hit queries. Each call finds every Hurtbox in a shape, skips the attacker and its own team,
    /// damages each target once, and returns how many hits landed.
    /// </summary>
    public static class Hitbox
    {
        /// <summary>Same-team hits are ignored (no friendly fire). Neutral sources hit everyone.</summary>
        public static bool CanDamage(Team attacker, Team target) =>
            attacker == Team.Neutral || attacker != target;

        public static int Sphere(Vector3 center, float radius, in DamageInfo info) =>
            Apply(Physics.OverlapSphere(center, radius, ~0, QueryTriggerInteraction.Ignore),
                info, false, default, default, 0f);

        public static int Box(Vector3 center, Vector3 halfExtents, Quaternion rotation, in DamageInfo info) =>
            Apply(Physics.OverlapBox(center, halfExtents, rotation, ~0, QueryTriggerInteraction.Ignore),
                info, false, default, default, 0f);

        /// <summary>A flat disc (vertical cylinder) of the given radius and height standing on <paramref name="groundCenter"/>.</summary>
        public static int Disc(Vector3 groundCenter, float radius, float height, in DamageInfo info) =>
            Apply(Physics.OverlapCapsule(groundCenter + Vector3.up * 0.05f, groundCenter + Vector3.up * Mathf.Max(0.1f, height),
                    radius, ~0, QueryTriggerInteraction.Ignore),
                info, false, default, default, 0f);

        /// <summary>A flat cone in front of <paramref name="origin"/> (melee swing).</summary>
        public static int Arc(Vector3 origin, Vector3 forward, float range, float arcDegrees, in DamageInfo info)
        {
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
            forward.Normalize();
            float cosHalf = Mathf.Cos(Mathf.Clamp(arcDegrees, 1f, 360f) * 0.5f * Mathf.Deg2Rad);
            return Apply(Physics.OverlapSphere(origin, range, ~0, QueryTriggerInteraction.Ignore),
                info, true, origin, forward, cosHalf);
        }

        static int Apply(Collider[] cols, in DamageInfo info, bool useArc, Vector3 arcOrigin, Vector3 arcForward, float cosHalfArc)
        {
            int landed = 0;
            HashSet<IDamageable> seen = null;

            foreach (var col in cols)
            {
                var hurtbox = col.GetComponent<Hurtbox>();
                if (hurtbox == null) continue;

                var target = hurtbox.Owner;
                if (target == null || !CanDamage(info.sourceTeam, target.Team)) continue;
                if (info.source != null && hurtbox.OwnerObject == info.source) continue;

                if (useArc)
                {
                    Vector3 to = col.bounds.ClosestPoint(arcOrigin) - arcOrigin;
                    to.y = 0f;
                    if (to.sqrMagnitude > 1e-4f && Vector3.Dot(to.normalized, arcForward) < cosHalfArc) continue;
                }

                seen ??= new HashSet<IDamageable>();
                if (!seen.Add(target)) continue;   // one hit per target, even with several colliders

                if (target.TakeDamage(info)) landed++;
            }
            return landed;
        }
    }
}
