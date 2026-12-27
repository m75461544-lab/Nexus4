#if UNITY_EDITOR || DEVELOPMENT_BUILD || NEXUS_TEST_HARNESS
using System;
using System.Text;
using NEXUS.Gameplay.Combat;
using NEXUS.Gameplay.Health;
using NEXUS.Player;
using UnityEngine;
using UnityEngine.UI;

namespace NEXUS.Testing.Combat
{
    /// <summary>
    /// Runtime-only test controls for the NEXUS combat sandbox.
    /// Keep this component in the dedicated NEXUS_Combat_Test scene.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CombatTestHarness : MonoBehaviour
    {
        [Serializable]
        private sealed class EnemyEntry
        {
            public string label = "Enemy";
            public HealthComponent health;
            public EnemyBrain brain;
            public Transform respawnPoint;
            [NonSerialized] public Action<float, float> healthChangedHandler;
            [NonSerialized] public Action depletedHandler;
        }

        [Header("Player")]
        [SerializeField] private HealthComponent playerHealth;
        [SerializeField] private Transform playerRespawnPoint;
        [SerializeField] private PlayerLocomotionController playerLocomotion;
        [SerializeField, Min(0f)] private float testDamageAmount = 25f;

        [Header("Enemies")]
        [SerializeField] private EnemyEntry[] enemies = new EnemyEntry[0];

        [Header("HUD")]
        [SerializeField] private Text statusText;

        private readonly StringBuilder statusBuilder = new StringBuilder(512);
        private bool statusDirty = true;
        private bool wasPausedByHarness;
        private float previousTimeScale = 1f;
        private int selectedEnemyIndex;
        private bool playerWasAlive;
        private bool[] enemyWasAlive;
        private string[] enemyHistory;
        private string[] lastEnemyStates;

        private void Awake()
        {
            EnsureEnemyTrackingArrays();
        }

        private bool hasStarted;
        private bool healthEventsBound;

        private void OnEnable()
        {
            BindHealthEvents();
            statusDirty = true;

            // On the initial enable, HealthComponent.Awake may not have run yet.
            // Start performs the first state snapshot after every active Awake.
            if (hasStarted)
            {
                SynchronizeHealthState();
                RefreshStatus();
            }
        }

        private void Start()
        {
            hasStarted = true;
            SynchronizeHealthState();
            statusDirty = true;
            RefreshStatus();
        }

        private void Update()
        {
            DetectStateChanges();
            if (statusDirty)
                RefreshStatus();
        }

        private void OnDisable()
        {
            UnbindHealthEvents();
            RestoreTimeScale();
        }

        private void OnDestroy()
        {
            RestoreTimeScale();
        }

        /// <summary>Applies the configured test damage to the player.</summary>
        public void DamagePlayer()
        {
            if (playerHealth == null)
            {
                Debug.LogWarning("NEXUS Test Harness: Player Health is not assigned.", this);
                return;
            }

            playerHealth.ApplyDamage(testDamageAmount);
            statusDirty = true;
            RefreshStatus();
        }

        /// <summary>Restores player health and safely teleports the player to the test spawn.</summary>
        public void ResetPlayer()
        {
            if (playerHealth == null || playerRespawnPoint == null)
            {
                Debug.LogWarning("NEXUS Test Harness: Player Health and Player Spawn must be assigned.", this);
                return;
            }

            CharacterController controller = playerLocomotion != null
                ? playerLocomotion.GetComponent<CharacterController>()
                : playerHealth.GetComponent<CharacterController>();
            Transform playerRoot = playerLocomotion != null
                ? playerLocomotion.transform
                : playerHealth.transform.root;
            if (controller != null)
                controller.enabled = false;

            playerHealth.ResetHealth();
            playerRoot.position = playerRespawnPoint.position;
            if (playerLocomotion != null)
                playerLocomotion.ResetMotionState();

            if (controller != null)
                controller.enabled = playerHealth.IsAlive;

            SynchronizeHealthState();
            statusDirty = true;
            RefreshStatus();
        }

        /// <summary>Cycles to the next configured enemy.</summary>
        public void SelectNextEnemy()
        {
            if (enemies == null || enemies.Length == 0)
                return;

            for (int offset = 1; offset <= enemies.Length; offset++)
            {
                int candidate = (selectedEnemyIndex + offset) % enemies.Length;
                if (enemies[candidate] != null &&
                    (enemies[candidate].health != null || enemies[candidate].brain != null))
                {
                    selectedEnemyIndex = candidate;
                    statusDirty = true;
                    RefreshStatus();
                    return;
                }
            }
        }

        /// <summary>
        /// Restores the selected enemy's health, then resets its AI and spawn position.
        /// Health restoration must happen first because ResetForSpawn reads owner health.
        /// </summary>
        public void ResetSelectedEnemy()
        {
            EnemyEntry selected = GetSelectedEnemy();
            if (selected == null)
                return;

            if (selected.health == null || selected.brain == null || selected.respawnPoint == null)
            {
                Debug.LogWarning("NEXUS Test Harness: Selected enemy needs Health, Brain, and Respawn Point.", this);
                return;
            }

            selected.health.ResetHealth();
            selected.brain.ResetForSpawn(selected.respawnPoint.position);
            statusDirty = true;
            RefreshStatus();
        }

        /// <summary>Toggles pause and resume using scaled game time.</summary>
        public void TogglePause()
        {
            if (Time.timeScale > 0f)
            {
                previousTimeScale = Time.timeScale;
                Time.timeScale = 0f;
                wasPausedByHarness = true;
            }
            else
            {
                Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
                wasPausedByHarness = false;
            }

            statusDirty = true;
            RefreshStatus();
        }

        private EnemyEntry GetSelectedEnemy()
        {
            if (enemies == null || enemies.Length == 0)
                return null;

            selectedEnemyIndex = Mathf.Clamp(selectedEnemyIndex, 0, enemies.Length - 1);
            return enemies[selectedEnemyIndex];
        }

        private void EnsureEnemyTrackingArrays()
        {
            int count = enemies != null ? enemies.Length : 0;

            int previousAliveLength = enemyWasAlive != null ? enemyWasAlive.Length : 0;
            if (enemyWasAlive == null)
                enemyWasAlive = new bool[count];
            else if (enemyWasAlive.Length != count)
                Array.Resize(ref enemyWasAlive, count);
            for (int i = previousAliveLength; i < count; i++)
                enemyWasAlive[i] = enemies[i] != null && enemies[i].health != null && enemies[i].health.IsAlive;

            int previousHistoryLength = enemyHistory != null ? enemyHistory.Length : 0;
            if (enemyHistory == null)
                enemyHistory = new string[count];
            else if (enemyHistory.Length != count)
                Array.Resize(ref enemyHistory, count);
            for (int i = previousHistoryLength; i < count; i++)
                enemyHistory[i] = "No transitions";

            int previousStateLength = lastEnemyStates != null ? lastEnemyStates.Length : 0;
            if (lastEnemyStates == null)
                lastEnemyStates = new string[count];
            else if (lastEnemyStates.Length != count)
                Array.Resize(ref lastEnemyStates, count);
            for (int i = previousStateLength; i < count; i++)
                lastEnemyStates[i] = string.Empty;
        }

        private void BindHealthEvents()
        {
            EnsureEnemyTrackingArrays();
            if (healthEventsBound)
                return;

            healthEventsBound = true;
            if (playerHealth != null)
            {
                playerHealth.HealthChanged += OnPlayerHealthChanged;
                playerHealth.Depleted += OnPlayerDepleted;
            }

            if (enemies == null)
                return;

            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyEntry entry = enemies[i];
                if (entry == null || entry.health == null)
                    continue;

                int entryIndex = i;
                entry.healthChangedHandler = (current, maximum) =>
                    OnEnemyHealthChanged(entryIndex, current, maximum);
                entry.depletedHandler = () => OnEnemyDepleted(entryIndex);
                entry.health.HealthChanged += entry.healthChangedHandler;
                entry.health.Depleted += entry.depletedHandler;
            }
        }

