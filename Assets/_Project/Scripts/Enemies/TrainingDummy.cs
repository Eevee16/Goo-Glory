using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// Stationary test target. Does a telegraphed ground slam whenever a hunter is nearby, never moves,
    /// and can be stunned (which cancels the slam) so slime reactions are easy to try out.
    /// </summary>
    public class TrainingDummy : EnemyBase
    {
        enum Phase { Idle, Windup, Strike, Recover }

        [Header("Dummy")]
        [SerializeField] float dummyMaxHealth = 300f;
        [SerializeField] float respawnAfterDefeat = 3f;

        [Header("Slam attack")]
        [SerializeField, Tooltip("A hunter this close starts the attack.")] float triggerRange = 6f;
        [SerializeField, Tooltip("Attack even when nobody is close (handy for dodge practice).")] bool alwaysAttack;
        [SerializeField] float slamRadius = 3.5f;
        [SerializeField, Tooltip("Telegraph time before the strike.")] float windup = 0.9f;
        [SerializeField] float strikeTime = 0.15f;
        [SerializeField] float recovery = 0.9f;
        [SerializeField] float damage = 15f;
        [SerializeField] float knockback = 9f;

        Phase phase = Phase.Idle;
        float phaseStart;
        Telegraph telegraph;

        protected override bool ImmuneToForcedMovement => true;
        protected override float RespawnDelay => respawnAfterDefeat;

        protected override Color StateColor =>
            phase == Phase.Windup ? Color.Lerp(baseColor, new Color(1f, 0.85f, 0.2f), 0.5f)
            : phase == Phase.Strike ? new Color(1f, 0.25f, 0.2f)
            : baseColor;

        protected override void Awake()
        {
            base.Awake();
            maxHealth = dummyMaxHealth;   // a dummy should survive a few reactions
            Health = maxHealth;
            telegraph = new Telegraph(transform, TelegraphTemplate);
        }

        protected override void OnDestroy()
        {
            telegraph?.Dispose();
            base.OnDestroy();
        }

        protected override void OnStunned()
        {
            telegraph.Hide();
            SetPhase(Phase.Recover);
        }

        protected override void OnDefeated() => telegraph.Hide();

        protected override void OnReset()
        {
            telegraph.Hide();
            SetPhase(Phase.Idle);
        }

        protected override void Tick()
        {
            float elapsed = Time.time - phaseStart;

            switch (phase)
            {
                case Phase.Idle:
                    if (alwaysAttack || HunterNearby())
                    {
                        telegraph.Show(slamRadius, 360f);
                        SetPhase(Phase.Windup);
                    }
                    break;

                case Phase.Windup:
                    telegraph.SetProgress(elapsed / Mathf.Max(0.01f, windup));
                    if (elapsed >= windup)
                    {
                        telegraph.Strike();
                        SetPhase(Phase.Strike);
                        DoStrike();
                    }
                    break;

                case Phase.Strike:
                    if (elapsed >= strikeTime)
                    {
                        telegraph.Hide();
                        SetPhase(Phase.Recover);
                    }
                    break;

                case Phase.Recover:
                    if (elapsed >= recovery) SetPhase(Phase.Idle);
                    break;
            }
        }

        void DoStrike()
        {
            var info = DamageInfo.Create(damage, Team.Enemy, gameObject, transform.position, knockback);
            Hitbox.Disc(transform.position, slamRadius, 3f, info);
            IsometricCameraRig.Shake(0.2f, 0.15f);
        }

        bool HunterNearby()
        {
            NearestHunter(out float dist);
            return dist <= triggerRange;
        }

        void SetPhase(Phase next)
        {
            phase = next;
            phaseStart = Time.time;
        }
    }
}
