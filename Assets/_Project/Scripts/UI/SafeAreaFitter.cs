using UnityEngine;
using UnityEngine.UI;
using TMPro;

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

    internal static class CanvasGroupVisibility
    {
        public static void SetVisible(CanvasGroup group, bool visible, bool blockRaycasts)
        {
            if (group == null)
                return;

            group.alpha = visible ? 1f : 0f;
            group.interactable = visible && blockRaycasts;
            group.blocksRaycasts = visible && blockRaycasts;
            SetGraphicsEnabled(group.transform, visible);
        }

        private static void SetGraphicsEnabled(Transform root, bool enabled)
        {
            if (root == null)
                return;

            var graphics = root.GetComponentsInChildren<Graphic>(true);
            for (int i = 0; i < graphics.Length; i++)
                graphics[i].enabled = enabled;
        }
    }

    internal static class TextMeshProStyleUtility
    {
        private static TMP_FontAsset _regularFontAsset;
        private static TMP_FontAsset _boldFontAsset;

        public static void ApplyDefaultFont(TMP_Text text, bool bold = false)
        {
            if (text == null) return;

            var fontAsset = BoldFontAsset != null ? BoldFontAsset : RegularFontAsset;
            if (fontAsset != null)
                text.font = fontAsset;

            text.fontStyle |= FontStyles.Bold;
            text.fontWeight = FontWeight.Black;
            ClearOutline(text);
        }

        public static void ApplyDefaultFontToChildren(Transform root)
        {
            if (root == null) return;

            var texts = root.GetComponentsInChildren<TMP_Text>(true);
            for (int i = 0; i < texts.Length; i++)
                ApplyDefaultFont(texts[i], true);
        }

        public static void DisableOutline(TMP_Text text)
        {
            if (text == null) return;

            ApplyDefaultFont(text, true);
        }

        private static void ClearOutline(TMP_Text text)
        {
            if (text.fontMaterial != null)
                text.fontMaterial = new Material(text.fontMaterial);

            text.outlineWidth = 0f;
            text.outlineColor = Color.clear;

            if (text.fontMaterial != null)
                text.fontMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, 0f);
        }

        private static TMP_FontAsset RegularFontAsset
        {
            get
            {
                if (_regularFontAsset != null) return _regularFontAsset;
                _regularFontAsset = CreateFontAsset("Fonts/NotoSansKR-Regular");
                return _regularFontAsset;
            }
        }

        private static TMP_FontAsset BoldFontAsset
        {
            get
            {
                if (_boldFontAsset != null) return _boldFontAsset;
                _boldFontAsset = CreateFontAsset("Fonts/NotoSansKR-Bold");
                return _boldFontAsset != null ? _boldFontAsset : RegularFontAsset;
            }
        }

        private static TMP_FontAsset CreateFontAsset(string resourcePath)
        {
            var font = Resources.Load<Font>(resourcePath);
            if (font == null) return null;

            var asset = TMP_FontAsset.CreateFontAsset(font);
            asset.name = font.name + " TMP Dynamic";
            asset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            return asset;
        }
    }
}
