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

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void Initialize(GemColorData data)
        {
            Data    = data;
            Color   = data.Color;
            GemType = GemType.Normal;
            RefreshVisual();
        }

        public void SetSpecialType(GemType type)
        {
            GemType = type;
            RefreshVisual();
        }

        // ── 비주얼 ────────────────────────────────────────────────────────

        private void RefreshVisual()
        {
            if (Data == null) return;

            if (Data.Icon != null)
            {
                _spriteRenderer.sprite = Data.Icon;
                _spriteRenderer.color  = SpecialTint(GemType, UnityEngine.Color.white);
            }
            else
            {
                _spriteRenderer.sprite = FallbackSprite;
                _spriteRenderer.color  = SpecialTint(GemType, GetDebugColor(Color));
            }
        }

        // 특수 젬 시각 구분 (Phase 0 폴백 — 스프라이트 없을 때 색으로만 구분)
        private static UnityEngine.Color SpecialTint(GemType type, UnityEngine.Color baseColor) =>
            type switch
            {
                GemType.CrossH  => UnityEngine.Color.Lerp(baseColor, UnityEngine.Color.white, 0.45f),
                GemType.CrossV  => UnityEngine.Color.Lerp(baseColor, UnityEngine.Color.white, 0.45f),
                GemType.Bomb    => UnityEngine.Color.Lerp(baseColor, new UnityEngine.Color(1f, 0.5f, 0f), 0.5f),
                GemType.Rainbow => new UnityEngine.Color(0.95f, 0.95f, 1f),
                _               => baseColor,
            };

        // ── 폴백 스프라이트 ───────────────────────────────────────────────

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

        public void OnSpawn() { }

        public void OnDespawn()
        {
            Data    = null;
            GemType = GemType.Normal;
        }
    }
}
