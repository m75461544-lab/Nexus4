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
        private int eventDispatchDepth;
        private bool resetQueued;
        private bool flushingQueuedReset;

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
            // State is initialized silently. Listeners must pull CurrentHealth/IsAlive
            // when binding; Awake event order is not a reliable subscription contract.
        }

        /// <summary>Applies finite positive damage and returns the actual health lost.</summary>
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

            // Commit the transition before callbacks. ResetHealth requested by a
            // listener is queued until both HealthChanged and Depleted are delivered.
            currentHealth = nextHealth;
            if (becameDepleted)
                depletedEventRaised = true;

            BeginEventDispatch();
            try
            {
                NotifyHealthChangedCore(currentHealth, maxHealth);
                if (becameDepleted)
                    NotifyDepletedCore();
            }
            finally
            {
                EndEventDispatch();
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
            {
                BeginEventDispatch();
                try { NotifyHealthChangedCore(currentHealth, maxHealth); }
                finally { EndEventDispatch(); }
            }
            return restored;
        }

        /// <summary>Restores configured starting health. Calls made during event dispatch are queued.</summary>
        public void ResetHealth()
        {
            if (eventDispatchDepth > 0)
            {
                resetQueued = true;
                return;
            }

            ApplyResetHealth();
        }

        private void ApplyResetHealth()
        {
            SanitizeConfiguration();

            bool wasAlive = IsAlive;
            currentHealth = Mathf.Clamp(startingHealth, 0f, maxHealth);
            bool isNowDepleted = currentHealth <= 0f;
            bool becameDepleted = wasAlive && isNowDepleted;
            depletedEventRaised = isNowDepleted;

            BeginEventDispatch();
            try
            {
                NotifyHealthChangedCore(currentHealth, maxHealth);
                if (becameDepleted)
                    NotifyDepletedCore();
            }
            finally
            {
                EndEventDispatch();
            }
        }

        private void BeginEventDispatch()
        {
            eventDispatchDepth++;
        }

        private void EndEventDispatch()
        {
            eventDispatchDepth = Mathf.Max(0, eventDispatchDepth - 1);
            if (eventDispatchDepth != 0 || !resetQueued || flushingQueuedReset)
                return;

            // Coalesce any number of reset requests made by the same notification.
            // A ResetHealth call made by the reset notification itself is ignored,
            // preventing an event listener from creating an infinite reset loop.
            resetQueued = false;
            flushingQueuedReset = true;
            try { ApplyResetHealth(); }
            finally
            {
                resetQueued = false;
                flushingQueuedReset = false;
            }
        }

        private void NotifyHealthChangedCore(float health, float maximum)
        {
            Action<float, float> handlers = HealthChanged;
            if (handlers != null)
            {
                foreach (Action<float, float> handler in handlers.GetInvocationList())
                {
                    try { handler.Invoke(health, maximum); }
                    catch (Exception exception) { Debug.LogException(exception, this); }
                }
            }

            try { onHealthChanged?.Invoke(health, maximum); }
            catch (Exception exception) { Debug.LogException(exception, this); }
        }

        private void NotifyDepletedCore()
        {
            Action handlers = Depleted;
            if (handlers != null)
            {
                foreach (Action handler in handlers.GetInvocationList())
                {
                    try { handler.Invoke(); }
                    catch (Exception exception) { Debug.LogException(exception, this); }
                }
            }

            try { onDepleted?.Invoke(); }
            catch (Exception exception) { Debug.LogException(exception, this); }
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