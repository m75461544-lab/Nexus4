#if UNITY_EDITOR || DEVELOPMENT_BUILD || NEXUS_TEST_HARNESS
using NEXUS.Input;
using UnityEngine;
using UnityEngine.EventSystems;

namespace NEXUS.Testing.Combat
{
    /// <summary>Forwards the attack button's initial pointer press to the mobile input adapter.</summary>
    [DisallowMultipleComponent]
    public sealed class CombatAttackPointerRelay : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private MobileTouchInputSource inputSource;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (inputSource != null)
                inputSource.PressAttack();
        }
    }

    /// <summary>Forwards jump press and release events to the mobile input adapter.</summary>
    [DisallowMultipleComponent]
    public sealed class CombatJumpPointerRelay : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        [SerializeField] private MobileTouchInputSource inputSource;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (inputSource != null)
                inputSource.PressJump();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (inputSource != null)
                inputSource.ReleaseJump();
        }

        private void OnDisable()
        {
            if (inputSource != null)
                inputSource.ReleaseJump();
        }
    }
}

#endif
