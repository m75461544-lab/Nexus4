using UnityEngine;
using UnityEngine.EventSystems;
using NEXUS.Core;
using NEXUS.Core.Contracts;

namespace NEXUS.Input
{
    /// <summary>
    /// Legacy Input touch adapter. Movement uses the left half of the safe area;
    /// look uses the right half. LookDelta is raw per-frame pixel delta; camera owns sensitivity.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MobileTouchInputSource : MonoBehaviour, IPlayerInputSource
    {
        [Header("Movement")]
        [SerializeField, Min(40f)] private float movementRadiusDp = 120f;
        [SerializeField, Range(0f, 0.5f)] private float movementDeadzone = 0.12f;
        [Header("Look")]
        [SerializeField] private bool invertLookY;

        private int moveFingerId = -1;
        private int lookFingerId = -1;
        private Vector2 moveOrigin;
        private Vector2 moveValue;
        private Vector2 lookDelta;
        private bool jumpPressed;
        private bool jumpHeld;
        private bool cameraTogglePressed;

        private void Update()
        {
            Rect safeArea = Screen.safeArea;
            float safeMidpointX = safeArea.xMin + safeArea.width * 0.5f;
            float dpiScale = Screen.dpi > 0f ? Mathf.Clamp(Screen.dpi / 160f, 0.75f, 3f) : 1f;
            float movementRadiusPixels = Mathf.Max(40f, movementRadiusDp * dpiScale);

            bool moveFingerSeen = false;
            bool lookFingerSeen = false;

            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
            {
                Touch touch = UnityEngine.Input.GetTouch(i);

                if (touch.phase == TouchPhase.Began && safeArea.Contains(touch.position) &&
                    !IsPointerOverUi(touch.fingerId))
                {
                    if (touch.position.x < safeMidpointX && moveFingerId == -1)
                    {
                        moveFingerId = touch.fingerId;
                        moveOrigin = touch.position;
                        moveValue = Vector2.zero;
                    }
                    else if (touch.position.x >= safeMidpointX && lookFingerId == -1)
                    {
                        lookFingerId = touch.fingerId;
                    }
                }

                if (touch.fingerId == moveFingerId)
                {
                    moveFingerSeen = true;
                    if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                    {
                        Vector2 rawMove = (touch.position - moveOrigin) / movementRadiusPixels;
                        moveValue = NexusMath.ApplyRadialDeadzone(rawMove, movementDeadzone);
                    }
                    else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        moveFingerId = -1;
                        moveValue = Vector2.zero;
                    }
                }

                if (touch.fingerId == lookFingerId)
                {
                    lookFingerSeen = true;
                    if (touch.phase == TouchPhase.Moved)
                    {
                        float y = invertLookY ? touch.deltaPosition.y : -touch.deltaPosition.y;
                        lookDelta += NexusMath.Sanitize(new Vector2(touch.deltaPosition.x, y));
                    }
                    else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    {
                        lookFingerId = -1;
                    }
                }
            }

            // Recover if Android/system UI drops a touch without a final Ended/Cancelled phase.
            if (moveFingerId != -1 && !moveFingerSeen)
            {
                moveFingerId = -1;
                moveValue = Vector2.zero;
            }
            if (lookFingerId != -1 && !lookFingerSeen)
                lookFingerId = -1;

            lookDelta = NexusMath.Sanitize(lookDelta);
        }

        private static bool IsPointerOverUi(int fingerId)
        {
            return EventSystem.current != null &&
                   EventSystem.current.IsPointerOverGameObject(fingerId);
        }

        public Vector2 ReadMove() => moveValue;

        public bool ReadJumpPressed()
        {
            bool value = jumpPressed;
            jumpPressed = false;
            return value;
        }

        public bool ReadJumpHeld() => jumpHeld;

        public bool ReadCameraTogglePressed()
        {
            bool value = cameraTogglePressed;
            cameraTogglePressed = false;
            return value;
        }

        public Vector2 ConsumeLookDelta()
        {
            Vector2 value = NexusMath.Sanitize(lookDelta);
            lookDelta = Vector2.zero;
            return value;
        }

        /// <summary>LookDelta is pixel delta per frame; this adapter does not provide angular velocity.</summary>
        public Vector2 ReadLookRate() => Vector2.zero;

        /// <summary>Connect to a UI Button Pointer Down event.</summary>
        public void PressJump()
        {
            jumpHeld = true;
            jumpPressed = true;
        }

        /// <summary>Connect to a UI Button Pointer Up event.</summary>
        public void ReleaseJump() => jumpHeld = false;

        /// <summary>Connect to a UI Button OnClick event.</summary>
        public void PressCameraToggle() => cameraTogglePressed = true;

        private void OnDisable()
        {
            ClearAllInputState();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                ClearAllInputState();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus)
                ClearAllInputState();
        }

        private void ClearAllInputState()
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