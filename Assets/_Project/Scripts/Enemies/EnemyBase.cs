using System;
using System.Collections.Generic;
using UnityEngine;

namespace GooGlory
{
    /// <summary>
    /// Shared enemy plumbing: health and damage, defeat and reset, status effects (stun, slow, pull),
    /// knockback, a flash on hit, and helpers for finding and facing hunters. Subclasses implement Tick().
    /// </summary>
    public abstract class EnemyBase : MonoBehaviour, IDamageable, IResettable
    {
        public static readonly List<EnemyBase> All = new List<EnemyBase>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => All.Clear();

        const float ImpulseDecay = 20f;

        [Header("Enemy")]
        [SerializeField] string displayName = "Enemy";
        [SerializeField] protected float maxHealth = 50f;

        protected CharacterController cc;
        protected Renderer bodyRenderer;
        protected Material bodyMat;
        protected Color baseColor = Color.white;

        float stunUntil = -1f, slowUntil = -1f, slowFactor = 1f, flashUntil = -1f, defeatTime;
        Vector3 impulse;
        Vector3 homePosition;
        Quaternion homeRotation;
        readonly List<Renderer> hiddenRenderers = new List<Renderer>();

        public Team Team => Team.Enemy;
        public string DisplayName => displayName;
        public float Health { get; protected set; }
        public float MaxHealth => maxHealth;
        public bool IsDefeated { get; private set; }
        /// <summary>Set by the wave spawner: these enemies are destroyed on defeat and replaced by the spawner on retry.</summary>
        public bool ManagedBySpawner { get; set; }
        public bool IsStunned => Time.time < stunUntil;
        public float SpeedMultiplier => Time.time < slowUntil ? slowFactor : 1f;

        /// <summary>Radius used to decide whether an area effect reaches this enemy.</summary>
        public virtual float BodyRadius => 0.6f;
        /// <summary>Can the hunters aim at / hurt this enemy right now?</summary>
        public virtual bool IsTargetable => !IsDefeated;

        protected virtual bool CanBeStunned => true;
        protected virtual bool ImmuneToForcedMovement => false;
        /// <summary>0 = normal slow, 1 = immune to slows.</summary>
        protected virtual float SlowResistance => 0f;
        /// <summary>Seconds after defeat before it comes back. Negative = never (until the encounter retries).</summary>
        protected virtual float RespawnDelay => -1f;
        protected virtual Color StateColor => baseColor;

        public event Action<EnemyBase> Defeated;

        protected virtual void Awake()
        {
            cc = GetComponent<CharacterController>();
            bodyRenderer = GetComponentInChildren<Renderer>();
            if (bodyRenderer != null)
            {
                bodyMat = bodyRenderer.material;
                baseColor = bodyMat.color;
            }
            Health = maxHealth;
            homePosition = transform.position;
            homeRotation = transform.rotation;
        }

        protected virtual void OnEnable()
        {
            if (!All.Contains(this)) All.Add(this);
            EncounterManager.Register(this);
        }

        protected virtual void OnDisable()
        {
            All.Remove(this);
            EncounterManager.Unregister(this);
        }

        protected virtual void OnDestroy()
        {
            if (bodyMat != null) Destroy(bodyMat);
        }

        protected virtual void Update()
        {
            if (IsDefeated)
            {
                if (RespawnDelay >= 0f && Time.time - defeatTime >= RespawnDelay) ResetForRetry();
                return;
            }

            TickImpulse(Time.deltaTime);
            if (!IsStunned) Tick();
            UpdateColor();
        }

        /// <summary>Per-frame behavior. Not called while stunned or defeated.</summary>
        protected abstract void Tick();

        // ------------------------------------------------------------------ damage

        public bool TakeDamage(in DamageInfo info)
        {
            if (IsDefeated || !IsTargetable || !Hitbox.CanDamage(info.sourceTeam, Team)) return false;

            float applied = ModifyDamage(info);
            Health = Mathf.Max(0f, Health - applied);
            flashUntil = Time.time + 0.1f;

            if (info.knockback > 0f && !ImmuneToForcedMovement)
            {
                Vector3 dir = info.KnockbackDirection(transform.position);
                if (dir != Vector3.zero) impulse += dir * info.knockback;
            }

            OnDamaged(info, applied);
            if (Health <= 0f) Defeat();
            return true;
        }

        /// <summary>Lets subclasses scale damage (the boss takes bonus reaction damage at its weak point).</summary>
        protected virtual float ModifyDamage(in DamageInfo info) => info.amount;

