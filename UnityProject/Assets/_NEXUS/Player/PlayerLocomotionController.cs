using NEXUS.Core.Contracts;
using NEXUS.Core.Data;
using NEXUS.Core.Enums;
using UnityEngine;

namespace NEXUS.Player
{
    /// <summary>First NEXUS locomotion slice. Requires CharacterController and an IPlayerInputSource.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerLocomotionController : MonoBehaviour, ILocomotionReadable, ICameraContext
    {
        [Header("Input and Camera")]
        [SerializeField] private MonoBehaviour inputSourceComponent;
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private Transform movementReference;
        [Header("Movement")]
        [SerializeField, Min(0f)] private float moveSpeed = 5.5f;
        [SerializeField, Min(0f)] private float rotationSharpness = 12f;
        [SerializeField, Min(0f)] private float jumpHeight = 1.35f;
        [SerializeField] private float gravity = -22f;

        private CharacterController characterController;
        private IPlayerInputSource inputSource;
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
            if (inputSource == null) Debug.LogError("NEXUS: Assign a component implementing IPlayerInputSource.", this);
            if (movementReference == null && UnityEngine.Camera.main != null)
                movementReference = UnityEngine.Camera.main.transform;
            PublishSnapshot(Vector2.zero);
        }

        private void Update()
        {
            if (inputSource == null || characterController == null) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            if (inputSource.ReadCameraTogglePressed())
                currentCameraMode = currentCameraMode == CameraMode.ThirdPerson ? CameraMode.FirstPerson : CameraMode.ThirdPerson;

            Vector2 moveInput = Vector2.ClampMagnitude(inputSource.ReadMove(), 1f);
            Vector3 forward = movementReference != null ? movementReference.forward : transform.forward;
            Vector3 right = movementReference != null ? movementReference.right : transform.right;
            forward = Vector3.ProjectOnPlane(forward, Vector3.up).normalized;
            right = Vector3.ProjectOnPlane(right, Vector3.up).normalized;
            Vector3 direction = Vector3.ClampMagnitude(forward * moveInput.y + right * moveInput.x, 1f);

            if (direction.sqrMagnitude > 0.0001f)
            {
                Quaternion target = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-rotationSharpness * dt));
            }

            if (characterController.isGrounded && verticalVelocity < 0f) verticalVelocity = -2f;
            if (characterController.isGrounded && inputSource.ReadJumpPressed())
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);

            verticalVelocity += gravity * dt;
            characterController.Move((direction * moveSpeed + Vector3.up * verticalVelocity) * dt);
            worldVelocity = characterController.velocity;
            PublishSnapshot(moveInput);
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
            if (gravity >= -0.01f) gravity = -0.01f;
        }
    }
}