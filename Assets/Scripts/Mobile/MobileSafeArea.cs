using UnityEngine;

namespace RealDrive
{
    /// <summary>Keeps touch controls clear of Android camera cutouts and rounded screen corners.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class MobileSafeArea : MonoBehaviour
    {
        Rect lastSafeArea;
        Vector2Int lastResolution;

        void Start() { Apply(); }
        void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastResolution.x != Screen.width || lastResolution.y != Screen.height) Apply();
        }

        void Apply()
        {
            Rect safe = Screen.safeArea;
            RectTransform rect = GetComponent<RectTransform>();
            Vector2 min = safe.position;
            Vector2 max = safe.position + safe.size;
            min.x /= Mathf.Max(1, Screen.width); min.y /= Mathf.Max(1, Screen.height);
            max.x /= Mathf.Max(1, Screen.width); max.y /= Mathf.Max(1, Screen.height);
            rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            lastSafeArea = safe;
            lastResolution = new Vector2Int(Screen.width, Screen.height);
        }
    }
}
