using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// All hunter feel numbers in one shared asset (Assets/_Project/Tuning/PlayerTuning.asset).
    /// Both hunters read from it. Edit it in the inspector, or live in Play mode with the F2 tuning panel.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerTuning", menuName = "GooGlory/Player Tuning")]
    public class PlayerTuning : ScriptableObject
    {
        [Header("Movement")]
        public float moveSpeed = 6f;
        [Tooltip("Units/sec^2 toward the target velocity. Higher = snappier.")]
        public float acceleration = 60f;
        [Tooltip("Degrees per second.")]
        public float turnSpeed = 900f;
        public float gravity = -25f;

        [Header("Dodge (placeholder dash)")]
        [Tooltip("Total length of the dash, in seconds.")]
        public float dodgeDuration = 0.35f;
        [Tooltip("Base dash speed.")]
        public float dodgeSpeed = 14f;
        [Tooltip("Speed multiplier at the start of the dash.")]
        public float startSpeedMultiplier = 1.2f;
        [Tooltip("Speed multiplier at the end of the dash (linear blend from the start value).")]
        public float endSpeedMultiplier = 0.5f;
        [Tooltip("Seconds after dodge start before i-frames begin.")]
        public float iFrameStart = 0.04f;
        [Tooltip("Length of the i-frame window, in seconds. Can't outlast the dash.")]
        public float iFrameDuration = 0.22f;
        [Tooltip("Lockout after a dodge (or the end of a chain) before the next one can start.")]
        public float dodgeCooldown = 0.35f;
        [Tooltip("A dodge pressed this early is remembered and fires as soon as it can.")]
        public float inputBuffer = 0.12f;

        [Header("Dodge chaining (1 = off)")]
        [Tooltip("How many dodges in a row before the full cooldown applies. 1 = no chaining.")]
        public int dodgeChainCount = 1;
        [Tooltip("Short lockout between chained dodges.")]
        public float chainGap = 0.08f;
        [Tooltip("After a dodge ends, how long you have to start the next one in the chain.")]
        public float chainWindow = 0.4f;

        [Header("Dodge feedback")]
        public float trailTime = 0.25f;
        public int dustBurstStart = 6;
        public int dustBurstEnd = 4;
        [Range(0f, 1f)] public float dodgeRumbleLow = 0.15f;
        [Range(0f, 1f)] public float dodgeRumbleHigh = 0.35f;
        public float dodgeRumbleDuration = 0.12f;

        [Header("Hit feedback")]
        [Tooltip("Brief freeze when a hunter is hit (seconds, real time). 0 = off.")]
        public float hitStopDuration = 0.06f;
        [Tooltip("Camera shake strength in world units. 0 = off.")]
        public float hitShakeAmplitude = 0.25f;
        public float hitShakeDuration = 0.2f;
        [Range(0f, 1f)] public float hitRumbleLow = 0.6f;
        [Range(0f, 1f)] public float hitRumbleHigh = 0.9f;
        public float hitRumbleDuration = 0.2f;

        [Header("Melee attack (placeholder swing)")]
        [Tooltip("Wind-up before the hit lands.")]
        public float attackWindup = 0.08f;
        [Tooltip("Active phase after the hit (lunge + swing visual).")]
        public float attackActive = 0.10f;
        [Tooltip("Recovery after the swing before the hunter is free again.")]
        public float attackRecovery = 0.18f;
        public float attackRange = 2.2f;
        [Tooltip("Width of the swing cone in degrees.")]
        public float attackArcDegrees = 150f;
        public float attackDamage = 10f;
        [Tooltip("Knockback speed applied to what it hits.")]
        public float attackKnockback = 4f;
        [Tooltip("Small step forward during wind-up and active.")]
        public float attackLungeSpeed = 5f;
        [Tooltip("Hades-style: dodge can cancel an attack once this many seconds have passed.")]
        public bool attackCanDodgeCancel = true;
        public float attackDodgeCancelFrom = 0.08f;
        [Tooltip("Freeze when the hunter lands a hit (seconds, real time).")]
        public float attackHitStop = 0.05f;
        public float attackShake = 0.1f;

        [Header("Slime launcher")]
        [Tooltip("Maximum launcher charges.")]
        public float maxCharges = 3f;
        [Tooltip("Charges a hunter starts (and restarts) with.")]
        public float startCharges = 2f;
        [Tooltip("Charge restored each time a melee swing connects.")]
        public float chargePerMeleeHit = 0.5f;
        [Tooltip("Minimum time between launches.")]
        public float launchCooldown = 0.3f;
        [Tooltip("How long the cast pose lasts after launching.")]
        public float castDuration = 0.18f;
        [Range(0f, 1f), Tooltip("Movement speed multiplier while casting.")]
        public float castMoveMultiplier = 0.45f;
        [Tooltip("A dodge can cancel the cast after this many seconds.")]
        public float castDodgeCancelFrom = 0.06f;
        [Tooltip("Without the right stick, shots snap toward an enemy inside this cone (degrees). 0 = off.")]
        public float aimAssistAngle = 35f;
        public float aimAssistRange = 18f;
        public float muzzleHeight = 1f;
        public float launchShake = 0.08f;

        [Header("Downed / revive")]
        [Tooltip("How close the rescuer must be.")]
        public float reviveRange = 2.2f;
        [Tooltip("Seconds of holding Interact to revive.")]
        public float reviveTime = 1.5f;
        [Range(0.05f, 1f), Tooltip("Health restored on revive, as a fraction of max.")]
        public float reviveHealthFraction = 0.5f;
        [Tooltip("Seconds of invulnerability after being revived.")]
        public float reviveInvulnerability = 1.5f;
        [Tooltip("How fast revive progress drains when nobody is reviving (per second).")]
        public float reviveDecayPerSecond = 0.5f;

        [Header("Knockback")]
        [Tooltip("How quickly knockback fades (units/sec^2).")]
        public float knockbackDecay = 25f;

        /// <summary>Dash speed at a point in the dodge (0 = start, 1 = end).</summary>
        public float DodgeSpeedAt(float normalized) =>
            dodgeSpeed * Mathf.Lerp(startSpeedMultiplier, endSpeedMultiplier, Mathf.Clamp01(normalized));

        /// <summary>Is a dodge <paramref name="elapsed"/> seconds in currently invulnerable? Single source of truth for i-frames.</summary>
        public bool IsInvulnerableAt(float elapsed) =>
            elapsed >= iFrameStart && elapsed < iFrameStart + iFrameDuration && elapsed < dodgeDuration;

        public float AttackTotalTime => attackWindup + attackActive + attackRecovery;

        /// <summary>Time between the end of the i-frames and the end of the dash.</summary>
        public float RecoveryTime => Mathf.Max(0f, dodgeDuration - iFrameStart - iFrameDuration);

        void OnValidate() => Validate();

        /// <summary>Clamps values into sane ranges. Also called by the live tuning panel.</summary>
        public void Validate()
        {
            moveSpeed = Mathf.Max(0f, moveSpeed);
            acceleration = Mathf.Max(0.1f, acceleration);
            turnSpeed = Mathf.Max(1f, turnSpeed);

            dodgeDuration = Mathf.Max(0.05f, dodgeDuration);
            dodgeSpeed = Mathf.Max(0f, dodgeSpeed);
            startSpeedMultiplier = Mathf.Max(0f, startSpeedMultiplier);
            endSpeedMultiplier = Mathf.Max(0f, endSpeedMultiplier);
            iFrameStart = Mathf.Clamp(iFrameStart, 0f, dodgeDuration);
            iFrameDuration = Mathf.Clamp(iFrameDuration, 0f, dodgeDuration - iFrameStart);
            dodgeCooldown = Mathf.Max(0f, dodgeCooldown);
            inputBuffer = Mathf.Max(0f, inputBuffer);

            dodgeChainCount = Mathf.Clamp(dodgeChainCount, 1, 5);
            chainGap = Mathf.Max(0f, chainGap);
            chainWindow = Mathf.Max(0f, chainWindow);

            attackWindup = Mathf.Max(0f, attackWindup);
            attackActive = Mathf.Max(0f, attackActive);
            attackRecovery = Mathf.Max(0f, attackRecovery);
            attackRange = Mathf.Max(0.2f, attackRange);
            attackArcDegrees = Mathf.Clamp(attackArcDegrees, 10f, 360f);
            attackDamage = Mathf.Max(0f, attackDamage);
            attackKnockback = Mathf.Max(0f, attackKnockback);
            attackLungeSpeed = Mathf.Max(0f, attackLungeSpeed);
            attackDodgeCancelFrom = Mathf.Clamp(attackDodgeCancelFrom, 0f, AttackTotalTime);
            attackHitStop = Mathf.Max(0f, attackHitStop);
            attackShake = Mathf.Max(0f, attackShake);

            maxCharges = Mathf.Max(1f, maxCharges);
            startCharges = Mathf.Clamp(startCharges, 0f, maxCharges);
            chargePerMeleeHit = Mathf.Max(0f, chargePerMeleeHit);
            launchCooldown = Mathf.Max(0f, launchCooldown);
            castDuration = Mathf.Max(0.02f, castDuration);
            castDodgeCancelFrom = Mathf.Clamp(castDodgeCancelFrom, 0f, castDuration);
            aimAssistAngle = Mathf.Clamp(aimAssistAngle, 0f, 180f);
            aimAssistRange = Mathf.Max(1f, aimAssistRange);
            muzzleHeight = Mathf.Max(0.1f, muzzleHeight);
            launchShake = Mathf.Max(0f, launchShake);

            reviveRange = Mathf.Max(0.5f, reviveRange);
            reviveTime = Mathf.Max(0.1f, reviveTime);
            reviveInvulnerability = Mathf.Max(0f, reviveInvulnerability);
            reviveDecayPerSecond = Mathf.Max(0f, reviveDecayPerSecond);
            knockbackDecay = Mathf.Max(1f, knockbackDecay);

            trailTime = Mathf.Max(0f, trailTime);
            dustBurstStart = Mathf.Max(0, dustBurstStart);
            dustBurstEnd = Mathf.Max(0, dustBurstEnd);
            dodgeRumbleDuration = Mathf.Max(0f, dodgeRumbleDuration);

            hitStopDuration = Mathf.Max(0f, hitStopDuration);
            hitShakeAmplitude = Mathf.Max(0f, hitShakeAmplitude);
            hitShakeDuration = Mathf.Max(0f, hitShakeDuration);
            hitRumbleDuration = Mathf.Max(0f, hitRumbleDuration);
        }
    }
}
