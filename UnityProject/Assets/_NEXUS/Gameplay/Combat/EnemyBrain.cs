using NEXUS.Core;
using NEXUS.Core.Contracts;
using UnityEngine;

namespace NEXUS.Gameplay.Combat
{
    /// <summary>Small four-state melee enemy brain. Uses no NavMesh or animation dependency.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class EnemyBrain : MonoBehaviour
    {
        private enum BrainState { Idle, Chase, Attack, Dead }

        [Header("Target")]
        [SerializeField] private Transform target;
        [SerializeField] private MonoBehaviour targetHealthComponent;
        [Header("Owner")]
        [SerializeField] private MonoBehaviour ownerHealthComponent;
        [SerializeField] private MeleeAttackController meleeAttack;
        [Header("Ranges and Movement")]
        [SerializeField, Min(0.1f)] private float detectionRange = 12f;
        [SerializeField, Min(0.1f)] private float attackRange = 1.8f;
        [SerializeField, Min(0.1f)] private float leashRange = 20f;
        [SerializeField, Min(0f)] private float moveSpeed = 2.8f;
        [SerializeField, Min(0f)] private float turnSharpness = 10f;

        private CharacterController characterController;
        private IHealthReadable targetHealth;
        private IHealthReadable ownerHealth;
        private BrainState state;
        private Vector3 spawnPosition;
        private float verticalVelocity;
        [SerializeField] private float gravity = -20f;

        public string CurrentState => state.ToString();

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            spawnPosition = transform.position;

            if (targetHealthComponent != null)
                targetHealth = targetHealthComponent as IHealthReadable;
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
                    Debug.LogError("NEXUS Enemy: Multiple owner health components found. Assign Owner Health explicitly.", this);
                }
            }

            if (meleeAttack == null)
                meleeAttack = GetComponent<MeleeAttackController>();

            if (targetHealthComponent != null && targetHealth == null)
                Debug.LogError("NEXUS Enemy: Target health must implement IHealthReadable.", this);
            if (ownerHealthComponent != null && ownerHealth == null)
                Debug.LogError("NEXUS Enemy: Owner health must implement IHealthReadable.", this);
            if (meleeAttack == null)
                Debug.LogError("NEXUS Enemy: Add a MeleeAttackController.", this);
            if (ownerHealth == null)
                Debug.LogWarning("NEXUS Enemy: Owner health is not assigned; Dead state cannot be detected.", this);
            if (targetHealth == null)
                Debug.LogWarning("NEXUS Enemy: Assign Target Health to prevent chasing a dead target.", this);
        }

        private void Update()
        {
            float rawDeltaTime = Time.deltaTime;
            if (rawDeltaTime <= 0f)
                return;
            float dt = NexusMath.SafeDeltaTime(rawDeltaTime);

            if (ownerHealth != null && !ownerHealth.IsAlive)
            {
                EnterDead();
                return;
            }

            // ResetHealth revives a pooled enemy. Re-enable its movement controller.
            if (state == BrainState.Dead)
            {
                state = BrainState.Idle;
                if (characterController != null)
                    characterController.enabled = true;
                verticalVelocity = 0f;
            }

            if (target == null || targetHealth == null || !targetHealth.IsAlive)
            {
                if (meleeAttack != null)
                    meleeAttack.CancelAttack();
                state = BrainState.Idle;
                MoveWithGravity(Vector3.zero, dt);
                return;
            }

            Vector3 toTarget = target.position - transform.position;
            Vector3 flatToTarget = Vector3.ProjectOnPlane(toTarget, Vector3.up);
            float distance = flatToTarget.magnitude;
            Vector3 fromSpawn = Vector3.ProjectOnPlane(transform.position - spawnPosition, Vector3.up);

            // Leash is measured from the spawn point. If the target is too far away,
            // or this enemy has wandered outside its leash, return to its start area.
            if (distance > leashRange || fromSpawn.magnitude > leashRange)
            {
                if (meleeAttack != null)
                    meleeAttack.CancelAttack();
                state = BrainState.Idle;
                Vector3 homeDirection = Vector3.ProjectOnPlane(spawnPosition - transform.position, Vector3.up);
                MoveWithGravity(homeDirection.sqrMagnitude > 0.01f ? homeDirection.normalized : Vector3.zero, dt);
                return;
            }

            if (distance > detectionRange && state == BrainState.Idle)
            {
                MoveWithGravity(Vector3.zero, dt);
                return;
            }

            if (distance > attackRange)
            {
                state = BrainState.Chase;
                if (meleeAttack != null)
                    meleeAttack.CancelAttack();
                Vector3 direction = flatToTarget.normalized;
                FaceTarget(flatToTarget, dt);
                MoveWithGravity(direction, dt);
                return;
            }

            if (meleeAttack != null && meleeAttack.IsBusy)
            {
                state = BrainState.Attack;
                FaceTarget(flatToTarget, dt);
                MoveWithGravity(Vector3.zero, dt);
                return;
            }

            if (meleeAttack != null && meleeAttack.TryStartAttack())
            {
                state = BrainState.Attack;
                FaceTarget(flatToTarget, dt);
            }
            else
            {
                state = BrainState.Chase;
            }
            MoveWithGravity(Vector3.zero, dt);
        }

        private void FaceTarget(Vector3 flatDirection, float dt)
        {
            if (flatDirection.sqrMagnitude <= 0.0001f)
                return;
            Quaternion desired = Quaternion.LookRotation(flatDirection.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desired,
                NexusMath.ExpDampFactor(turnSharpness, dt));
        }

        private void MoveWithGravity(Vector3 horizontalDirection, float dt)
        {
            if (characterController == null || !characterController.enabled)
                return;
            if (characterController.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            verticalVelocity += gravity * dt;
            Vector3 motion = horizontalDirection * (moveSpeed * dt) + Vector3.up * (verticalVelocity * dt);
            characterController.Move(motion);
        }

        private void EnterDead()
        {
            state = BrainState.Dead;
            if (meleeAttack != null)
                meleeAttack.CancelAttack();
            if (characterController != null)
                characterController.enabled = false;
        }

        private void OnValidate()
        {
            detectionRange = Mathf.Max(0.1f, detectionRange);
            attackRange = Mathf.Max(0.1f, attackRange);
            leashRange = Mathf.Max(attackRange, leashRange);
            moveSpeed = Mathf.Max(0f, moveSpeed);
            turnSharpness = Mathf.Max(0f, turnSharpness);
            if (gravity > -0.01f)
                gravity = -0.01f;
        }
    }
}
