using UnityEngine;

namespace Game.UI
{
    /// <summary>
    /// Keeps a RectTransform inside the device safe area so HUD elements never sit under a
    /// notch, Dynamic Island or home indicator. Meant for a full-screen container.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        RectTransform rectTransform;
        Rect appliedSafeArea;
        Vector2Int appliedScreenSize;

        void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            Apply();
        }

        void Update()
        {
            if (Screen.safeArea != appliedSafeArea ||
                Screen.width != appliedScreenSize.x ||
                Screen.height != appliedScreenSize.y)
            {
                Apply();
            }
        }

        void Apply()
        {
            if (Screen.width <= 0 || Screen.height <= 0) return;

            var safeArea = Screen.safeArea;
            appliedSafeArea = safeArea;
            appliedScreenSize = new Vector2Int(Screen.width, Screen.height);

            var anchorMin = safeArea.position;
            var anchorMax = safeArea.position + safeArea.size;

            anchorMin.x /= Screen.width;
            anchorMin.y /= Screen.height;
            anchorMax.x /= Screen.width;
            anchorMax.y /= Screen.height;

            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }
    }
}
