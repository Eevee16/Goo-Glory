using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// Melee rusher. Runs at the nearest hunter, stops, shows a cone warning, then lunges with a swipe.
    /// The direction is locked when the warning starts, so a sidestep or dodge avoids it.
    /// </summary>
    public class ChaserEnemy : EnemyBase
    {
        enum Phase { Chase, Windup, Strike, Recover }

        [Header("Movement")]
        [SerializeField] float moveSpeed = 3.6f;
        [SerializeField] float turnSpeed = 540f;

        [Header("Attack")]
        [SerializeField, Tooltip("Starts the attack when a hunter is this close.")] float attackTriggerRange = 2.4f;
        [SerializeField] float attackRange = 2.8f;
        [SerializeField] float attackArc = 110f;
        [SerializeField, Tooltip("Warning time before the swipe.")] float windup = 0.55f;
        [SerializeField] float strikeTime = 0.12f;
        [SerializeField] float recovery = 0.7f;
        [SerializeField] float damage = 8f;
        [SerializeField] float knockback = 6f;
        [SerializeField] float lungeSpeed = 5f;

        Phase phase = Phase.Chase;
        float phaseStart;
        Vector3 lockedDir;
        Telegraph telegraph;

        protected override Color StateColor =>
            phase == Phase.Windup ? Color.Lerp(baseColor, new Color(1f, 0.85f, 0.2f), 0.5f)
            : phase == Phase.Strike ? new Color(1f, 0.25f, 0.2f)
            : baseColor;

        protected override void Awake()
        {
            base.Awake();
            telegraph = new Telegraph(transform, TelegraphTemplate);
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
            SetPhase(Phase.Chase);
        }

        protected override void Tick()
        {
            float dt = Time.deltaTime;
            float elapsed = Time.time - phaseStart;
            var target = NearestHunter(out float dist);

            switch (phase)
            {
                case Phase.Chase:
                    if (target == null) return;
                    FaceTowards(target.position, turnSpeed, dt);
                    if (dist <= attackTriggerRange)
                    {
                        BeginWindup(target.position);
                        return;
                    }
                    StepMove(FlatDirectionTo(target.position) * (moveSpeed * SpeedMultiplier * dt));
                    break;

                case Phase.Windup:
                    telegraph.SetProgress(elapsed / Mathf.Max(0.01f, windup));
                    if (elapsed >= windup) DoStrike();
                    break;

                case Phase.Strike:
                    StepMove(lockedDir * (lungeSpeed * dt));
                    if (elapsed >= strikeTime)
                    {
                        telegraph.Hide();
                        SetPhase(Phase.Recover);
                    }
                    break;

                case Phase.Recover:
                    if (elapsed >= recovery) SetPhase(Phase.Chase);
                    break;
            }
        }

        void BeginWindup(Vector3 targetPos)
        {
            lockedDir = FlatDirectionTo(targetPos);
            transform.rotation = Quaternion.LookRotation(lockedDir, Vector3.up);
            telegraph.Show(attackRange, attackArc);
            SetPhase(Phase.Windup);
        }

        void DoStrike()
        {
            telegraph.Strike();
            SetPhase(Phase.Strike);
            var info = DamageInfo.Create(damage, Team.Enemy, gameObject, transform.position, knockback);
            Hitbox.Arc(transform.position + Vector3.up, lockedDir, attackRange, attackArc, info);
        }

        void CancelAttack()
        {
            telegraph.Hide();
            SetPhase(Phase.Chase);
        }

        void SetPhase(Phase next)
        {
            phase = next;
            phaseStart = Time.time;
        }
    }
}
