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
        private static readonly string[] StateNames = { "Idle", "Chase", "Attack", "Dead" };
        private const float HomeArrivalRadiusSqr = 0.25f;
        private const float DefaultReturnHomeTimeout = 8f;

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
        [SerializeField, Min(1f)] private float returnHomeTimeout = DefaultReturnHomeTimeout;
        [SerializeField] private float gravity = -20f;

        private CharacterController characterController;
        private IHealthReadable targetHealth;
        private IHealthReadable ownerHealth;
        private BrainState state;
        private Vector3 spawnPosition;
        private float verticalVelocity;
        private bool returningHome;
        private float returnHomeElapsed;

        // Returns cached string references, avoiding state.ToString() allocations.
        public string CurrentState => StateNames[(int)state];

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

            if (target == null)
                Debug.LogError("NEXUS Enemy: Assign a target Transform.", this);
            if (targetHealthComponent != null && targetHealth == null)
                Debug.LogError("NEXUS Enemy: Target health must implement IHealthReadable.", this);
            if (target != null && targetHealth == null)
                Debug.LogError("NEXUS Enemy: Target Health is required; assign its IHealthReadable component.", this);
            if (ownerHealthComponent != null && ownerHealth == null)
                Debug.LogError("NEXUS Enemy: Owner health component must implement IHealthReadable.", this);
            if (meleeAttack == null)
                Debug.LogError("NEXUS Enemy: Add a MeleeAttackController.", this);
            if (ownerHealth == null)
                Debug.LogWarning("NEXUS Enemy: Owner health is not assigned; Dead state cannot be detected.", this);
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

            // HealthComponent.ResetHealth can revive a pooled enemy. Treat its
            // current transform as the new spawn point and clear stale combat state.
            if (state == BrainState.Dead)
            {
                spawnPosition = transform.position;
                returningHome = false;
                verticalVelocity = 0f;
                state = BrainState.Idle;
                if (characterController != null)
                    characterController.enabled = true;
                if (meleeAttack != null)
                    meleeAttack.ResetAttackState();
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

            // Once returning, remain in that mode until safely inside the home radius.
            if (returningHome)
            {
                if (fromSpawn.sqrMagnitude <= HomeArrivalRadiusSqr)
                {
                    returningHome = false;
                    returnHomeElapsed = 0f;
                }
                else
                {
                    returnHomeElapsed += dt;
                    if (returnHomeElapsed >= returnHomeTimeout)
                    {
                        // A blocked enemy must not remain permanently locked in return mode.
                        // Rebase its home point here, then resume normal target detection next frame.
                        spawnPosition = transform.position;
                        returningHome = false;
                        returnHomeElapsed = 0f;
                        fromSpawn = Vector3.zero;
                    }
                    else
                    {
                        ReturnHome(dt);
                        return;
                    }
                }
            }

            if (distance > leashRange || fromSpawn.magnitude > leashRange ||
                distance > detectionRange)
            {
                returningHome = fromSpawn.sqrMagnitude > HomeArrivalRadiusSqr;
                returnHomeElapsed = 0f;
                if (returningHome)
                    ReturnHome(dt);
                else
                {
                    state = BrainState.Idle;
                    meleeAttack?.CancelAttack();
                    MoveWithGravity(Vector3.zero, dt);
                }
                return;
            }

            // Once a swing has begun, target movement outside attackRange does not
            // interrupt Windup/Active/Recovery. Leash/death checks above still cancel it.
            if (meleeAttack != null && meleeAttack.IsBusy)
            {
                state = BrainState.Attack;
                FaceTarget(flatToTarget, dt);
                MoveWithGravity(Vector3.zero, dt);
                return;
            }

            if (distance > attackRange)
            {
                state = BrainState.Chase;
                FaceTarget(flatToTarget, dt);
                MoveWithGravity(flatToTarget.sqrMagnitude > 0.0001f
                    ? flatToTarget.normalized : Vector3.zero, dt);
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

        /// <summary>Explicit pooling hook. Call after moving/repositioning and restoring health.</summary>
        public void ResetForSpawn(Vector3 newSpawnPosition)
        {
            // CharacterController must be disabled while teleporting/repositioning.
            if (characterController != null)
                characterController.enabled = false;

            spawnPosition = newSpawnPosition;
            transform.position = newSpawnPosition;
            returningHome = false;
            returnHomeElapsed = 0f;
            verticalVelocity = 0f;
            state = ownerHealth == null || ownerHealth.IsAlive ? BrainState.Idle : BrainState.Dead;

            if (characterController != null)
                characterController.enabled = state != BrainState.Dead;
            if (meleeAttack != null)
                meleeAttack.ResetAttackState();
        }

        private void ReturnHome(float dt)
        {
            if (meleeAttack != null)
                meleeAttack.CancelAttack();

            Vector3 homeDirection = Vector3.ProjectOnPlane(spawnPosition - transform.position, Vector3.up);
            FaceTarget(homeDirection, dt);
            state = BrainState.Idle;
            MoveWithGravity(homeDirection.sqrMagnitude > 0.0001f
                ? homeDirection.normalized : Vector3.zero, dt);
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
            returningHome = false;
            returnHomeElapsed = 0f;
            if (meleeAttack != null)
                meleeAttack.ResetAttackState();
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
            returnHomeTimeout = Mathf.Max(1f, returnHomeTimeout);
            if (gravity > -0.01f)
                gravity = -0.01f;
        }
    }
}