        private void SynchronizeHealthState()
        {
            EnsureEnemyTrackingArrays();
            playerWasAlive = playerHealth != null && playerHealth.IsAlive;

            if (enemies == null || enemyWasAlive == null)
                return;

            int count = Mathf.Min(enemies.Length, enemyWasAlive.Length);
            for (int i = 0; i < count; i++)
            {
                EnemyEntry entry = enemies[i];
                enemyWasAlive[i] = entry != null && entry.health != null && entry.health.IsAlive;
            }
        }

        private void UnbindHealthEvents()
        {
            if (!healthEventsBound)
                return;

            healthEventsBound = false;
            if (playerHealth != null)
            {
                playerHealth.HealthChanged -= OnPlayerHealthChanged;
                playerHealth.Depleted -= OnPlayerDepleted;
            }

            if (enemies == null)
                return;

            for (int i = 0; i < enemies.Length; i++)
            {
                EnemyEntry entry = enemies[i];
                if (entry == null || entry.health == null)
                    continue;

                if (entry.healthChangedHandler != null)
                    entry.health.HealthChanged -= entry.healthChangedHandler;
                if (entry.depletedHandler != null)
                    entry.health.Depleted -= entry.depletedHandler;
                entry.healthChangedHandler = null;
                entry.depletedHandler = null;
            }
        }

