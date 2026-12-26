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

        public float CurrentHealth => currentHealth;
        public float MaxHealth => maxHealth;
        public float HealthFraction => maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
        public bool IsAlive => currentHealth > 0f;

        private void Awake()
        {
            SanitizeConfiguration();
            currentHealth = Mathf.Clamp(startingHealth, 0f, maxHealth);
            depletedEventRaised = currentHealth <= 0f;
            onHealthChanged?.Invoke(currentHealth, maxHealth);
            if (depletedEventRaised) onDepleted?.Invoke();
        }

        /// <summary>Applies a finite positive gameplay amount and returns the actual health lost.</summary>
        public float ApplyDamage(float amount)
        {
            if (!IsAlive || !NexusMath.IsFinite(amount) || amount <= 0f)
                return 0f;

            float previous = currentHealth;
            currentHealth = Mathf.Max(0f, currentHealth - amount);
            float applied = previous - currentHealth;
            if (applied <= 0f)
                return 0f;

            onHealthChanged?.Invoke(currentHealth, maxHealth);
            if (currentHealth <= 0f && !depletedEventRaised)
            {
                depletedEventRaised = true;
                onDepleted?.Invoke();
            }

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
                onHealthChanged?.Invoke(currentHealth, maxHealth);
            return restored;
        }

        /// <summary>Restores configured starting health; only raises depletion when crossing into zero.</summary>
        public void ResetHealth()
        {
            bool wasAlive = IsAlive;
            currentHealth = Mathf.Clamp(startingHealth, 0f, maxHealth);
            bool isNowDepleted = currentHealth <= 0f;
            depletedEventRaised = isNowDepleted;
            onHealthChanged?.Invoke(currentHealth, maxHealth);
            if (wasAlive && isNowDepleted)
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
