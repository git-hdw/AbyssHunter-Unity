using System;
using UnityEngine;

namespace AbyssHunter.Combat
{
    public sealed class Health : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] private int maximumHealth = 100;
        [SerializeField] private bool destroyOnDeath = true;
        [SerializeField, Min(0f)] private float destroyDelay = 1f;

        public int CurrentHealth { get; private set; }
        private int expeditionBonus;
        public int MaximumHealth => maximumHealth + expeditionBonus;
        public bool IsDead => CurrentHealth <= 0;
        public bool IsInvulnerable { get; private set; }
        private float guardUntil = float.NegativeInfinity;
        private float perfectDodgeUntil = float.NegativeInfinity;
        public bool HasGuard => Time.time < guardUntil;

        public event Action<int, int> HealthChanged;
        public event Action GuardConsumed;
        internal event Action PerfectDodged;
        public event Action Damaged;
        public event Action<int> DamageTaken;
        public event Action<int> Healed;
        public event Action Died;

        private void Awake()
        {
            CurrentHealth = MaximumHealth;
        }

        // Runtime-built actors call this while inactive, before Awake fills their health.
        internal void ConfigureBaseHealth(int amount) => maximumHealth = Mathf.Max(1, amount);

        internal void ApplyStartingHealthBonus(int bonus)
        {
            expeditionBonus = Mathf.Max(0, bonus);
            CurrentHealth = MaximumHealth;
            HealthChanged?.Invoke(CurrentHealth, MaximumHealth);
        }

        public void TakeDamage(int damage) => ApplyDamage(damage, false);

        internal void TakeCombatHit(int damage) => ApplyDamage(damage, true);

        private void ApplyDamage(int damage, bool canPerfectDodge)
        {
            if (damage <= 0 || IsDead)
            {
                return;
            }

            if (IsInvulnerable)
            {
                if (canPerfectDodge && Time.time < perfectDodgeUntil)
                {
                    perfectDodgeUntil = float.NegativeInfinity;
                    PerfectDodged?.Invoke();
                }
                return;
            }

            if (HasGuard)
            {
                ClearGuard();
                GuardConsumed?.Invoke();
                return;
            }

            int previousHealth = CurrentHealth;
            CurrentHealth = Mathf.Max(0, CurrentHealth - damage); //保证血条的下限是0
            int appliedDamage = previousHealth - CurrentHealth;
            HealthChanged?.Invoke(CurrentHealth, MaximumHealth);
            Damaged?.Invoke();
            DamageTaken?.Invoke(appliedDamage);

            Debug.Log($"{name} 受到 {damage} 点伤害，剩余生命：{CurrentHealth}", this);

            if (IsDead)
            {
                Die();
            }
        }

        public void SetInvulnerable(bool isInvulnerable)
        {
            IsInvulnerable = isInvulnerable;
            perfectDodgeUntil = float.NegativeInfinity;
        }

        internal void BeginDodge(float perfectWindow)
        {
            IsInvulnerable = true;
            perfectDodgeUntil = Time.time + perfectWindow;
        }

        public void GuardNextHit(float duration) => guardUntil = Time.time + duration;
        public void ClearGuard() => guardUntil = float.NegativeInfinity;

        public bool Heal(int amount)
        {
            if (amount <= 0 || IsDead || CurrentHealth >= MaximumHealth)
            {
                return false;
            }

            int previousHealth = CurrentHealth;
            CurrentHealth = Mathf.Min(MaximumHealth, CurrentHealth + amount);
            int restoredHealth = CurrentHealth - previousHealth;

            HealthChanged?.Invoke(CurrentHealth, MaximumHealth);
            Healed?.Invoke(restoredHealth);
            Debug.Log(
                $"{name} 恢复 {restoredHealth} 点生命，当前生命：{CurrentHealth}",
                this);

            return restoredHealth > 0;
        }

        public void RestoreFullHealth()
        {
            ClearGuard();
            SetInvulnerable(false);
            CurrentHealth = MaximumHealth;
            HealthChanged?.Invoke(CurrentHealth, MaximumHealth);
        }

        public void RestoreHealth(int health)
        {
            ClearGuard();
            SetInvulnerable(false);
            CurrentHealth = Mathf.Clamp(health, 1, MaximumHealth);
            HealthChanged?.Invoke(CurrentHealth, MaximumHealth);
        }

        public void SetDestroyOnDeath(bool shouldDestroy)
        {
            destroyOnDeath = shouldDestroy;
        }

        private void Die()
        {
            Died?.Invoke();
            Debug.Log($"{name} 已死亡", this);

            if (destroyOnDeath)
            {
                Destroy(gameObject, destroyDelay);
            }
        }
    }
}
