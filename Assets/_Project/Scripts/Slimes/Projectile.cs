using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GooGlory
{
    /// <summary>Everything a projectile needs. Used for both slime shots and enemy shots.</summary>
    public struct ProjectileSpec
    {
        public Team team;
        public GameObject owner;
        public float speed, range, radius, damage, knockback;
        public bool pierce;
        public bool lob;
        public float lobHeight;
        /// <summary>Lob only: how far the shot lands (clamped to range). 0 or less = full range.</summary>
        public float landDistance;
        public Color color;
        /// <summary>Marks the damage as coming from a slime reaction (bosses take bonus damage at the weak point).</summary>
        public bool isReaction;
        /// <summary>Slime shots carry the reaction that goes off on impact. Enemy shots leave this null.</summary>
        public Reaction reaction;
        /// <summary>Scales the reaction's impact (scatter pellets split it between them).</summary>
        public float intensity;
    }

    /// <summary>
    /// A moving shot. Straight shots stop on walls and on the first target (or pass through everything if
    /// piercing); lobbed shots arc over everything and land at a point. A target that is dodging with
    /// i-frames is passed through instead of absorbing the shot.
    /// </summary>
    public class Projectile : MonoBehaviour
    {
        ProjectileSpec spec;
        Vector3 dir, startPos;
        float travelled, lobDistance;
        Material mat;
        readonly HashSet<IDamageable> hit = new HashSet<IDamageable>();

        public static Projectile Spawn(Vector3 position, Vector3 direction, ProjectileSpec spec)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = spec.team == Team.Player ? "SlimeShot" : "EnemyShot";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = position;
            go.transform.localScale = Vector3.one * (spec.radius * 2f);

            var mat = FxMaterials.Create(spec.color);
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;

            var p = go.AddComponent<Projectile>();
            p.spec = spec;
            p.mat = mat;
            direction.y = 0f;
            p.dir = direction.sqrMagnitude < 1e-4f ? Vector3.forward : direction.normalized;
            p.startPos = position;
            p.lobDistance = spec.landDistance > 0.1f ? Mathf.Clamp(spec.landDistance, 1.5f, spec.range) : spec.range;
            return p;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float step = spec.speed * dt;

            if (spec.lob) UpdateLob(step);
            else UpdateStraight(step);
        }

        void UpdateStraight(float step)
        {
            Vector3 pos = transform.position;

            // Walls: anything solid that isn't a hurtbox stops the shot.
            if (Physics.SphereCast(pos, spec.radius * 0.8f, dir, out RaycastHit wall, step, ~0, QueryTriggerInteraction.Ignore)
                && wall.collider.GetComponent<Hurtbox>() == null)
            {
                transform.position = pos + dir * wall.distance;
                Detonate();
                return;
            }

            transform.position = pos + dir * step;
            travelled += step;

            if (HitTargets()) return;
            if (travelled >= spec.range) Destroy(gameObject);   // fizzles out at max range
        }

        void UpdateLob(float step)
        {
            travelled += step;
            float t = Mathf.Clamp01(travelled / lobDistance);
            Vector3 p = startPos + dir * Mathf.Min(travelled, lobDistance);
            p.y = startPos.y + 4f * spec.lobHeight * t * (1f - t);
            transform.position = p;

            if (travelled >= lobDistance) Detonate();
        }

        /// <returns>true if the projectile was consumed.</returns>
        bool HitTargets()
        {
            foreach (var col in Physics.OverlapSphere(transform.position, spec.radius, ~0, QueryTriggerInteraction.Ignore))
            {
                var hurtbox = col.GetComponent<Hurtbox>();
                if (hurtbox == null) continue;

                var target = hurtbox.Owner;
                if (target == null || hit.Contains(target) || !Hitbox.CanDamage(spec.team, target.Team)) continue;
                if (spec.owner != null && hurtbox.OwnerObject == spec.owner) continue;

                var info = DamageInfo.Create(spec.damage, spec.team, spec.owner, transform.position - dir, spec.knockback);
                info.isReaction = spec.isReaction;
                if (!target.TakeDamage(info)) continue;   // dodged or already down: pass through

                hit.Add(target);
                if (spec.pierce) ApplyImpact();           // pierce triggers the impact on every target
                else
                {
                    Detonate();
                    return true;
                }
            }
            return false;
        }

        void Detonate()
        {
            ApplyImpact();
            Destroy(gameObject);
        }

        void ApplyImpact()
        {
            if (spec.reaction != null)
                ReactionImpact.Apply(spec.reaction, transform.position, spec.owner, spec.intensity <= 0f ? 1f : spec.intensity);
            else
                ImpactVfx.Spawn(new Vector3(transform.position.x, spec.owner != null ? spec.owner.transform.position.y : 0f,
                    transform.position.z), 0.8f, spec.color);
        }

        void OnDestroy()
        {
            if (mat != null) Destroy(mat);
        }
    }
}
