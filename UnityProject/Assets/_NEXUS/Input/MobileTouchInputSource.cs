using NEXUS.Core.Contracts;
using UnityEngine;

namespace NEXUS.Input
{
    /// <summary>Left screen half moves; right screen half rotates the camera. UI buttons call the public action methods.</summary>
    [DisallowMultipleComponent]
    public sealed class MobileTouchInputSource : MonoBehaviour, IPlayerInputSource
    {
        [SerializeField, Min(40f)] private float movementRadiusPixels = 120f;
        [SerializeField, Min(0.01f)] private float lookSensitivity = 1f;
        [SerializeField] private bool invertLookY;
        private int moveFingerId = -1, lookFingerId = -1;
        private Vector2 moveOrigin, moveValue, lookDelta;
        private bool jumpPressed, jumpHeld, cameraTogglePressed;

        private void Update()
        {
            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
            {
                Touch touch = UnityEngine.Input.GetTouch(i);
                if (touch.phase == TouchPhase.Began)
                {
                    if (touch.position.x < Screen.width * 0.5f && moveFingerId == -1)
                    { moveFingerId = touch.fingerId; moveOrigin = touch.position; moveValue = Vector2.zero; }
                    // Reserve the bottom-right quarter for on-screen UI buttons.
                    else if (touch.position.x >= Screen.width * 0.5f &&
                        touch.position.y >= Screen.height * 0.25f && lookFingerId == -1)
                        lookFingerId = touch.fingerId;
                }
                if (touch.fingerId == moveFingerId)
                {
                    if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                        moveValue = Vector2.ClampMagnitude((touch.position - moveOrigin) / movementRadiusPixels, 1f);
                    else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    { moveFingerId = -1; moveValue = Vector2.zero; }
                }
                if (touch.fingerId == lookFingerId)
                {
                    if (touch.phase == TouchPhase.Moved)
                    {
                        float y = invertLookY ? touch.deltaPosition.y : -touch.deltaPosition.y;
                        lookDelta += new Vector2(touch.deltaPosition.x, y) * lookSensitivity;
                    }
                    else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                        lookFingerId = -1;
                }
            }
        }

        public Vector2 ReadMove() => moveValue;
        public bool ReadJumpPressed() { bool value = jumpPressed; jumpPressed = false; return value; }
        public bool ReadJumpHeld() => jumpHeld;
        public bool ReadCameraTogglePressed() { bool value = cameraTogglePressed; cameraTogglePressed = false; return value; }
        public Vector2 ConsumeLookDelta() { Vector2 value = lookDelta; lookDelta = Vector2.zero; return value; }
        public Vector2 ReadLookRate() => Vector2.zero;

        /// <summary>Connect to a UI Button Pointer Down event.</summary>
        public void PressJump() { jumpHeld = true; jumpPressed = true; }
        /// <summary>Connect to a UI Button Pointer Up event.</summary>
        public void ReleaseJump() => jumpHeld = false;
        /// <summary>Connect to a UI Button OnClick event.</summary>
        public void PressCameraToggle() => cameraTogglePressed = true;

        private void OnDisable()
        {
            moveFingerId = -1;
            lookFingerId = -1;
            moveValue = Vector2.zero;
            lookDelta = Vector2.zero;
            jumpPressed = false;
            jumpHeld = false;
            cameraTogglePressed = false;
        }
    }
}