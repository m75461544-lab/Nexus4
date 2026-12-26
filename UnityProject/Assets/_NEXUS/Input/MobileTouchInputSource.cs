using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NEXUS.Core;
using NEXUS.Core.Contracts;

namespace NEXUS.Input
{
    /// <summary>
    /// Legacy Input touch adapter. Movement uses the left half of the safe area;
    /// look uses the right half. LookDelta is DPI-normalized per-frame pixel delta;
    /// camera owns sensitivity.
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

        private EventSystem pointerEventSystem;
        private PointerEventData pointerEventData;
        private readonly List<RaycastResult> uiRaycastResults = new List<RaycastResult>(8);

        private void Update()
        {
            // Gameplay input must not be accumulated while a pause menu is active.
            // A held touch during pause must begin again after resume.
            if (Time.timeScale <= 0f || !Application.isFocused)
            {
                ClearAllInputState();
                return;
            }

            Rect safeArea = Screen.safeArea;
            float safeMidpointX = safeArea.xMin + safeArea.width * 0.5f;
            float dpiScale = GetDpiScale();
            float requestedRadiusPixels = movementRadiusDp * dpiScale;
            // Keep the full joystick travel reachable throughout the left safe-area half.
            float movementRadiusPixels = Mathf.Max(
                40f,
                Mathf.Min(requestedRadiusPixels, safeArea.width * 0.2f));

            bool moveFingerSeen = false;
            bool lookFingerSeen = false;

            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
            {
                Touch touch = UnityEngine.Input.GetTouch(i);

                if (touch.phase == TouchPhase.Began && safeArea.Contains(touch.position) &&
                    !IsPointerOverUi(touch.position, touch.fingerId))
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
                        Vector2 dpiNormalizedDelta = new Vector2(
                            touch.deltaPosition.x / dpiScale,
                            y / dpiScale);
                        lookDelta += NexusMath.Sanitize(dpiNormalizedDelta);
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

        private static float GetDpiScale()
        {
            return Screen.dpi > 0f ? Mathf.Clamp(Screen.dpi / 160f, 0.75f, 3f) : 1f;
        }

        /// <summary>
        /// Raycast the current touch position directly. Unlike the cached pointer-over
        /// query, this does not depend on EventSystem update order in the same frame.
        /// </summary>
        private bool IsPointerOverUi(Vector2 position, int fingerId)
        {
            EventSystem current = EventSystem.current;
            if (current == null)
                return false;

            if (pointerEventSystem != current || pointerEventData == null)
            {
                pointerEventSystem = current;
                pointerEventData = new PointerEventData(current);
            }

            pointerEventData.Reset();
            pointerEventData.pointerId = fingerId;
            pointerEventData.position = position;
            uiRaycastResults.Clear();
            current.RaycastAll(pointerEventData, uiRaycastResults);

            for (int i = 0; i < uiRaycastResults.Count; i++)
            {
                if (uiRaycastResults[i].module is GraphicRaycaster)
                {
                    uiRaycastResults.Clear();
                    return true;
                }
            }

            uiRaycastResults.Clear();
            return false;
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

        /// <summary>LookDelta is DPI-normalized pixel delta per frame, not angular velocity.</summary>
        public Vector2 ReadLookRate() => Vector2.zero;

        /// <summary>Connect to a UI Button Pointer Down event.</summary>
        public void PressJump()
        {
            if (!CanAcceptGameplayInput())
                return;

            jumpHeld = true;
            jumpPressed = true;
        }

        /// <summary>Connect to a UI Button Pointer Up event.</summary>
        public void ReleaseJump() => jumpHeld = false;

        /// <summary>Connect to a UI Button OnClick event.</summary>
        public void PressCameraToggle()
        {
            if (CanAcceptGameplayInput())
                cameraTogglePressed = true;
        }

        private bool CanAcceptGameplayInput()
        {
            return isActiveAndEnabled && Application.isFocused && Time.timeScale > 0f;
        }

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
            moveOrigin = Vector2.zero;
            moveValue = Vector2.zero;
            lookDelta = Vector2.zero;
            jumpPressed = false;
            jumpHeld = false;
            cameraTogglePressed = false;
            uiRaycastResults.Clear();
        }
    }
}