using NEXUS.Core;
using NEXUS.Core.Contracts;
using NEXUS.Core.Enums;
using UnityEngine;

namespace NEXUS.Camera
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UnityEngine.Camera))]
    public sealed class NexusCameraController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private MonoBehaviour cameraContextComponent;
        [SerializeField] private MonoBehaviour inputSourceComponent;
        [SerializeField] private MonoBehaviour healthReadableComponent;
        [Header("Third Person")]
        [SerializeField, Min(0.5f)] private float thirdPersonDistance = 4.5f;
        [SerializeField, Min(0f)] private float targetHeight = 1.55f;
        [SerializeField, Min(0.01f)] private float followSharpness = 16f;
        [Header("Look")]
        [SerializeField] private float lookSensitivity = 0.12f;
        [SerializeField] private float minimumPitch = -35f;
        [SerializeField] private float maximumPitch = 70f;
        [Header("Collision")]
        [SerializeField] private LayerMask collisionMask = ~0;
        [SerializeField, Min(0.01f)] private float collisionRadius = 0.18f;
        [SerializeField, Min(0f)] private float collisionPadding = 0.08f;

        private ICameraContext cameraContext;
        private IPlayerInputSource inputSource;
        private IHealthReadable healthReadable;
        private float yaw;
        private float pitch = 12f;

        private void Awake()
        {
            cameraContext = cameraContextComponent as ICameraContext;
            inputSource = inputSourceComponent as IPlayerInputSource;

            if (healthReadableComponent != null)
                healthReadable = healthReadableComponent as IHealthReadable;
            else if (cameraContextComponent != null)
            {
                MonoBehaviour[] components = cameraContextComponent.GetComponentsInChildren<MonoBehaviour>(true);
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
                    Debug.LogError("NEXUS Camera: Multiple IHealthReadable components found. Assign player health explicitly.", this);
                }
            }

            if (cameraContext == null)
                Debug.LogError("NEXUS Camera: Assign PlayerLocomotionController as Camera Context.", this);
            if (inputSource == null)
                Debug.LogError("NEXUS Camera: Assign MobileTouchInputSource as Input Source.", this);
            if (healthReadableComponent != null && healthReadable == null)
                Debug.LogError("NEXUS Camera: The assigned health component must implement IHealthReadable.", this);

            yaw = transform.eulerAngles.y;
        }

        private void LateUpdate()
        {
            if (cameraContext == null || cameraContext.CameraTarget == null)
                return;

            Vector2 look = inputSource != null
                ? NexusMath.Sanitize(inputSource.ConsumeLookDelta()) : Vector2.zero;

            float rawDeltaTime = Time.deltaTime;
            if (rawDeltaTime <= 0f)
                return;
            float dt = NexusMath.SafeDeltaTime(rawDeltaTime);

            bool alive = healthReadable == null || healthReadable.IsAlive;
            if (alive)
            {
                yaw += look.x * lookSensitivity;
                pitch += look.y * lookSensitivity;
            }

            pitch = Mathf.Clamp(pitch, minimumPitch, maximumPitch);
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = cameraContext.CameraTarget.position + Vector3.up * targetHeight;
            bool firstPerson = cameraContext.CurrentCameraMode == CameraMode.FirstPerson;
            float distance = firstPerson ? 0.08f : thirdPersonDistance;
            Vector3 desired = pivot - rotation * Vector3.forward * distance;

            if (!firstPerson)
            {
                Vector3 ray = desired - pivot;
                float length = ray.magnitude;
                if (length > 0.001f && Physics.SphereCast(pivot, collisionRadius, ray / length,
                    out RaycastHit hit, length, collisionMask, QueryTriggerInteraction.Ignore))
                    desired = pivot + ray / length * Mathf.Max(0.12f, hit.distance - collisionPadding);
            }

            float blend = firstPerson ? 1f : NexusMath.ExpDampFactor(followSharpness, dt);
            transform.position = Vector3.Lerp(transform.position, desired, blend);
            transform.rotation = rotation;
        }

        private void OnValidate()
        {
            minimumPitch = Mathf.Clamp(minimumPitch, -89f, 0f);
            maximumPitch = Mathf.Clamp(maximumPitch, 0f, 89f);
            if (maximumPitch < minimumPitch)
                maximumPitch = minimumPitch;
            lookSensitivity = Mathf.Max(0f, lookSensitivity);
        }
    }
}
