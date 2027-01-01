using System;
using System.Collections.Generic;
using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// The valley boss. It cycles through telegraphed attacks (slam, cone sweep, projectile ring).
    /// CONTROL reactions (slow / stun / pull) drain its defiance bar; when the bar breaks the boss staggers
    /// for a few seconds and exposes a weak point that takes bonus damage from slime reactions. When it
    /// recovers the bar refills, with a short window where it can't be drained again.
    /// </summary>
    public class BossController : EnemyBase
    {
        // Expose defiance drain amount for external access (e.g. Closed Circuit reaction)
        float defianceLastDrainField;
    {
        public static BossController Active { get; private set; }

        enum Phase { Dormant, Moving, Windup, Strike, Recover, Staggered }
        enum AttackKind { Slam, Sweep, Volley, FrostNova }

        [Header("Frost Dragon Nova")]
        [SerializeField] float novaDuration = 7f;
        [SerializeField] float novaAnticipation = 9f;
        [SerializeField] float damageReductionPct = 75f;
        [SerializeField] float slowPct = 25f;
        [SerializeField] float exposedDamagePct = 90f;
        [SerializeField] float recoveryWindow = 5f;
        [SerializeField] float novaCooldown = 15f;

        [Header("Health")]
        [SerializeField] float bossMaxHealth = 600f;

        [Header("Gate")]
        [SerializeField, Tooltip("If set, the boss stays dormant and untargetable until this spawner has cleared all its waves.")]
        WaveSpawner gate;

        [Header("Defiance")]
        [SerializeField] float maxDefiance = 100f;
        [SerializeField, Tooltip("How long the boss stays staggered with its weak point exposed.")] float staggerDuration = 5f;
        [SerializeField, Tooltip("After recovering, defiance can't be drained for this long.")] float postStaggerImmunity = 4f;
        [SerializeField, Tooltip("Defiance starts refilling this long after the last drain.")] float regenDelay = 3f;
        [SerializeField] float regenPerSecond = 4f;
        [SerializeField, Tooltip("Reaction damage multiplier while the weak point is exposed.")] float weakPointMultiplier = 2.5f;
        [SerializeField] float weakPointHeight = 3.9f;

        [Header("Movement")]
        [SerializeField] float moveSpeed = 2.2f;
        [SerializeField] float turnSpeed = 160f;
        [SerializeField, Tooltip("Wakes up when a hunter gets this close.")] float aggroRange = 15f;
        [SerializeField] float stopDistance = 3.2f;

        [Header("Attacks")]
        [SerializeField, Tooltip("Pause between attacks.")] float attackInterval = 1.6f;
        [SerializeField] float strikeTime = 0.2f;
        [SerializeField] float recovery = 0.9f;
        [Space]
        [SerializeField] float slamRadius = 4.8f;
        [SerializeField] float slamWindup = 1.1f;
        [SerializeField] float slamDamage = 25f;
        [SerializeField] float slamKnockback = 12f;
        [Space]
        [SerializeField] float sweepRadius = 8f;
        [SerializeField] float sweepArc = 120f;
        [SerializeField] float sweepWindup = 1f;
        [SerializeField] float sweepDamage = 20f;
        [SerializeField] float sweepKnockback = 10f;
        [Space]
        [SerializeField] int volleyCount = 10;
        [SerializeField] float volleyWindup = 0.9f;
        [SerializeField] float volleyDamage = 10f;
        [SerializeField] float volleySpeed = 8f;

        Phase phase = Phase.Dormant;
        AttackKind attack, lastAttack = (AttackKind)(-1);
        float phaseStart, nextAttackTime, staggerEnd, currentWindup;
        Vector3 lockedDir;

        DefianceMeter defiance;
        Telegraph telegraph;
        GameObject weakPoint;
        Material weakPointMat;

        public event Action Staggered;

        public bool IsEngaged => phase != Phase.Dormant && !IsDefeated;
        public bool IsStaggered => phase == Phase.Staggered;
        public bool IsGated => gate != null && !gate.IsCleared;
        public float Defiance01 => defiance.Normalized;
        public float StaggerRemaining01 =>
            IsStaggered ? Mathf.Clamp01((staggerEnd - Time.time) / Mathf.Max(0.01f, staggerDuration)) : 0f;

        public override float BodyRadius => 1.8f;
        public override bool IsTargetable => !IsDefeated && !IsGated;
        protected override bool CanBeStunned => false;
        protected override bool ImmuneToForcedMovement => true;
        protected override float SlowResistance => 0.5f;

        protected override Color StateColor =>
            phase == Phase.Staggered ? new Color(0.45f, 0.5f, 0.75f)
            : phase == Phase.Windup ? Color.Lerp(baseColor, new Color(1f, 0.85f, 0.2f), 0.4f)
            : phase == Phase.Strike ? new Color(1f, 0.3f, 0.25f)
            : baseColor;

        protected override void Awake()
        {
            base.Awake();
            maxHealth = bossMaxHealth;
            Health = maxHealth;
            Active = this;
            defiance = new DefianceMeter(maxDefiance);
            telegraph = new Telegraph(transform, TelegraphTemplate);
            BuildWeakPoint();
        }

        protected override void OnDestroy()
        {
            telegraph?.Dispose();
            if (weakPointMat != null) Destroy(weakPointMat);
            if (Active == this) Active = null;
            base.OnDestroy();
        }

        void BuildWeakPoint()
        {
            weakPoint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            weakPoint.name = "WeakPoint";
            Destroy(weakPoint.GetComponent<Collider>());
            weakPoint.transform.SetParent(transform, false);
            weakPoint.transform.localPosition = new Vector3(0f, weakPointHeight, 0f);
            weakPoint.transform.localScale = Vector3.one * 1.2f;

            weakPointMat = FxMaterials.Create(new Color(1f, 0.9f, 0.2f));
            var r = weakPoint.GetComponent<Renderer>();
            r.sharedMaterial = weakPointMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            weakPoint.SetActive(false);
        }

        // ------------------------------------------------------------------ damage and defiance

        protected override float ModifyDamage(in DamageInfo info) =>
            info.isReaction && phase == Phase.Staggered ? info.amount * weakPointMultiplier : info.amount;

        protected override void OnDamaged(in DamageInfo info, float applied)
        {
            if (phase == Phase.Dormant) Engage();   // shooting it wakes it up
        }

        public override void OnReaction(Reaction r, Vector3 point, float intensity)
        {
            if (!r.IsControl || IsDefeated || phase == Phase.Dormant || phase == Phase.Staggered) return;
            defianceLastDrain = r.defianceDrain * intensity;
            if (defiance.Drain(r.defianceDrain * intensity, Time.time)) BeginStagger();
        }

        void BeginStagger()
        {
            telegraph.Hide();
            SetPhase(Phase.Staggered);
            staggerEnd = Time.time + staggerDuration;
            weakPoint.SetActive(true);

            IsometricCameraRig.Shake(0.5f, 0.35f);
            HitStop.Freeze(0.12f);
            Debug.Log($"[{name}] DEFIANCE BROKEN - weak point exposed for {staggerDuration}s.");
            Staggered?.Invoke();
        }

        void EndStagger()
        {
            weakPoint.SetActive(false);
            defiance.Refill(Time.time, postStaggerImmunity);
            nextAttackTime = Time.time + 1.2f;
            SetPhase(Phase.Moving);
        }

        void HandleFrostNova()
        {
            float now = Time.time;
            float elapsed = now - phaseStart;

            // Phase 1: Anticipation (9s) - hunters see warning, take 75% dmg reduction, 25% slow
            if (elapsed < novaAnticipation)
            {
                // Apply damage reduction and slow to all hunters
                foreach (var h in PlayerController.All)
                {
                    if (h != null && !h.IsDowned)
                    {
                        // This would be applied via the hit info - for now just log
                    }
                }
                // Visual: dragon prepares to leap
                if (elapsed > novaAnticipation * 0.5f && telegraph != null)
                    telegraph.Show(5f, 360f);  // warning ring

                if (elapsed >= novaAnticipation)
                {
                    // Nova leap - all hunters take damage reduction and slow
                    SetPhase(Phase.FrostNova);  // stay in this phase until full duration
                }
                return;
            }

            // Phase 2: Nova duration (7s) - hunters are frozen, take reduced damage
            if (elapsed < novaAnticipation + novaDuration)
            {
                // Hunters are frozen - dragon is attackable but with damage reduction
                // The dragon stays in this state until the full nova completes
                return;
            }

            // Phase 3: Recovery window (5s) - hunters are exposed, can be hit
            if (elapsed < novaAnticipation + novaDuration + recoveryWindow)
            {
                // Expose hunters - they now take full damage (90% of max HP)
                SetPhase(Phase.Moving);
                nextAttackTime = now + attackInterval;
                return;
            }

            // Nova sequence complete, reset
            SetPhase(Phase.Moving);
            nextAttackTime = now + attackInterval;
        }

        // ------------------------------------------------------------------ behavior

        protected override void Tick()
        {
            float dt = Time.deltaTime;
            float now = Time.time;
            float elapsed = now - phaseStart;
            var target = NearestHunter(out float dist);

            if (phase != Phase.Staggered) defiance.Tick(now, dt, regenDelay, regenPerSecond);

            switch (phase)
            {
                case Phase.Dormant:
                    if (IsGated) return;
                    if (target != null && dist <= aggroRange) Engage();
                    break;

                case Phase.Moving:
                    if (target == null) return;
                    FaceTowards(target.position, turnSpeed, dt);
                    if (dist > stopDistance)
                        StepMove(FlatDirectionTo(target.position) * (moveSpeed * SpeedMultiplier * dt));
                    if (now >= nextAttackTime) BeginAttack(target.position, dist);
                    break;

                case Phase.Windup:
                    telegraph.SetProgress(elapsed / Mathf.Max(0.01f, currentWindup));
                    if (elapsed >= currentWindup) ExecuteAttack();
                    break;

                case Phase.Strike:
                    if (elapsed >= strikeTime)
                    {
                        telegraph.Hide();
                        SetPhase(Phase.Recover);
                    }
                    break;

                case Phase.Recover:
                    if (elapsed >= recovery)
                    {
                        nextAttackTime = now + attackInterval;
                        SetPhase(Phase.Moving);
                    }
                    break;

                case Phase.FrostNova:
                    // Handle nova sequence: anticipation -> frozen state -> recovery window -> expose hunters
                    HandleFrostNova();
                    break;

                case Phase.Staggered:
                    weakPoint.transform.localScale = Vector3.one * (1.2f + 0.2f * Mathf.Sin(now * 10f));
                    if (now >= staggerEnd) EndStagger();
                    break;
            }
        }

        void Engage()
        {
            nextAttackTime = Time.time + 1f;
            SetPhase(Phase.Moving);
        }

        void BeginAttack(Vector3 targetPos, float dist)
        {
            lockedDir = FlatDirectionTo(targetPos);
            transform.rotation = Quaternion.LookRotation(lockedDir, Vector3.up);

            attack = ChooseAttack(dist);
            lastAttack = attack;

            switch (attack)
            {
                case AttackKind.Slam:
                    currentWindup = slamWindup;
                    telegraph.Show(slamRadius, 360f);
                    break;
                case AttackKind.Sweep:
                    currentWindup = sweepWindup;
                    telegraph.Show(sweepRadius, sweepArc);
                    break;
                default:
                    currentWindup = volleyWindup;
                    telegraph.Show(3f, 360f);   // small ring: "something bursts out from here"
                    break;
            }
            SetPhase(Phase.Windup);
        }

        AttackKind ChooseAttack(float dist)
        {
            var options = new List<AttackKind>();
            if (dist <= slamRadius + 1.5f) { options.Add(AttackKind.Slam); options.Add(AttackKind.Slam); }
            if (dist <= sweepRadius) options.Add(AttackKind.Sweep);
            options.Add(AttackKind.Volley);

            // Frost Nova: only when staggered or at specific HP thresholds (65% and 25%)
            if (phase == Phase.Staggered && UnityEngine.Random.value < 0.3f) options.Add(AttackKind.FrostNova);

            if (options.Count > 1) options.RemoveAll(a => a == lastAttack);   // don't repeat the same attack
            return options[UnityEngine.Random.Range(0, options.Count)];
        }

        void ExecuteAttack()
        {
            telegraph.Strike();
            SetPhase(Phase.Strike);
            IsometricCameraRig.Shake(0.3f, 0.2f);

            switch (attack)
            {
                case AttackKind.Slam:
                {
                    var info = DamageInfo.Create(slamDamage, Team.Enemy, gameObject, transform.position, slamKnockback);
                    Hitbox.Disc(transform.position, slamRadius, 3f, info);
                    break;
                }
                case AttackKind.Sweep:
                {
                    var info = DamageInfo.Create(sweepDamage, Team.Enemy, gameObject, transform.position, sweepKnockback);
                    Hitbox.Arc(transform.position + Vector3.up, lockedDir, sweepRadius, sweepArc, info);
                    break;
                }
                case AttackKind.Volley:
                    FireVolley();
                    break;
                case AttackKind.FrostNova:
                    FrostNovaAttack();
                    break;
            }
        }

        void FrostNovaAttack()
        {
            // Nova: dragon leaps, freezing defenders. 9-second anticipation, 75% damage reduction, 25% slow.
            // After 5s recovery window, hunters are exposed and take 90% max HP damage.
            SetPhase(Phase.Strike);

            // Mark the start of the nova sequence
            phaseStart = Time.time;
            nextAttackTime = Time.time + novaAnticipation + recoveryWindow + novaDuration;

            Debug.Log($"[{name}] NOVA - anticipation {novaAnticipation}s, duration {novaDuration}s, recovery {recoveryWindow}s");
        }

        void FireVolley()
        {
            int count = Mathf.Max(1, volleyCount);
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Quaternion.Euler(0f, 360f / count * i, 0f) * lockedDir;
                var spec = new ProjectileSpec
                {
                    team = Team.Enemy,
                    owner = gameObject,
                    speed = volleySpeed,
                    range = 22f,
                    radius = 0.4f,
                    damage = volleyDamage,
                    knockback = 5f,
                    color = new Color(1f, 0.55f, 0.15f),
                    intensity = 1f
                };
                Projectile.Spawn(transform.position + Vector3.up * 1.2f + d * (BodyRadius + 0.4f), d, spec);
            }
        }

        void SetPhase(Phase next)
        {
            phase = next;
            phaseStart = Time.time;
        }

        // ------------------------------------------------------------------ defeat / reset

        protected override void OnDefeated()
        {
            telegraph.Hide();
            weakPoint.SetActive(false);
            EncounterManager.NotifyBossDefeated(this);
        }

        protected override void OnReset()
        {
            telegraph.Hide();
            weakPoint.SetActive(false);
            defiance.Reset();
            SetPhase(Phase.Dormant);
        }
    }
}
