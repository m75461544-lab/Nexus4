using System.Collections.Generic;
using NEXUS.Core;
using NEXUS.Core.Contracts;
using UnityEngine;

namespace NEXUS.Gameplay.Combat
{
    /// <summary>Reusable melee state machine and non-allocating overlap hit detection.</summary>
    [DisallowMultipleComponent]
    public sealed class MeleeAttackController : MonoBehaviour
    {
        private enum AttackPhase { Ready, Windup, Active, Recovery }

        [Header("Attack")]
        [SerializeField] private MeleeAttackDefinition attackDefinition;
        [SerializeField] private bool useTargetLayersOverride;
        [SerializeField] private LayerMask targetLayersOverride;
        [SerializeField, Min(1)] private int hitBufferCapacity = 32;
        [Header("Optional Player Input")]
        [SerializeField] private MonoBehaviour combatInputSourceComponent;
        [Header("Owner Health")]
        [SerializeField] private MonoBehaviour ownerHealthComponent;

        private ICombatInputSource combatInput;
        private IHealthReadable ownerHealth;
        private AttackPhase phase;
        private float phaseTimer;
        private float cooldownTimer;
        private Collider[] overlapBuffer;
        // A damageable component is the character identity. transform.root is not:
        // unrelated actors may share a scene/container parent.
        private readonly HashSet<int> hitTargetIds = new HashSet<int>(32);
        private readonly List<MonoBehaviour> componentBuffer = new List<MonoBehaviour>(8);
        private bool warnedFullBuffer;

        public bool IsBusy => phase != AttackPhase.Ready;
        public bool IsReady => phase == AttackPhase.Ready && cooldownTimer <= 0f;

        private void Awake()
        {
            if (combatInputSourceComponent != null)
                combatInput = combatInputSourceComponent as ICombatInputSource;

            if (ownerHealthComponent != null)
                ownerHealth = ownerHealthComponent as IHealthReadable;
            else
            {
                MonoBehaviour[] components = GetComponentsInChildren<MonoBehaviour>(true);
                MonoBehaviour firstHealthComponent = null;
                int healthComponentCount = 0;
                for (int i = 0; i < components.Length; i++)
                {
                    if (!(components[i] is IHealthReadable))
                        continue;
                    healthComponentCount++;
                    if (firstHealthComponent == null)
                        firstHealthComponent = components[i];
                }

                if (healthComponentCount == 1)
                {
                    ownerHealthComponent = firstHealthComponent;
                    ownerHealth = firstHealthComponent as IHealthReadable;
                }
                else if (healthComponentCount > 1)
                {
                    Debug.LogError("NEXUS Combat: Multiple owner health components found. Assign Owner Health explicitly.", this);
                }
            }

            overlapBuffer = new Collider[Mathf.Clamp(hitBufferCapacity, 1, 64)];

            if (attackDefinition == null)
                Debug.LogError("NEXUS Combat: Assign a MeleeAttackDefinition.", this);
            if (combatInputSourceComponent != null && combatInput == null)
                Debug.LogError("NEXUS Combat: Input component must implement ICombatInputSource.", this);
            if (ownerHealthComponent != null && ownerHealth == null)
                Debug.LogError("NEXUS Combat: Owner health component must implement IHealthReadable.", this);
            if (ownerHealth == null)
                Debug.LogWarning("NEXUS Combat: Owner health is not assigned; death will not automatically cancel this attack.", this);
            if (attackDefinition != null && attackDefinition.TargetLayers.value == 0 && !useTargetLayersOverride)
                Debug.LogWarning("NEXUS Combat: Target Layers is Nothing. Configure a dedicated hitbox layer on the attack definition.", this);
        }

        private void Update()
        {
            // Consume edge input even while paused/dead so it cannot fire after resume.
            bool attackPressed = combatInput != null && combatInput.ReadAttackPressed();

            float rawDeltaTime = Time.deltaTime;
            if (rawDeltaTime <= 0f)
                return;

            float dt = NexusMath.SafeDeltaTime(rawDeltaTime);
            if (ownerHealth != null && !ownerHealth.IsAlive)
            {
                CancelAttack();
                cooldownTimer = 0f;
                return;
            }

            cooldownTimer = Mathf.Max(0f, cooldownTimer - dt);

            if (phase == AttackPhase.Ready && attackPressed)
                TryStartAttack();

            switch (phase)
            {
                case AttackPhase.Windup:
                    phaseTimer -= dt;
                    if (phaseTimer <= 0f)
                    {
                        phase = AttackPhase.Active;
                        phaseTimer = attackDefinition.ActiveDuration;
                        hitTargetIds.Clear();
                        warnedFullBuffer = false;
                    }
                    break;

                case AttackPhase.Active:
                    ApplyActiveHit();
                    phaseTimer -= dt;
                    if (phaseTimer <= 0f)
                    {
                        phase = AttackPhase.Recovery;
                        phaseTimer = attackDefinition.Recovery;
                        if (phaseTimer <= 0f)
                            phase = AttackPhase.Ready;
                    }
                    break;

                case AttackPhase.Recovery:
                    phaseTimer -= dt;
                    if (phaseTimer <= 0f)
                        phase = AttackPhase.Ready;
                    break;
            }
        }

