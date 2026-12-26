using UnityEngine;

namespace NEXUS.Input
{
    /// <summary>
    /// Fits a UI RectTransform to the device safe area.
    /// Attach to a full-screen child panel under a Screen Space - Overlay Canvas.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Rect lastSafeArea;
        private int lastScreenWidth;
        private int lastScreenHeight;
        private bool hasApplied;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            ApplyIfChanged();
        }

        private void OnEnable()
        {
            if (rectTransform == null)
                rectTransform = GetComponent<RectTransform>();
            ApplyIfChanged();
        }

        private void Update()
        {
            ApplyIfChanged();
        }

        private void ApplyIfChanged()
        {
            int width = Screen.width;
            int height = Screen.height;
            if (width <= 0 || height <= 0)
                return;

            Rect safeArea = Screen.safeArea;
            // Android can briefly report an empty safe area during minimize,
            // split-screen transitions, or display reconfiguration.
            if (safeArea.width <= 0f || safeArea.height <= 0f ||
                safeArea.xMax <= safeArea.xMin || safeArea.yMax <= safeArea.yMin)
                return;

            if (hasApplied && safeArea == lastSafeArea &&
                width == lastScreenWidth && height == lastScreenHeight)
                return;

            rectTransform.anchorMin = new Vector2(
                Mathf.Clamp01(safeArea.xMin / width),
                Mathf.Clamp01(safeArea.yMin / height));
            rectTransform.anchorMax = new Vector2(
                Mathf.Clamp01(safeArea.xMax / width),
                Mathf.Clamp01(safeArea.yMax / height));
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;

            lastSafeArea = safeArea;
            lastScreenWidth = width;
            lastScreenHeight = height;
            hasApplied = true;
        }
    }
}
