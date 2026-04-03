using Match3.Data;
using UnityEngine;

namespace Match3.Board
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
    public class Gem : MonoBehaviour, IPoolable
    {
        public GemColor Color { get; private set; }
        public GemColorData Data { get; private set; }

        private SpriteRenderer _spriteRenderer;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void Initialize(GemColorData data)
        {
            Data = data;
            Color = data.Color;

            if (data.Icon != null)
            {
                _spriteRenderer.sprite = data.Icon;
                _spriteRenderer.color = UnityEngine.Color.white;
            }
            else
            {
                _spriteRenderer.sprite = FallbackSprite;
                _spriteRenderer.color = GetDebugColor(data.Color);
            }
        }

        // ── 테스트용 폴백 ────────────────────────────────────────

        private static Sprite _fallbackSprite;

        private static Sprite FallbackSprite
        {
            get
            {
                if (_fallbackSprite != null) return _fallbackSprite;
                var tex = new Texture2D(32, 32) { filterMode = FilterMode.Point };
                var pixels = new UnityEngine.Color[32 * 32];
                System.Array.Fill(pixels, UnityEngine.Color.white);
                tex.SetPixels(pixels);
                tex.Apply();
                _fallbackSprite = Sprite.Create(
                    tex, new Rect(0, 0, 32, 32), Vector2.one * 0.5f, 32f);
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
            Data = null;
        }
    }
}
