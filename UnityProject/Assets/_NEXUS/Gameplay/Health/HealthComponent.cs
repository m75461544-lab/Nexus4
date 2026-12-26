using System;
using NEXUS.Core;
using NEXUS.Core.Contracts;
using UnityEngine;
using UnityEngine.Events;

namespace NEXUS.Gameplay.Health
{
    /// <summary>Serializable health-change event for Unity Inspector listeners.</summary>
    [Serializable]
    public sealed class HealthChangedUnityEvent : UnityEvent<float, float> { }

    /// <summary>Reusable health state for player, NPC, and gameplay objects.</summary>
    [DisallowMultipleComponent]
    public sealed class HealthComponent : MonoBehaviour, IHealthReadable, IDamageable
    {
        [Header("Health")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField, Min(0f)] private float startingHealth = 100f;

        [Header("Events")]
        [SerializeField] private HealthChangedUnityEvent onHealthChanged = new HealthChangedUnityEvent();
        [SerializeField] private UnityEvent onDepleted = new UnityEvent();

        private float currentHealth;
        private bool depletedEventRaised;

        /// <summary>Raised after health changes. Subscribe/unsubscribe with the listener lifecycle.</summary>
        public event Action<float, float> HealthChanged;

        /// <summary>Raised once when health crosses from positive to zero.</summary>
        public event Action Depleted;

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public float HealthFraction => maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
        public bool IsAlive => currentHealth > 0f;

        private void Awake()
        {
            SanitizeConfiguration();
            currentHealth = Mathf.Clamp(startingHealth, 0f, maxHealth);
            depletedEventRaised = currentHealth <= 0f;
            NotifyHealthChanged(currentHealth, maxHealth);
            if (depletedEventRaised)
                NotifyDepleted();
        }

        /// <summary>Applies a finite positive gameplay amount and returns the actual health lost.</summary>
        public float ApplyDamage(float amount)
        {
            if (!IsAlive || !NexusMath.IsFinite(amount) || amount <= 0f)
                return 0f;

            float previous = currentHealth;
            float nextHealth = Mathf.Max(0f, previous - amount);
            float applied = previous - nextHealth;
            if (applied <= 0f)
                return 0f;

            bool becameDepleted = nextHealth <= 0f && !depletedEventRaised;

            // Commit the complete state before invoking user callbacks. This makes
            // recursive ApplyDamage calls harmless and preserves the death transition.
            currentHealth = nextHealth;
            if (becameDepleted)
                depletedEventRaised = true;

            float healthSnapshot = currentHealth;
            float maxHealthSnapshot = maxHealth;
            NotifyHealthChanged(healthSnapshot, maxHealthSnapshot);

            // This reports the transition that occurred, even if a health-change
            // listener synchronously resets the component during notification.
            if (becameDepleted)
                NotifyDepleted();

            return applied;
        }

        /// <summary>Restores finite positive health while alive; returns the actual amount restored.</summary>
        public float RestoreHealth(float amount)
        {
            if (!IsAlive || !NexusMath.IsFinite(amount) || amount <= 0f)
                return 0f;

            float previous = currentHealth;
            currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
            float restored = currentHealth - previous;
            if (restored > 0f)
                NotifyHealthChanged(currentHealth, maxHealth);
            return restored;
        }

        /// <summary>Restores configured starting health and safely re-synchronizes configuration.</summary>
        public void ResetHealth()
        {
            SanitizeConfiguration();

            bool wasAlive = IsAlive;
            currentHealth = Mathf.Clamp(startingHealth, 0f, maxHealth);
            bool isNowDepleted = currentHealth <= 0f;
            bool becameDepleted = wasAlive && isNowDepleted;
            depletedEventRaised = isNowDepleted;

            float healthSnapshot = currentHealth;
            float maxHealthSnapshot = maxHealth;
            NotifyHealthChanged(healthSnapshot, maxHealthSnapshot);

            if (becameDepleted)
                NotifyDepleted();
        }

        private void NotifyHealthChanged(float health, float maximum)
        {
            HealthChanged?.Invoke(health, maximum);
            onHealthChanged?.Invoke(health, maximum);
        }

        private void NotifyDepleted()
        {
            Depleted?.Invoke();
            onDepleted?.Invoke();
        }

        private void SanitizeConfiguration()
        {
            maxHealth = NexusMath.IsFinite(maxHealth) ? Mathf.Max(1f, maxHealth) : 100f;
            startingHealth = NexusMath.IsFinite(startingHealth)
                ? Mathf.Clamp(startingHealth, 0f, maxHealth)
                : maxHealth;
        }

        private void OnValidate()
        {
            SanitizeConfiguration();
        }
    }
}