        private void OnPlayerHealthChanged(float current, float maximum)
        {
            bool isAlive = current > 0f;
            if (playerWasAlive && !isAlive)
                Debug.Log("NEXUS Test Harness: Player Died.", this);
            else if (!playerWasAlive && isAlive)
                Debug.Log("NEXUS Test Harness: Player Revived.", this);

            playerWasAlive = isAlive;
            statusDirty = true;
        }

        private void OnPlayerDepleted()
        {
            statusDirty = true;
        }

        private void OnEnemyHealthChanged(int index, float current, float maximum)
        {
            EnsureEnemyTrackingArrays();
            if (enemies == null || index < 0 || index >= enemies.Length ||
                enemyWasAlive == null || index >= enemyWasAlive.Length)
                return;

            bool isAlive = current > 0f;
            if (enemyHistory == null || index >= enemyHistory.Length)
                return;

            if (enemyWasAlive[index] && !isAlive)
                enemyHistory[index] = AppendHistory(enemyHistory[index], "Died");
            else if (!enemyWasAlive[index] && isAlive)
                enemyHistory[index] = AppendHistory(enemyHistory[index], "Revived");

            enemyWasAlive[index] = isAlive;
            statusDirty = true;
        }

        private void OnEnemyDepleted(int index)
        {
            statusDirty = true;
        }

        private static string AppendHistory(string previous, string transition)
        {
            if (string.IsNullOrEmpty(previous) || previous == "No transitions")
                return transition;

            // Keep only the most recent two transitions so HUD history cannot grow without bound.
            int separator = previous.LastIndexOf(" -> ", StringComparison.Ordinal);
            string mostRecent = separator >= 0
                ? previous.Substring(separator + 4)
                : previous;
            return mostRecent + " -> " + transition;
        }

        private void DetectStateChanges()
        {
            EnsureEnemyTrackingArrays();
            if (enemies == null || lastEnemyStates == null)
                return;

            for (int i = 0; i < enemies.Length; i++)
            {
                if (i >= lastEnemyStates.Length)
                    break;

                EnemyEntry entry = enemies[i];
                string state = entry != null && entry.brain != null
                    ? entry.brain.CurrentState
                    : "Unassigned";

                if (!string.Equals(lastEnemyStates[i], state, StringComparison.Ordinal))
                {
                    lastEnemyStates[i] = state;
                    statusDirty = true;
                }
            }
        }

        private void RefreshStatus()
        {
            if (statusText == null)
            {
                statusDirty = false;
                return;
            }

            statusBuilder.Length = 0;
            statusBuilder.Append("NEXUS COMBAT TEST").AppendLine();
            statusBuilder.Append("Time: ")
                .Append(Time.timeScale <= 0f ? "PAUSED" : "RUNNING").AppendLine();

            if (playerHealth != null)
            {
                statusBuilder.Append("Player ")
                    .Append(playerHealth.CurrentHealth.ToString("F0")).Append("/")
                    .Append(playerHealth.MaxHealth.ToString("F0"))
                    .Append(playerHealth.IsAlive ? " Alive" : " Dead").AppendLine();
            }
            else
            {
                statusBuilder.AppendLine("Player Unassigned");
            }

            if (enemies != null)
            {
                for (int i = 0; i < enemies.Length; i++)
                {
                    EnemyEntry entry = enemies[i];
                    if (entry == null)
                        continue;

                    string label = string.IsNullOrEmpty(entry.label) ? "Enemy " + (i + 1) : entry.label;
                    statusBuilder.Append(i == selectedEnemyIndex ? "> " : "  ")
                        .Append(label).Append(" ");

                    if (entry.health != null)
                    {
                        statusBuilder.Append(entry.health.CurrentHealth.ToString("F0")).Append("/")
                            .Append(entry.health.MaxHealth.ToString("F0"))
                            .Append(entry.health.IsAlive ? " Alive" : " Dead");
                    }
                    else
                    {
                        statusBuilder.Append("Health Unassigned");
                    }

                    statusBuilder.Append(" ")
                        .Append(entry.brain != null ? entry.brain.CurrentState : "Unassigned")
                        .AppendLine();

                    statusBuilder.Append("  History: ")
                        .Append(enemyHistory != null && i < enemyHistory.Length
                            ? enemyHistory[i] : "No transitions")
                        .AppendLine();
                }
            }

            EnemyEntry selected = GetSelectedEnemy();
            statusBuilder.Append("Selected: ")
                .Append(selected != null && !string.IsNullOrEmpty(selected.label)
                    ? selected.label : "None");

            statusText.text = statusBuilder.ToString();
            statusDirty = false;
        }

        private void RestoreTimeScale()
        {
            if (!wasPausedByHarness)
                return;

            Time.timeScale = previousTimeScale > 0f ? previousTimeScale : 1f;
            wasPausedByHarness = false;
        }

        private void OnValidate()
        {
            testDamageAmount = Mathf.Max(0f, testDamageAmount);
        }
    }
}

#endif