        /// <summary>Starts an attack when ready. Used by player input and enemy AI.</summary>
        public bool TryStartAttack()
        {
            if (attackDefinition == null || phase != AttackPhase.Ready || cooldownTimer > 0f)
                return false;
            if (ownerHealth != null && !ownerHealth.IsAlive)
                return false;

            cooldownTimer = attackDefinition.Cooldown;
            hitTargetIds.Clear();
            warnedFullBuffer = false;

            if (attackDefinition.Windup > 0f)
            {
                phase = AttackPhase.Windup;
                phaseTimer = attackDefinition.Windup;
            }
            else
            {
                // Active hit is processed once by Update's Active phase, never here
                // and again in the same frame.
                phase = AttackPhase.Active;
                phaseTimer = attackDefinition.ActiveDuration;
            }
            return true;
        }

        /// <summary>Cancels the current swing but preserves its cooldown.</summary>
        public void CancelAttack()
        {
            phase = AttackPhase.Ready;
            phaseTimer = 0f;
            hitTargetIds.Clear();
        }

        /// <summary>Clears attack and cooldown state for pooling/reuse.</summary>
        public void ResetAttackState()
        {
            CancelAttack();
            cooldownTimer = 0f;
            warnedFullBuffer = false;
        }

        private void ApplyActiveHit()
        {
            if (attackDefinition == null || overlapBuffer == null)
                return;
            if (ownerHealth != null && !ownerHealth.IsAlive)
            {
                CancelAttack();
                return;
            }

            LayerMask mask = useTargetLayersOverride
                ? targetLayersOverride
                : attackDefinition.TargetLayers;
            if (mask.value == 0)
                return;

            Vector3 center = transform.TransformPoint(attackDefinition.LocalCenter);
            int count = Physics.OverlapSphereNonAlloc(center, attackDefinition.Radius,
                overlapBuffer, mask, attackDefinition.TriggerInteraction);

            if (count >= overlapBuffer.Length && !warnedFullBuffer)
            {
                warnedFullBuffer = true;
                Debug.LogWarning("NEXUS Combat: Hit buffer may be saturated. Increase Hit Buffer Capacity or narrow Target Layers.", this);
            }

            for (int i = 0; i < count; i++)
            {
                Collider hitCollider = overlapBuffer[i];
                if (hitCollider == null)
                    continue;

                componentBuffer.Clear();
                hitCollider.GetComponentsInParent<MonoBehaviour>(true, componentBuffer);

                for (int componentIndex = 0; componentIndex < componentBuffer.Count; componentIndex++)
                {
                    MonoBehaviour candidate = componentBuffer[componentIndex];
                    if (candidate == null || !candidate.isActiveAndEnabled ||
                        !(candidate is IDamageable damageable))
                        continue;

                    // Ignore this attacker's own damageable component/hierarchy.
                    if (candidate == ownerHealthComponent ||
                        candidate.gameObject == gameObject ||
                        candidate.transform.IsChildOf(transform) ||
                        transform.IsChildOf(candidate.transform))
                        break;

                    // Deduplicate by the actual damage receiver, not its scene root.
                    int targetId = candidate.GetInstanceID();
                    if (hitTargetIds.Add(targetId))
                        damageable.ApplyDamage(attackDefinition.Damage);
                    break;
                }
            }

            for (int i = 0; i < count; i++)
                overlapBuffer[i] = null;
        }

        private void OnDisable()
        {
            if (combatInput != null)
                combatInput.ReadAttackPressed();
            ResetAttackState();
        }

        private void OnValidate()
        {
            hitBufferCapacity = Mathf.Clamp(hitBufferCapacity, 1, 64);
        }

        private void OnDrawGizmosSelected()
        {
            if (attackDefinition == null)
                return;
            Gizmos.color = new Color(1f, 0.25f, 0.1f, 0.35f);
            Gizmos.DrawWireSphere(transform.TransformPoint(attackDefinition.LocalCenter), attackDefinition.Radius);
        }
    }
}