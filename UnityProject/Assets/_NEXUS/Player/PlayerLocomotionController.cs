using NEXUS.Core;
using NEXUS.Core.Contracts;
using NEXUS.Core.Data;
using NEXUS.Core.Enums;
using UnityEngine;

namespace NEXUS.Player
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerLocomotionController : MonoBehaviour, ILocomotionReadable, ICameraContext
    {
        [Header("Input and Camera")]
        [SerializeField] private MonoBehaviour inputSourceComponent;
        [SerializeField] private MonoBehaviour healthReadableComponent;
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private Transform movementReference;
        [Header("Movement")]
        [SerializeField, Min(0f)] private float moveSpeed = 5.5f;
        [SerializeField, Min(0f)] private float rotationSharpness = 12f;
        [SerializeField, Min(0f)] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -22f;

        private CharacterController characterController;
        private IPlayerInputSource inputSource;
        private IHealthReadable healthReadable;
        private Vector3 worldVelocity;
        private float verticalVelocity;
        private LocomotionSnapshot currentSnapshot;
        private CameraMode currentCameraMode = CameraMode.ThirdPerson;

        public LocomotionSnapshot CurrentSnapshot => currentSnapshot;
        public Transform CameraTarget => cameraTarget != null ? cameraTarget : transform;
        public Vector3 WorldVelocity => worldVelocity;
        public CameraMode CurrentCameraMode => currentCameraMode;
        public bool IsFirstPerson => currentCameraMode == CameraMode.FirstPerson;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();

            if (inputSourceComponent != null)
                inputSource = inputSourceComponent as IPlayerInputSource;
            else
            {
                MonoBehaviour[] components = GetComponents<MonoBehaviour>();
                for (int i = 0; i < components.Length; i++)
                {
                    if (components[i] is IPlayerInputSource source)
                    {
                        inputSourceComponent = components[i];
                        inputSource = source;
                        break;
                    }
                }
            }

            if (healthReadableComponent != null)
                healthReadable = healthReadableComponent as IHealthReadable;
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
                    healthReadableComponent = firstHealthComponent;
                    healthReadable = firstHealthComponent as IHealthReadable;
                }
                else if (healthComponentCount > 1)
                {
                    Debug.LogError("NEXUS: Multiple IHealthReadable components found. Assign the player's health explicitly.", this);
                }
            }

            if (inputSource == null)
                Debug.LogError("NEXUS: Assign a component implementing IPlayerInputSource.", this);
            if (healthReadableComponent != null && healthReadable == null)
                Debug.LogError("NEXUS: Assigned health component must implement IHealthReadable.", this);
            if (healthReadable == null && healthReadableComponent == null)
                Debug.LogWarning("NEXUS: No unambiguous IHealthReadable was found. Player death lockout will be inactive.", this);

            if (movementReference == null && UnityEngine.Camera.main != null)
                movementReference = UnityEngine.Camera.main.transform;

            PublishSnapshot(Vector2.zero);
        }

        private void Update()
        {
            if (inputSource == null || characterController == null)
                return;

            bool cameraTogglePressed = inputSource.ReadCameraTogglePressed();
            bool jumpPressed = inputSource.ReadJumpPressed();

            float rawDeltaTime = Time.deltaTime;
            if (rawDeltaTime <= 0f)
                return;
            float dt = NexusMath.SafeDeltaTime(rawDeltaTime);

            Vector2 moveInput = Vector2.ClampMagnitude(NexusMath.Sanitize(inputSource.ReadMove()), 1f);

            if (healthReadable != null && !healthReadable.IsAlive)
            {
                if (characterController.isGrounded && verticalVelocity < 0f)
                    verticalVelocity = -2f;
                verticalVelocity += gravity * dt;
                characterController.Move(Vector3.up * (verticalVelocity * dt));
                worldVelocity = characterController.velocity;
                PublishSnapshot(Vector2.zero);
                return;
            }

            if (cameraTogglePressed)
                currentCameraMode = currentCameraMode == CameraMode.ThirdPerson
                    ? CameraMode.FirstPerson : CameraMode.ThirdPerson;

            if (movementReference == null && UnityEngine.Camera.main != null)
                movementReference = UnityEngine.Camera.main.transform;

            Vector3 forward = movementReference != null ? movementReference.forward : transform.forward;
            Vector3 right = movementReference != null ? movementReference.right : transform.right;
            forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(right, Vector3.up).normalized;
            Vector3 direction = Vector3.ClampMagnitude(forward * moveInput.y + right * moveInput.x, 1f);

            if (direction.sqrMagnitude > 0.0001f)
            {
                Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target,
                    NexusMath.ExpDampFactor(rotationSharpness, dt));
            }

            if (characterController.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            if (characterController.isGrounded && jumpPressed)
                verticalVelocity = NexusMath.CalculateJumpVelocity(jumpHeight, gravity);

            verticalVelocity += gravity * dt;
            characterController.Move((direction * moveSpeed + Vector3.up * verticalVelocity) * dt);
            worldVelocity = characterController.velocity;
            PublishSnapshot(moveInput);
        }

        public void ResetMotionState()
        {
            verticalVelocity = 0f;
            worldVelocity = Vector3.zero;
            PublishSnapshot(Vector2.zero);
        }

        private void PublishSnapshot(Vector2 moveInput)
        {
            bool grounded = characterController != null && characterController.isGrounded;
            LocomotionState state = grounded ? LocomotionState.Grounded :
                verticalVelocity > 0.05f ? LocomotionState.Rising : LocomotionState.Falling;
            currentSnapshot = new LocomotionSnapshot(transform.position, worldVelocity, worldVelocity.y,
                moveInput, state, grounded);
        }

        private void OnValidate()
        {
            moveSpeed = Mathf.Max(0f, moveSpeed);
            rotationSharpness = Mathf.Max(0f, rotationSharpness);
            jumpHeight = Mathf.Max(0f, jumpHeight);
            if (gravity >= -0.01f)
                gravity = -0.01f;
        }
    }
}
