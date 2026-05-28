using UnityEngine;

namespace Match3.UI
{
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rectTransform;
        private Rect          _lastSafeArea;
        private int           _lastScreenWidth;
        private int           _lastScreenHeight;

        public static RectTransform CreateRoot(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = parent.gameObject.layer;

            var rect = go.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            go.AddComponent<SafeAreaFitter>();
            return rect;
        }

        private void Awake()
        {
            if (!TryGetComponent(out _rectTransform))
            {
                enabled = false;
                return;
            }

            ApplyIfNeeded(true);
        }

        private void OnEnable() => ApplyIfNeeded(true);

        private void Update() => ApplyIfNeeded(false);

        private void ApplyIfNeeded(bool force)
        {
            int width = Screen.width;
            int height = Screen.height;
            if (width <= 0 || height <= 0 || _rectTransform == null) return;

            var safeArea = Screen.safeArea;
            if (!force &&
                _lastScreenWidth == width &&
                _lastScreenHeight == height &&
                _lastSafeArea == safeArea)
            {
                return;
            }

            _lastScreenWidth = width;
            _lastScreenHeight = height;
            _lastSafeArea = safeArea;

            var anchorMin = safeArea.position;
            var anchorMax = safeArea.position + safeArea.size;
            anchorMin.x = Mathf.Clamp01(anchorMin.x / width);
            anchorMin.y = Mathf.Clamp01(anchorMin.y / height);
            anchorMax.x = Mathf.Clamp01(anchorMax.x / width);
            anchorMax.y = Mathf.Clamp01(anchorMax.y / height);

            _rectTransform.anchorMin = anchorMin;
            _rectTransform.anchorMax = anchorMax;
            _rectTransform.offsetMin = Vector2.zero;
            _rectTransform.offsetMax = Vector2.zero;
        }
    }
}
