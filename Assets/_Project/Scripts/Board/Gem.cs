using System.Collections;
using Match3.Data;
using UnityEngine;

namespace Match3.Board
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
    public class Gem : MonoBehaviour, IPoolable
    {
        public GemColor Color   { get; private set; }
        public GemType  GemType { get; private set; }
        public GemColorData Data { get; private set; }

        private SpriteRenderer _spriteRenderer;
        private SpriteRenderer _highlightRenderer;
        private Vector3        _originalScale;
        private Sprite         _overrideIcon;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _originalScale  = transform.localScale;
            CreateHighlight();
        }

        private void CreateHighlight()
        {
            var go = new GameObject("Highlight");
            go.transform.SetParent(transform, false);
            go.transform.localScale    = Vector3.one * 1.2f;
            go.transform.localPosition = Vector3.zero;

            _highlightRenderer              = go.AddComponent<SpriteRenderer>();
            _highlightRenderer.sprite       = FallbackSprite;
            _highlightRenderer.color        = new UnityEngine.Color(1f, 0.9f, 0f, 0.7f);
            _highlightRenderer.sortingOrder = _spriteRenderer.sortingOrder - 1;
            go.SetActive(false);
        }

        // ── Initialize / Special ─────────────────────────────────────────

        public void Initialize(GemColorData data)
        {
            Data    = data;
            Color   = data.Color;
            GemType = GemType.Normal;
            RefreshVisual();
        }

        public void SetSpecialType(GemType type, Sprite icon = null)
        {
            GemType = type;
            if (icon != null) _overrideIcon = icon;
            RefreshVisual();
        }

        // ── Highlight ────────────────────────────────────────────────────

        public void SetHighlight(bool active)
        {
            if (_highlightRenderer != null)
                _highlightRenderer.gameObject.SetActive(active);
        }

        // ── Destroy animation ────────────────────────────────────────────

        public void PlayDestroyAnimation(System.Action onComplete)
        {
            StartCoroutine(DestroyRoutine(onComplete));
        }

        private IEnumerator DestroyRoutine(System.Action onComplete)
        {
            const float DURATION = 0.12f;
            float elapsed = 0f;
            var start = transform.localScale;

            while (elapsed < DURATION)
            {
                elapsed += Time.deltaTime;
                transform.localScale = Vector3.Lerp(start, Vector3.zero, elapsed / DURATION);
                yield return null;
            }
            onComplete?.Invoke();
        }

        // ── Pool ─────────────────────────────────────────────────────────

        public void OnSpawn()
        {
            transform.localScale = _originalScale;
        }

        public void OnDespawn()
        {
            Data          = null;
            GemType       = GemType.Normal;
            _overrideIcon = null;
            SetHighlight(false);
            transform.localScale = _originalScale;
        }

        // ── Visual ───────────────────────────────────────────────────────

        private void RefreshVisual()
        {
            if (Data == null) return;

            var icon = _overrideIcon ?? Data.Icon;
            if (icon != null)
            {
                _spriteRenderer.sprite = icon;
                _spriteRenderer.color  = SpecialTint(GemType, UnityEngine.Color.white);
            }
            else
            {
                _spriteRenderer.sprite = FallbackSprite;
                _spriteRenderer.color  = SpecialTint(GemType, GetDebugColor(Color));
            }
        }

        private static UnityEngine.Color SpecialTint(GemType type, UnityEngine.Color base_) =>
            type switch
            {
                GemType.CrossH  => UnityEngine.Color.Lerp(base_, UnityEngine.Color.white, 0.45f),
                GemType.CrossV  => UnityEngine.Color.Lerp(base_, UnityEngine.Color.white, 0.45f),
                GemType.Rainbow => new UnityEngine.Color(0.95f, 0.95f, 1f),
                _               => base_,
            };

        // ── Fallback sprite ───────────────────────────────────────────────

        private static Sprite _fallbackSprite;

        private static Sprite FallbackSprite
        {
            get
            {
                if (_fallbackSprite != null) return _fallbackSprite;
                var tex    = new Texture2D(32, 32) { filterMode = FilterMode.Point };
                var pixels = new UnityEngine.Color[32 * 32];
                System.Array.Fill(pixels, UnityEngine.Color.white);
                tex.SetPixels(pixels);
                tex.Apply();
                _fallbackSprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), Vector2.one * 0.5f, 32f);
                return _fallbackSprite;
            }
        }

        private static UnityEngine.Color GetDebugColor(GemColor color) => color switch
        {
            GemColor.Red    => new UnityEngine.Color(0.9f, 0.2f, 0.2f),
            GemColor.Blue   => new UnityEngine.Color(0.2f, 0.4f, 0.9f),
            GemColor.Green  => new UnityEngine.Color(0.2f, 0.8f, 0.3f),
            GemColor.Yellow => new UnityEngine.Color(0.95f, 0.85f, 0.1f),
            GemColor.Purple => new UnityEngine.Color(0.65f, 0.2f, 0.9f),
            GemColor.White  => new UnityEngine.Color(0.85f, 0.85f, 0.85f),
            _               => UnityEngine.Color.white,
        };
    }
}
