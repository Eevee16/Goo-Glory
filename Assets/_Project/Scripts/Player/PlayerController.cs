using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GooGlory
{
    /// <summary>
    /// The hunter: camera-relative movement, dodge (i-frames + chaining), melee attack, downed and revive,
    /// as a small state machine. All numbers come from the shared PlayerTuning asset.
    /// Input comes from this player's own PlayerInput, so each hunter only hears their own device.
    /// Actions: Move, Dodge, Attack, Interact (hold to revive).
    ///
    /// States:  Idle/Move (free)  ->  Dodge | Attack | Reviving  ->  back to free
    ///          Downed (when health hits 0)  ->  Idle (when revived or the encounter retries)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerController : MonoBehaviour
    {
        /// <summary>All active hunters. Used by the camera rig, tether, HUDs, and the encounter manager.</summary>
        public static readonly List<PlayerController> All = new List<PlayerController>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();   // keeps things clean with Domain Reload disabled

        public enum State { Idle, Move, Dodge, Attack, Cast, Reviving, Downed }

        [Header("Tuning")]
        [SerializeField, Tooltip("Shared tuning asset. If empty, built-in defaults are used.")]
        PlayerTuning tuning;

        [Header("Co-op")]
        [SerializeField, Tooltip("If on, hunters walk through each other instead of blocking.")]
        bool passThroughOtherPlayers = true;

        [Header("Placeholder visuals")]
        [SerializeField] Color iFrameColor = new Color(0.65f, 0.95f, 1f);
        [SerializeField] Color hitFlashColor = new Color(1f, 0.15f, 0.15f);
        [SerializeField] Color downedColor = new Color(0.35f, 0.35f, 0.38f);
        [SerializeField] Color[] playerColors =
        {
            new Color(0.95f, 0.55f, 0.20f),   // P1 orange
            new Color(0.20f, 0.75f, 0.75f)    // P2 teal
        };

        CharacterController cc;
        PlayerInput playerInput;
        PlayerHealth health;
        InputAction moveAction, dodgeAction, attackAction, interactAction;
        InputAction launchAAction, launchBAction, aimAction, pointerAction, cycle1Action, cycle2Action;
        SlimeLauncher launcher;

        static readonly List<Vector3> aimScratch = new List<Vector3>();

        readonly ActionBuffer buffer = new ActionBuffer();
        readonly DodgeChain chain = new DodgeChain();

        Vector2 moveInput;
        Vector3 horizontalVelocity;
        Vector3 knockbackVelocity;
        float verticalVelocity;

        // dodge
        Vector3 dodgeDir;
        float dodgeStartTime = -999f;
        float nextDodgeTime;
        // cast (slime launcher)
        float castStartTime;
        // attack
        Vector3 attackDir;
        float attackStartTime = -999f;
        bool attackHitDone;
        // revive
        PlayerController reviveTarget;
        float lastReviveTick = -999f;
        float reviveInvulnUntil = -1f;
        // visuals
        float hitFlashUntil = -1f;

        // pressure gauge for linked shots (shared between twins)
        float pressure;          // 0-3 gauge: each melee hit adds 1, launch resets to 0
        float pressureStartTime; // when current pressure began
        bool pressureShared;     // both hunters contribute to same gauge

        Renderer bodyRenderer;
        Material bodyMaterial;
        Transform bodyT;
        Vector3 bodyBaseScale, bodyBasePos;
        Color baseColor = Color.white;

        public State CurrentState { get; private set; } = State.Idle;
        public bool IsDowned => CurrentState == State.Downed;
        /// <summary>True only during the dodge's i-frame window (used for the "dodged" stat).</summary>
        public bool IsDodgeInvulnerable { get; private set; }
        /// <summary>Any invulnerability: dodge i-frames, post-revive protection, or being downed.</summary>
        public bool IsInvulnerable => IsDodgeInvulnerable || IsDowned || Time.time < reviveInvulnUntil;
        public float ReviveProgress { get; private set; }
        public SlimeLauncher Launcher => launcher;

        /// <summary>True if this hunter plays with keyboard + mouse (so the cursor aims).</summary>
        public bool UsesMouse
        {
            get
            {
                if (playerInput == null) return false;
                foreach (var d in playerInput.devices)
                    if (d is Mouse) return true;
                return false;
            }
        }

        /// <summary>
        /// The on-screen name of the control bound to an action for THIS hunter's device, e.g. "Space" on keyboard,
        /// "B" on an Xbox pad, "Circle" on a PlayStation pad.
        /// </summary>
        public string Prompt(string actionName)
        {
            var action = playerInput != null ? playerInput.actions.FindAction(actionName) : null;
            if (action == null) return "?";
            string text = action.GetBindingDisplayString(default(InputBinding.DisplayStringOptions), playerInput.currentControlScheme);
            return string.IsNullOrEmpty(text) ? "?" : text;
        }

        /// <summary>Mouse cursor position in screen pixels (origin bottom-left), for hunters who use the mouse.</summary>
        public bool TryGetPointerScreenPosition(out Vector2 screenPosition)
        {
            screenPosition = Vector2.zero;
            if (pointerAction == null || !UsesMouse) return false;
            screenPosition = pointerAction.ReadValue<Vector2>();
            return true;
        }

        public int PlayerIndex => playerInput != null ? playerInput.playerIndex : 0;
        public string ControlScheme => playerInput != null ? playerInput.currentControlScheme : "-";
        public Color BaseColor => baseColor;
        /// <summary>Seconds since the last dodge started (very large if never).</summary>
        public float DodgeElapsed => Time.time - dodgeStartTime;
        /// <summary>Seconds since the last attack started (very large if never).</summary>
        public float AttackElapsed => Time.time - attackStartTime;

        /// <summary>Shared tuning asset (never null; falls back to built-in defaults).</summary>
        public PlayerTuning Tuning
        {
            get
            {
                if (tuning == null)
                {
                    tuning = ScriptableObject.CreateInstance<PlayerTuning>();
                    tuning.name = "PlayerTuning (runtime defaults)";
                    Debug.LogWarning($"[{name}] No PlayerTuning assigned; using built-in defaults.", this);
                }
                return tuning;
            }
        }

        public event Action DodgeStarted;
        public event Action DodgeEnded;
        public event Action AttackStarted;
        /// <summary>Fires at the moment the swing connects (after wind-up).</summary>
        public event Action AttackActiveStarted;
        public event Action AttackEnded;
        /// <summary>Hook for the slime-launcher charge recovery: argument = number of targets hit.</summary>
        public event Action<int> MeleeHitLanded;
        public event Action Downed;
        public event Action Revived;
        /// <summary>A slime shot was fired (argument = the reaction that was launched).</summary>
        public event Action<Reaction> Launched;
        /// <summary>The launch button was pressed with no charge (or on cooldown).</summary>
        public event Action LaunchFailed;

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            playerInput = GetComponent<PlayerInput>();
            health = GetComponent<PlayerHealth>();
            launcher = GetComponent<SlimeLauncher>();

            bodyRenderer = GetComponentInChildren<Renderer>();
            if (bodyRenderer != null)
            {
                bodyMaterial = bodyRenderer.material;   // per-player instance
                bodyT = bodyRenderer.transform;
                bodyBaseScale = bodyT.localScale;
                bodyBasePos = bodyT.localPosition;
            }
        }

        void OnEnable()
        {
            if (All.Contains(this)) return;
            ApplyPlayerCollisionRules();
            All.Add(this);
        }

        void OnDisable() => All.Remove(this);

        void Start()
        {
            // PlayerInput clones the action asset per player; use our own copies.
            moveAction = playerInput.actions.FindAction("Move", true);
            dodgeAction = playerInput.actions.FindAction("Dodge", true);
            attackAction = playerInput.actions.FindAction("Attack", true);
            interactAction = playerInput.actions.FindAction("Interact", true);
            launchAAction = playerInput.actions.FindAction("LaunchA", true);
            launchBAction = playerInput.actions.FindAction("LaunchB", true);
            aimAction = playerInput.actions.FindAction("Aim", true);
            cycle1Action = playerInput.actions.FindAction("CycleSlot1", true);
            cycle2Action = playerInput.actions.FindAction("CycleSlot2", true);
            pointerAction = playerInput.actions.FindAction("Pointer", true);
            dodgeAction.performed += OnDodgePerformed;
            attackAction.performed += OnAttackPerformed;
            launchAAction.performed += OnLaunchAPerformed;
            launchBAction.performed += OnLaunchBPerformed;
            cycle1Action.performed += OnCycle1Performed;
            cycle2Action.performed += OnCycle2Performed;

            baseColor = playerColors[PlayerIndex % playerColors.Length];
            if (health != null) health.Damaged += OnDamaged;
            ApplyVisuals();
        }

        void OnDestroy()
        {
            if (dodgeAction != null) dodgeAction.performed -= OnDodgePerformed;
            if (attackAction != null) attackAction.performed -= OnAttackPerformed;
            if (launchAAction != null) launchAAction.performed -= OnLaunchAPerformed;
            if (launchBAction != null) launchBAction.performed -= OnLaunchBPerformed;
            if (cycle1Action != null) cycle1Action.performed -= OnCycle1Performed;
            if (cycle2Action != null) cycle2Action.performed -= OnCycle2Performed;
            if (health != null) health.Damaged -= OnDamaged;
            if (bodyMaterial != null) Destroy(bodyMaterial);
        }

        // ------------------------------------------------------------------ public API

        /// <summary>Safe teleport for a CharacterController.</summary>
        public void Teleport(Vector3 position)
        {
            cc.enabled = false;
            transform.position = position;
            cc.enabled = true;
            ApplyPlayerCollisionRules();   // toggling a collider can reset ignore-collision pairs
        }

        /// <summary>Pushes the hunter (e.g. from a hit). Fades out over time.</summary>
        public void ApplyKnockback(Vector3 velocity) => knockbackVelocity = velocity;

        /// <summary>Called by PlayerHealth when health reaches 0.</summary>
        public void GoDown()
        {
            if (IsDowned) return;
            InterruptActions();
            CurrentState = State.Downed;
            horizontalVelocity = Vector3.zero;
            ReviveProgress = 0f;
            buffer.Clear();
            Downed?.Invoke();
        }

        /// <summary>Gets a downed hunter back on their feet.</summary>
        public void Revive(float healthFraction, float invulnerabilitySeconds)
        {
            if (!IsDowned) return;
            CurrentState = State.Idle;
            ReviveProgress = 0f;
            if (health != null) health.Restore(healthFraction);
            reviveInvulnUntil = Time.time + invulnerabilitySeconds;
            Revived?.Invoke();
        }

        /// <summary>Full reset for an encounter retry: standing, full health, back at the given position.</summary>
        public void ResetForRetry(Vector3 position)
        {
            InterruptActions();
            CurrentState = State.Idle;
            ReviveProgress = 0f;
            horizontalVelocity = knockbackVelocity = Vector3.zero;
            verticalVelocity = 0f;
            buffer.Clear();
            chain.Reset();
            nextDodgeTime = 0f;
            reviveInvulnUntil = Time.time + 1f;
            if (health != null) health.ResetStats();
            if (launcher != null) launcher.ResetCharges();
            Teleport(position);
        }

        /// <summary>Called by a rescuer each frame they hold Interact. Returns true when the revive completes.</summary>
        bool AddReviveProgress(float amount)
        {
            lastReviveTick = Time.time;
            ReviveProgress = Mathf.Min(1f, ReviveProgress + amount);
            return ReviveProgress >= 1f;
        }

        // ------------------------------------------------------------------ input

        void OnDodgePerformed(InputAction.CallbackContext ctx)
        {
            var t = Tuning;
            float extra = 0f;

            // Pressing dodge mid-dash with a chain available: keep the press alive until the next dash can start.
            if (CurrentState == State.Dodge && chain.CanChainAgain(t.dodgeChainCount))
                extra = Mathf.Max(0f, t.dodgeDuration - (Time.time - dodgeStartTime)) + t.chainGap;

            buffer.Press(BufferedAction.Dodge, Time.time, t.inputBuffer + extra);
        }

        void OnAttackPerformed(InputAction.CallbackContext ctx)
        {
            if (!IsUiClick(ctx)) buffer.Press(BufferedAction.Attack, Time.time, Tuning.inputBuffer);
        }

        void OnLaunchAPerformed(InputAction.CallbackContext ctx)
        {
            if (!IsUiClick(ctx)) buffer.Press(BufferedAction.LaunchA, Time.time, Tuning.inputBuffer);
        }

        void OnLaunchBPerformed(InputAction.CallbackContext ctx)
        {
            if (!IsUiClick(ctx)) buffer.Press(BufferedAction.LaunchB, Time.time, Tuning.inputBuffer);
        }

        /// <summary>A mouse click on the tuning panel is for the panel, not an attack.</summary>
        static bool IsUiClick(InputAction.CallbackContext ctx) =>
            ctx.control != null && ctx.control.device is Mouse && TuningPanel.PointerOverUi;

        // Testing helpers until the lobby exists: swap the slime in a slot.
        void OnCycle1Performed(InputAction.CallbackContext ctx) { if (!IsDowned && launcher != null) launcher.CycleSlot(1); }
        void OnCycle2Performed(InputAction.CallbackContext ctx) { if (!IsDowned && launcher != null) launcher.CycleSlot(2); }

        void OnDamaged(DamageInfo info) => hitFlashUntil = Time.time + 0.15f;

        // ------------------------------------------------------------------ update loop

        void Update()
        {
            moveInput = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();

            // Pressure decay over time (3-second window to link shots)
            if (pressure > 0f && Time.time - pressureStartTime > 3f)
                pressure = 0f;

            switch (CurrentState)
            {
                case State.Idle:
                case State.Move:     TickFree();     break;
                case State.Dodge:    TickDodge();    break;
                case State.Attack:   TickAttack();   break;
                case State.Cast:     TickCast();     break;
                case State.Reviving: TickReviving(); break;
                case State.Downed:   TickDowned();   break;
            }

            ApplyMotion();
            ApplyTether();
            ApplyVisuals();
        }

        // ---- free movement (Idle / Move) ----

        void TickFree()
        {
            var t = Tuning;
            float now = Time.time;

            Vector3 desired = IsometricCameraRig.ToWorld(moveInput) * t.moveSpeed;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desired, t.acceleration * Time.deltaTime);

            if (desired.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(desired.normalized, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, t.turnSpeed * Time.deltaTime);
            }
            CurrentState = desired.sqrMagnitude > 0.01f ? State.Move : State.Idle;

            // Priority: dodge > attack > revive.
            if (now >= nextDodgeTime && buffer.TryConsume(BufferedAction.Dodge, now))
            {
                StartDodge();
                TickDodge();   // apply the first dodge frame immediately (no one-frame lag)
                return;
            }
            if (buffer.TryConsume(BufferedAction.Attack, now))
            {
                StartAttack();
                TickAttack();
                return;
            }
            if (launcher != null)
            {
                bool a = buffer.TryConsume(BufferedAction.LaunchA, now);
                bool b = !a && buffer.TryConsume(BufferedAction.LaunchB, now);
                if ((a || b) && TryStartCast(reversed: b))
                {
                    TickCast();
                    return;
                }
            }
            if (interactAction != null && interactAction.IsPressed())
            {
                var target = FindReviveTarget();
                if (target != null) StartReviving(target);
            }
        }

        // ---- dodge ----

        void StartDodge()
        {
            chain.OnDodgeStart(Time.time);
            CurrentState = State.Dodge;
            dodgeStartTime = Time.time;

            // Dodge toward input; with no input, dodge the way we're facing.
            dodgeDir = moveInput.sqrMagnitude > 0.1f
                ? IsometricCameraRig.ToWorld(moveInput).normalized
                : transform.forward;
            transform.rotation = Quaternion.LookRotation(dodgeDir, Vector3.up);

            DodgeStarted?.Invoke();
        }

        void TickDodge()
        {
            var t = Tuning;
            float elapsed = Time.time - dodgeStartTime;

            IsDodgeInvulnerable = t.IsInvulnerableAt(elapsed);
            horizontalVelocity = dodgeDir * t.DodgeSpeedAt(elapsed / t.dodgeDuration);

            if (elapsed >= t.dodgeDuration) EndDodge();
        }

        void EndDodge()
        {
            var t = Tuning;
            CurrentState = State.Idle;
            IsDodgeInvulnerable = false;
            nextDodgeTime = chain.OnDodgeEnd(Time.time, t.dodgeChainCount, t.chainGap, t.chainWindow, t.dodgeCooldown);
            horizontalVelocity = dodgeDir * t.moveSpeed;   // carry momentum into normal movement
            DodgeEnded?.Invoke();
        }

        // ---- melee attack ----

        void StartAttack()
        {
            CurrentState = State.Attack;
            attackStartTime = Time.time;
            attackHitDone = false;

            // Swing toward the aim (right stick or mouse cursor), else toward movement, else the way we're facing.
            if (TryGetExplicitAim(out Vector3 aimed, out _)) attackDir = aimed;
            else if (moveInput.sqrMagnitude > 0.1f) attackDir = IsometricCameraRig.ToWorld(moveInput).normalized;
            else attackDir = transform.forward;
            transform.rotation = Quaternion.LookRotation(attackDir, Vector3.up);

            AttackStarted?.Invoke();
        }

        void TickAttack()
        {
            var t = Tuning;
            float now = Time.time;
            float elapsed = now - attackStartTime;

            // Hades-style: dodge can cancel the swing.
            if (t.attackCanDodgeCancel && elapsed >= t.attackDodgeCancelFrom
                && now >= nextDodgeTime && buffer.TryConsume(BufferedAction.Dodge, now))
            {
                EndAttack();
                StartDodge();
                TickDodge();
                return;
            }

            // Small lunge during wind-up + active, then glide to a stop.
            float lungeEnd = t.attackWindup + t.attackActive;
            horizontalVelocity = elapsed < lungeEnd
                ? attackDir * t.attackLungeSpeed
                : Vector3.MoveTowards(horizontalVelocity, Vector3.zero, t.acceleration * Time.deltaTime);

            if (!attackHitDone && elapsed >= t.attackWindup)
            {
                attackHitDone = true;
                PerformAttackHit();
                AttackActiveStarted?.Invoke();
            }

            if (elapsed >= t.AttackTotalTime) EndAttack();
        }

        void PerformAttackHit()
        {
            var t = Tuning;
            Vector3 origin = transform.position + Vector3.up;
            var info = DamageInfo.Create(t.attackDamage, Team.Player, gameObject, transform.position, t.attackKnockback);
            int landed = Hitbox.Arc(origin, attackDir, t.attackRange, t.attackArcDegrees, info);
            if (landed > 0) MeleeHitLanded?.Invoke(landed);

            // Add pressure on melee hit (shared between twins)
            pressure += 1f;
            pressureStartTime = Time.time;
        }

        void EndAttack()
        {
            CurrentState = State.Idle;
            AttackEnded?.Invoke();
        }

        // ---- slime launcher ----

        /// <param name="reversed">false = slot 1 then slot 2 (LaunchA), true = slot 2 then slot 1 (LaunchB).</param>
        bool TryStartCast(bool reversed)
        {
            var t = Tuning;
            if (!launcher.CanLaunch(Time.time))
            {
                LaunchFailed?.Invoke();
                return false;
            }

            // Check for linked shot: both hunters must have pressure >= 3 and be within range
            bool linked = pressure >= 3f && OtherHunter() != null && OtherHunter().pressure >= 3f
                        && Vector3.Distance(transform.position, OtherHunter()?.transform.position ?? Vector3.zero) < t.launchCooldown * 2f;

            Vector3 aim = ResolveAim(out float aimDistance);
            transform.rotation = Quaternion.LookRotation(aim, Vector3.up);

            Vector3 muzzle = transform.position + Vector3.up * t.muzzleHeight + aim * 0.8f;
            Reaction reaction = launcher.Launch(reversed, muzzle, aim, aimDistance);
            if (reaction == null) return false;

            // If linked shot, both hunters contribute pressure and get shared effect
            if (linked && OtherHunter() != null)
            {
                OtherHunter().pressure = 0f;  // Reset other hunter's pressure
                pressure = 0f;                 // Reset this hunter's pressure
                // Launch linked reaction - both gel cartridges merge
                Launched?.Invoke(reaction);
            }
            else
            {
                // Normal launch - reset pressure after launch
                pressure = 0f;
                Launched?.Invoke(reaction);
            }

            CurrentState = State.Cast;
            castStartTime = Time.time;
            return true;
        }

        PlayerController OtherHunter()
        {
            foreach (var p in PlayerController.All)
                if (p != this) return p;
            return null;
        }

        /// <summary>
        /// Explicit aim: the right stick, or the mouse cursor for keyboard + mouse hunters. distance is how far
        /// the cursor is from the hunter (lobs land there); it is 0 for the stick.
        /// </summary>
        bool TryGetExplicitAim(out Vector3 direction, out float distance)
        {
            distance = 0f;

            Vector2 stick = aimAction != null ? aimAction.ReadValue<Vector2>() : Vector2.zero;
            if (stick.sqrMagnitude > 0.16f)
            {
                direction = IsometricCameraRig.ToWorld(stick).normalized;
                direction.y = 0f;
                return direction.sqrMagnitude > 1e-4f;
            }

            return TryGetPointerAim(out direction, out distance);
        }

        /// <summary>Where the mouse cursor points on the ground plane (at chest height), as a direction from the hunter.</summary>
        bool TryGetPointerAim(out Vector3 direction, out float distance)
        {
            direction = Vector3.zero;
            distance = 0f;
            if (pointerAction == null || !UsesMouse) return false;

            var rig = IsometricCameraRig.Instance;
            Camera cam = rig != null ? rig.Camera : Camera.main;
            if (cam == null) return false;

            Ray ray = cam.ScreenPointToRay(pointerAction.ReadValue<Vector2>());
            var plane = new Plane(Vector3.up, transform.position + Vector3.up);   // chest height matches where bodies are on screen
            if (!plane.Raycast(ray, out float enter)) return false;

            Vector3 flat = ray.GetPoint(enter) - transform.position;
            flat.y = 0f;
            if (flat.magnitude < 0.6f) return false;   // cursor is on top of the hunter: keep the current facing

            distance = flat.magnitude;
            direction = flat / distance;
            return true;
        }

        /// <summary>
        /// Aim priority: right stick or mouse cursor, then movement direction, then facing. Without explicit aim,
        /// shots snap to an enemy inside the aim-assist cone. distance is the range to the aimed point (0 = none).
        /// </summary>
        Vector3 ResolveAim(out float distance)
        {
            var t = Tuning;

            if (TryGetExplicitAim(out Vector3 explicitDir, out distance)) return explicitDir;

            Vector3 dir = moveInput.sqrMagnitude > 0.1f ? IsometricCameraRig.ToWorld(moveInput).normalized : transform.forward;
            dir.y = 0f;
            if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
            dir.Normalize();

            if (t.aimAssistAngle > 0f)
            {
                aimScratch.Clear();
                foreach (var e in EnemyBase.All)
                    if (e != null && e.IsTargetable) aimScratch.Add(e.transform.position);

                if (AimMath.TryPickTarget(transform.position, dir, aimScratch, t.aimAssistAngle, t.aimAssistRange,
                        out Vector3 assisted, out float d))
                {
                    distance = d;
                    return assisted;
                }
            }
            return dir;
        }

        void TickCast()
        {
            var t = Tuning;
            float now = Time.time;
            float elapsed = now - castStartTime;

            // A dodge can cancel the cast.
            if (elapsed >= t.castDodgeCancelFrom && now >= nextDodgeTime && buffer.TryConsume(BufferedAction.Dodge, now))
            {
                CurrentState = State.Idle;
                StartDodge();
                TickDodge();
                return;
            }

            // Slowed movement while casting; facing stays on the shot.
            Vector3 desired = IsometricCameraRig.ToWorld(moveInput) * (t.moveSpeed * t.castMoveMultiplier);
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desired, t.acceleration * Time.deltaTime);

            if (elapsed >= t.castDuration) CurrentState = State.Idle;
        }

        // ---- revive ----

        PlayerController FindReviveTarget()
        {
            float range = Tuning.reviveRange;
            PlayerController best = null;
            float bestDist = float.MaxValue;
            foreach (var other in All)
            {
                if (other == this || !other.IsDowned) continue;
                float d = HorizontalDistance(other);
                if (d <= range && d < bestDist) { best = other; bestDist = d; }
            }
            return best;
        }

        float HorizontalDistance(PlayerController other)
        {
            Vector3 d = other.transform.position - transform.position;
            d.y = 0f;
            return d.magnitude;
        }

        void StartReviving(PlayerController target)
        {
            reviveTarget = target;
            CurrentState = State.Reviving;
            horizontalVelocity = Vector3.zero;
        }

        void TickReviving()
        {
            var t = Tuning;
            float now = Time.time;
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, Vector3.zero, t.acceleration * Time.deltaTime);

            // Dodge always gets you out of a revive.
            if (now >= nextDodgeTime && buffer.TryConsume(BufferedAction.Dodge, now))
            {
                reviveTarget = null;
                StartDodge();
                TickDodge();
                return;
            }

            bool valid = reviveTarget != null && reviveTarget.IsDowned
                && interactAction != null && interactAction.IsPressed()
                && HorizontalDistance(reviveTarget) <= t.reviveRange * 1.25f;
            if (!valid)
            {
                reviveTarget = null;
                CurrentState = State.Idle;
                return;
            }

            Vector3 toTarget = reviveTarget.transform.position - transform.position;
            toTarget.y = 0f;
            if (toTarget.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(toTarget.normalized, Vector3.up);

            if (reviveTarget.AddReviveProgress(Time.deltaTime / t.reviveTime))
            {
                var rescued = reviveTarget;
                reviveTarget = null;
                CurrentState = State.Idle;
                rescued.Revive(t.reviveHealthFraction, t.reviveInvulnerability);
            }
        }

        // ---- downed ----

        void TickDowned()
        {
            horizontalVelocity = Vector3.zero;

            // Progress drains if nobody is actively reviving.
            if (ReviveProgress > 0f && Time.time - lastReviveTick > 0.1f)
                ReviveProgress = Mathf.Max(0f, ReviveProgress - Tuning.reviveDecayPerSecond * Time.deltaTime);
        }

        /// <summary>Cleanly leaves whatever action is running (so effects and events don't get stuck).</summary>
        void InterruptActions()
        {
            switch (CurrentState)
            {
                case State.Dodge:
                    IsDodgeInvulnerable = false;
                    DodgeEnded?.Invoke();
                    break;
                case State.Attack:
                    AttackEnded?.Invoke();
                    break;
                case State.Reviving:
                    reviveTarget = null;
                    break;
            }
        }

        // ------------------------------------------------------------------ motion

        void ApplyMotion()
        {
            var t = Tuning;
            if (cc.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            else verticalVelocity += t.gravity * Time.deltaTime;

            knockbackVelocity = Vector3.MoveTowards(knockbackVelocity, Vector3.zero, t.knockbackDecay * Time.deltaTime);

            cc.Move((horizontalVelocity + knockbackVelocity + Vector3.up * verticalVelocity) * Time.deltaTime);
        }

        void ApplyPlayerCollisionRules()
        {
            foreach (var other in All)
                if (other != null && other != this && other.cc != null)
                    Physics.IgnoreCollision(cc, other.cc, passThroughOtherPlayers);
        }

        /// <summary>Keeps hunters within one screen of each other (see IsometricCameraRig tether settings).</summary>
        void ApplyTether()
        {
            var rig = IsometricCameraRig.Instance;
            if (rig == null) return;

            Vector3 pos = transform.position;
            Vector3 delta = rig.ConstrainToFrame(this, pos, Time.deltaTime) - pos;
            if (delta.sqrMagnitude > 1e-6f) cc.Move(delta);
        }

        void ApplyVisuals()
        {
            if (bodyMaterial == null) return;

            // Placeholder poses: squashed low while dodging, flat on the ground when downed.
            Vector3 scale = bodyBaseScale, pos = bodyBasePos;
            if (CurrentState == State.Dodge)
            {
                scale = new Vector3(bodyBaseScale.x * 1.15f, bodyBaseScale.y * 0.55f, bodyBaseScale.z * 1.15f);
                pos = new Vector3(bodyBasePos.x, bodyBasePos.y * 0.55f, bodyBasePos.z);
            }
            else if (CurrentState == State.Downed)
            {
                scale = new Vector3(bodyBaseScale.x * 1.3f, bodyBaseScale.y * 0.3f, bodyBaseScale.z * 1.3f);
                pos = new Vector3(bodyBasePos.x, bodyBasePos.y * 0.3f, bodyBasePos.z);
            }
            bodyT.localScale = scale;
            bodyT.localPosition = pos;

            Color c = baseColor;
            if (IsDowned) c = downedColor;
            else if (Time.time < hitFlashUntil) c = hitFlashColor;
            else if (IsInvulnerable) c = iFrameColor;
            bodyMaterial.color = c;
        }
    }
}
