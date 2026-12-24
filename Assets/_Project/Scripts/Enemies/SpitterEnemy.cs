using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// Ranged enemy. Keeps its distance (backs off when you close in, creeps closer when you're far),
    /// shows a thin aiming line, then spits a projectile along it. Dodge through the shot with i-frames,
    /// or sidestep it.
    /// </summary>
    public class SpitterEnemy : EnemyBase
    {
        enum Phase { Reposition, Windup, Recover }

        [Header("Movement")]
        [SerializeField] float moveSpeed = 3f;
        [SerializeField] float turnSpeed = 360f;
        [SerializeField, Tooltip("Backs away when a hunter is closer than this.")] float retreatRange = 5f;
        [SerializeField, Tooltip("Moves closer when every hunter is farther than this.")] float approachRange = 10f;

        [Header("Attack")]
        [SerializeField] float shootRange = 13f;
        [SerializeField, Tooltip("Aiming-line warning time before the shot.")] float windup = 0.7f;
        [SerializeField] float recovery = 0.5f;
        [SerializeField, Tooltip("Pause between shots.")] float cooldown = 1.8f;
        [SerializeField] float damage = 8f;
        [SerializeField] float projectileSpeed = 9f;
        [SerializeField] float knockback = 4f;
        [SerializeField] Color projectileColor = new Color(0.7f, 0.25f, 0.9f);

        Phase phase = Phase.Reposition;
        float phaseStart;
        float nextShotTime;
        Vector3 lockedDir;
        Telegraph telegraph;

        protected override Color StateColor =>
            phase == Phase.Windup ? Color.Lerp(baseColor, new Color(1f, 0.85f, 0.2f), 0.5f) : baseColor;

        protected override void Awake()
        {
            base.Awake();
            telegraph = new Telegraph(transform, TelegraphTemplate);
            nextShotTime = Time.time + 1f;
        }

        protected override void OnDestroy()
        {
            telegraph?.Dispose();
            base.OnDestroy();
        }

        protected override void OnStunned() => CancelAttack();
        protected override void OnDefeated() => telegraph.Hide();

        protected override void OnReset()
        {
            telegraph.Hide();
            nextShotTime = Time.time + 1f;
            SetPhase(Phase.Reposition);
        }

        protected override void Tick()
        {
            float dt = Time.deltaTime;
            float elapsed = Time.time - phaseStart;
            var target = NearestHunter(out float dist);
            if (target == null) return;

            switch (phase)
            {
                case Phase.Reposition:
                    FaceTowards(target.position, turnSpeed, dt);
                    Vector3 toTarget = FlatDirectionTo(target.position);
                    float speed = moveSpeed * SpeedMultiplier * dt;
                    if (dist < retreatRange) StepMove(-toTarget * speed);
                    else if (dist > approachRange) StepMove(toTarget * speed);

                    if (Time.time >= nextShotTime && dist <= shootRange) BeginWindup(target.position);
                    break;

                case Phase.Windup:
                    telegraph.SetProgress(elapsed / Mathf.Max(0.01f, windup));
                    if (elapsed >= windup) Fire();
                    break;

                case Phase.Recover:
                    if (elapsed >= recovery) SetPhase(Phase.Reposition);
                    break;
            }
        }

        void BeginWindup(Vector3 targetPos)
        {
            lockedDir = FlatDirectionTo(targetPos);
            transform.rotation = Quaternion.LookRotation(lockedDir, Vector3.up);
            telegraph.Show(shootRange, 8f);   // a thin wedge showing the shot's line
            SetPhase(Phase.Windup);
        }

        void Fire()
        {
            telegraph.Hide();
            Vector3 muzzle = transform.position + Vector3.up + lockedDir * 0.9f;
            var spec = new ProjectileSpec
            {
                team = Team.Enemy,
                owner = gameObject,
                speed = projectileSpeed,
                range = shootRange + 4f,
                radius = 0.35f,
                damage = damage,
                knockback = knockback,
                color = projectileColor,
                intensity = 1f
            };
            Projectile.Spawn(muzzle, lockedDir, spec);

            nextShotTime = Time.time + cooldown;
            SetPhase(Phase.Recover);
        }

        void CancelAttack()
        {
            telegraph.Hide();
            SetPhase(Phase.Reposition);
        }

        void SetPhase(Phase next)
        {
            phase = next;
            phaseStart = Time.time;
        }
    }
}