        protected virtual void OnDamaged(in DamageInfo info, float applied) { }

        /// <summary>Called for every enemy caught in a reaction's area (the boss drains defiance here).</summary>
        public virtual void OnReaction(Reaction reaction, Vector3 point, float intensity) { }

        protected void Defeat()
        {
            if (IsDefeated) return;
            IsDefeated = true;
            defeatTime = Time.time;

            foreach (var r in GetComponentsInChildren<Renderer>())
                if (r.enabled) { r.enabled = false; hiddenRenderers.Add(r); }
            foreach (var col in GetComponentsInChildren<Collider>()) col.enabled = false;

            OnDefeated();
            Defeated?.Invoke(this);
            if (ManagedBySpawner) Destroy(gameObject, 0.5f);
        }

        protected virtual void OnDefeated() { }

        public virtual void ResetForRetry()
        {
            if (ManagedBySpawner) return;   // the spawner clears and respawns its enemies

            IsDefeated = false;
            Health = maxHealth;
            stunUntil = slowUntil = flashUntil = -1f;
            slowFactor = 1f;
            impulse = Vector3.zero;

            foreach (var r in hiddenRenderers) if (r != null) r.enabled = true;
            hiddenRenderers.Clear();
            foreach (var col in GetComponentsInChildren<Collider>(true)) col.enabled = true;

            if (cc != null) cc.enabled = false;
            transform.SetPositionAndRotation(homePosition, homeRotation);
            if (cc != null) cc.enabled = true;

            OnReset();
        }

        protected virtual void OnReset() { }

        // ------------------------------------------------------------------ status effects

        public void ApplyStun(float duration)
        {
            if (!CanBeStunned || IsDefeated || duration <= 0f) return;
            stunUntil = Mathf.Max(stunUntil, Time.time + duration);
            OnStunned();
        }

        /// <summary>Slows movement to <paramref name="factor"/> (0.4 = 40% speed) for the given time.</summary>
        public void ApplySlow(float factor, float duration)
        {
            if (IsDefeated || duration <= 0f) return;
            float effective = 1f - (1f - Mathf.Clamp01(factor)) * (1f - SlowResistance);
            slowFactor = Time.time < slowUntil ? Mathf.Min(slowFactor, effective) : effective;
            slowUntil = Mathf.Max(slowUntil, Time.time + duration);
        }

        /// <summary>Drags the enemy toward a point.</summary>
        public void ApplyPull(Vector3 center, float strength)
        {
            if (ImmuneToForcedMovement || IsDefeated) return;
            Vector3 d = center - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            impulse += d.normalized * strength;
        }

        /// <summary>Subclasses cancel their current attack here.</summary>
        protected virtual void OnStunned() { }

        // ------------------------------------------------------------------ helpers

        void TickImpulse(float dt)
        {
            if (impulse.sqrMagnitude < 0.0001f) return;
            StepMove(impulse * dt);
            impulse = Vector3.MoveTowards(impulse, Vector3.zero, ImpulseDecay * dt);
        }

        protected void StepMove(Vector3 delta)
        {
            if (cc != null && cc.enabled) cc.Move(delta);
            else transform.position += delta;
        }

        protected Transform NearestHunter(out float distance)
        {
            Transform best = null;
            distance = float.MaxValue;
            foreach (var p in PlayerController.All)
            {
                if (p.IsDowned) continue;
                Vector3 d = p.transform.position - transform.position;
                d.y = 0f;
                float m = d.magnitude;
                if (m < distance) { distance = m; best = p.transform; }
            }
            return best;
        }

        protected Vector3 FlatDirectionTo(Vector3 worldPos)
        {
            Vector3 d = worldPos - transform.position;
            d.y = 0f;
            return d.sqrMagnitude < 1e-4f ? transform.forward : d.normalized;
        }

        protected void FaceTowards(Vector3 worldPos, float degreesPerSecond, float dt)
        {
            Vector3 d = worldPos - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.001f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(d.normalized, Vector3.up), degreesPerSecond * dt);
        }

        protected Material TelegraphTemplate => bodyRenderer != null ? bodyRenderer.sharedMaterial : null;

        void UpdateColor()
        {
            if (bodyMat == null) return;
            Color c = StateColor;
            if (IsStunned) c = Color.Lerp(c, new Color(1f, 0.95f, 0.4f), 0.5f);
            if (Time.time < flashUntil) c = Color.white;
            bodyMat.color = c;
        }
    }
}
