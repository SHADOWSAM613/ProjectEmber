using System;
using UnityEngine;

namespace Ember
{
    [DisallowMultipleComponent]
    public sealed class Health : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1)] private int maxHp = 100;
        [SerializeField] private PlayerDodge invulnerabilitySource;

        private int current;
        private bool initialized;

        public event Action<DamageInfo, int> Damaged;
        public event Action Died;

        public int Max => maxHp;
        public int Current
        {
            get
            {
                EnsureInitialized();
                return current;
            }
        }

        public bool IsAlive => Current > 0;
        public PlayerDodge InvulnerabilitySource => invulnerabilitySource;

        private void Awake()
        {
            EnsureInitialized();
        }

        private void EnsureInitialized()
        {
            if (initialized)
            {
                return;
            }
            initialized = true;
            current = Mathf.Max(1, maxHp);
        }

        public void Heal(int amount)
        {
            if (amount > 0 && IsAlive) current = Mathf.Min(maxHp, current + amount);
        }

        public void Grow(int amount)
        {
            if (!IsAlive || amount <= 0) return;
            maxHp += amount;
            Heal(amount);
        }

        public void ResetToFull()
        {
            EnsureInitialized();
            current = Mathf.Max(1, maxHp);
        }

        public bool TryApplyDamage(in DamageInfo hit)
        {
            EnsureInitialized();
            if (hit.amount <= 0)
            {
                return false;
            }
            if (current <= 0)
            {
                return false;
            }
            // Player invulnerability is read from the existing PlayerDodge only; no extra timer lives here.
            if (invulnerabilitySource != null && invulnerabilitySource.IsInvulnerable)
            {
                return false;
            }

            int applied = Mathf.Min(hit.amount, current);
            current -= applied;
            Damaged?.Invoke(hit, applied);
            if (current <= 0)
            {
                Died?.Invoke();
            }
            return true;
        }

        /// <summary>Editor setup/test helper: set max and refill.</summary>
        public void ConfigureMaxHp(int max, PlayerDodge source)
        {
            maxHp = Mathf.Max(1, max);
            invulnerabilitySource = source;
            initialized = true;
            current = maxHp;
        }
    }
}
