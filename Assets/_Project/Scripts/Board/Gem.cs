using System.Collections;
using Match3.Core;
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
        private SpriteRenderer _shineRenderer;
        private SpriteRenderer _tileRenderer;
        private Vector3        _originalScale;
        private Sprite         _overrideIcon;
        private bool           _isDestroying;
        private bool           _highlightActive;
        private float          _shinePhase;
        private float          _highlightPhase;

        private const float HIGHLIGHT_PULSE_SPEED = 5.5f;

        public BoardTileType TileType    { get; private set; }
        public bool          HasTile     { get; private set; }
        public int           TileCounter { get; private set; }

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _originalScale  = transform.localScale;
            CreateHighlight();
            CreateShine();
            CreateTileOverlay();
            _shinePhase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            UpdateShine();
            UpdateHighlight();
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

        private void CreateShine()
        {
            var go = new GameObject("Shine");
            go.transform.SetParent(transform, false);
            go.transform.localPosition    = new Vector3(-0.16f, 0.18f, 0f);
            go.transform.localScale       = new Vector3(0.22f, 0.12f, 1f);

            _shineRenderer              = go.AddComponent<SpriteRenderer>();
            _shineRenderer.sprite       = ShineSprite;
            _shineRenderer.color        = new UnityEngine.Color(1f, 1f, 1f, 0.14f);
            _shineRenderer.sortingOrder = _spriteRenderer.sortingOrder + 2;
            go.SetActive(true);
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

        private void CreateTileOverlay()
        {
            var go = new GameObject("TileOverlay");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.zero;
            _tileRenderer              = go.AddComponent<SpriteRenderer>();
            _tileRenderer.sprite       = FallbackSprite;
            _tileRenderer.sortingOrder = _spriteRenderer.sortingOrder + 1;
            go.SetActive(false);
        }

        public void SetTile(BoardTileType type, int counter = 0)
        {
            HasTile     = true;
            TileType    = type;
            TileCounter = counter;
            if (_tileRenderer != null)
            {
                _tileRenderer.color = TileColor(type);
                _tileRenderer.gameObject.SetActive(true);
            }
        }

        public void ClearTile()
        {
            HasTile = false;
            _tileRenderer?.gameObject.SetActive(false);
        }

        public bool TickDecay()
        {
            if (!HasTile || TileType != BoardTileType.Decay) return false;
            TileCounter--;
            return TileCounter <= 0;
        }

        private static UnityEngine.Color TileColor(BoardTileType type) => type switch
        {
            BoardTileType.Rock   => new UnityEngine.Color(0.45f, 0.45f, 0.45f, 0.65f),
            BoardTileType.Ice    => new UnityEngine.Color(0.55f, 0.88f, 1.00f, 0.55f),
            BoardTileType.Cursed => new UnityEngine.Color(0.75f, 0.10f, 0.85f, 0.60f),
            BoardTileType.Decay  => new UnityEngine.Color(0.90f, 0.55f, 0.10f, 0.60f),
            _                    => UnityEngine.Color.clear,
        };

        // ── Highlight ────────────────────────────────────────────────────

        public void SetHighlight(bool active)
        {
            _highlightActive = active;
            _highlightPhase  = 0f;
            if (_highlightRenderer != null)
                _highlightRenderer.gameObject.SetActive(active);
        }

        // ── Destroy animation ────────────────────────────────────────────

        public void PlayDestroyAnimation(System.Action onComplete, int matchSize = 3, int chainIndex = 0)
        {
            if (_isDestroying)
            {
                onComplete?.Invoke();
                return;
            }
            StartCoroutine(DestroyRoutine(onComplete, matchSize, chainIndex));
        }

        private IEnumerator DestroyRoutine(System.Action onComplete, int matchSize, int chainIndex)
        {
            _isDestroying = true;
            SetShineVisible(false);
            SpawnMatchBurst(matchSize, chainIndex);

            const float DURATION = 0.14f;
            float elapsed = 0f;
            var start = transform.localScale;
            var peak  = start * (GemType == GemType.Normal ? 1.15f : 1.28f);

            while (elapsed < DURATION)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / DURATION);
                transform.localScale = t < 0.35f
                    ? Vector3.Lerp(start, peak, t / 0.35f)
                    : Vector3.Lerp(peak, Vector3.zero, (t - 0.35f) / 0.65f);
                yield return null;
            }
            onComplete?.Invoke();
        }

        // ── Pool ─────────────────────────────────────────────────────────

        public void OnSpawn()
        {
            _isDestroying        = false;
            transform.localScale = _originalScale;
            _shinePhase          = Random.Range(0f, Mathf.PI * 2f);
            SetShineVisible(false);
        }

        public void OnDespawn()
        {
            Data          = null;
            GemType       = GemType.Normal;
            _overrideIcon = null;
            SetHighlight(false);
            SetShineVisible(false);
            ClearTile();
            transform.localScale = _originalScale;
        }

        // ── Visual ───────────────────────────────────────────────────────

        private void UpdateShine()
        {
            if (_shineRenderer == null || _isDestroying || Data == null)
            {
                SetShineVisible(false);
                return;
            }

            if (!_shineRenderer.gameObject.activeSelf)
                _shineRenderer.gameObject.SetActive(true);

            float pulse = (Mathf.Sin(Time.time * 1.6f + _shinePhase) + 1f) * 0.5f;
            float alpha = Mathf.Lerp(0.08f, 0.15f, pulse);
            float scale = Mathf.Lerp(0.96f, 1.04f, pulse);
            _shineRenderer.transform.localScale = new Vector3(0.22f * scale, 0.12f * scale, 1f);
            _shineRenderer.color = new UnityEngine.Color(1f, 1f, 1f, alpha);
        }

        private void UpdateHighlight()
        {
            if (!_highlightActive || _highlightRenderer == null) return;

            _highlightPhase += Time.deltaTime * HIGHLIGHT_PULSE_SPEED;
            float pulse = (Mathf.Sin(_highlightPhase) + 1f) * 0.5f;
            _highlightRenderer.transform.localScale = Vector3.one * Mathf.Lerp(1.15f, 1.34f, pulse);
            _highlightRenderer.color = new UnityEngine.Color(1f, 0.92f, 0.18f, Mathf.Lerp(0.35f, 0.78f, pulse));
        }

        private void SetShineVisible(bool visible)
        {
            if (_shineRenderer != null)
                _shineRenderer.gameObject.SetActive(visible);
        }

        private void SpawnMatchBurst(int matchSize, int chainIndex)
        {
            int extra       = GemType == GemType.Normal ? 0 : 5;
            int count       = Mathf.Clamp(5 + matchSize + chainIndex * 2 + extra, 7, 22);
            float distance  = GemType == GemType.Normal ? 0.34f : 0.48f;
            float duration  = GemType == GemType.Normal ? 0.24f : 0.32f;
            float size      = GemType == GemType.Normal ? 0.08f : 0.11f;
            var burstColor  = _spriteRenderer.color;
            burstColor.a    = 0.92f;

            SpawnFlash(burstColor, duration);

            for (int i = 0; i < count; i++)
            {
                float angle = (Mathf.PI * 2f * i / count) + Random.Range(-0.18f, 0.18f);
                var dir = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                var particle = BurstPool.Get();
                particle.Initialize(
                    transform.position + dir * Random.Range(0.02f, 0.07f),
                    Vector3.one * size * Random.Range(0.75f, 1.25f),
                    _spriteRenderer.sortingOrder + 6,
                    dir * distance * Random.Range(0.7f, 1.25f),
                    duration,
                    burstColor);
            }
        }

        private void SpawnFlash(UnityEngine.Color color, float duration)
        {
            var particle = BurstPool.Get();
            particle.Initialize(
                transform.position,
                Vector3.one * (GemType == GemType.Normal ? 0.55f : 0.78f),
                _spriteRenderer.sortingOrder + 5,
                Vector3.zero,
                duration * 0.65f,
                new UnityEngine.Color(color.r, color.g, color.b, 0.36f),
                expand: 1.8f);
        }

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

            if (!_isDestroying)
                SetShineVisible(true);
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
        private static Sprite _shineSprite;
        private static ObjectPool<GemBurstParticle> _burstPool;
        private static GameObject _burstPoolRoot;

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

        private static Sprite ShineSprite
        {
            get
            {
                if (_shineSprite != null) return _shineSprite;
                var tex = new Texture2D(32, 32) { filterMode = FilterMode.Bilinear };
                var pixels = new Color32[32 * 32];
                for (int y = 0; y < 32; y++)
                {
                    for (int x = 0; x < 32; x++)
                    {
                        float nx = (x - 15.5f) / 15.5f;
                        float ny = (y - 15.5f) / 15.5f;
                        float d = Mathf.Sqrt(nx * nx * 0.7f + ny * ny * 2.8f);
                        float a = Mathf.Clamp01(1f - d);
                        byte alpha = (byte)Mathf.RoundToInt(a * a * 255f);
                        pixels[y * 32 + x] = new Color32(255, 255, 255, alpha);
                    }
                }
                tex.SetPixels32(pixels);
                tex.Apply();
                _shineSprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), Vector2.one * 0.5f, 32f);
                return _shineSprite;
            }
        }

        private static ObjectPool<GemBurstParticle> BurstPool
        {
            get
            {
                if (_burstPool != null && _burstPoolRoot != null) return _burstPool;

                _burstPoolRoot = new GameObject("GemBurstParticlePool");
                _burstPool = new ObjectPool<GemBurstParticle>(
                    CreateBurstParticle,
                    onGet: particle => particle.OnSpawn(),
                    onRelease: particle => particle.OnDespawn(_burstPoolRoot != null ? _burstPoolRoot.transform : null),
                    defaultCapacity: 96,
                    maxSize: 240
                );
                return _burstPool;
            }
        }

        private static GemBurstParticle CreateBurstParticle()
        {
            var go = new GameObject("GemBurstParticle");
            if (_burstPoolRoot != null)
                go.transform.SetParent(_burstPoolRoot.transform, false);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = FallbackSprite;
            return go.AddComponent<GemBurstParticle>();
        }

        internal static void ReleaseBurstParticle(GemBurstParticle particle)
        {
            if (particle == null || _burstPool == null) return;
            _burstPool.Release(particle);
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

    internal sealed class GemBurstParticle : MonoBehaviour
    {
        private SpriteRenderer _renderer;
        private Vector3        _start;
        private Vector3        _velocity;
        private UnityEngine.Color _color;
        private float          _duration;
        private float          _elapsed;
        private float          _expand;
        private bool           _released;

        private void Awake() => _renderer = GetComponent<SpriteRenderer>();

        public void Initialize(Vector3 position, Vector3 scale, int sortingOrder, Vector3 velocity,
                               float duration, UnityEngine.Color color, float expand = 1f)
        {
            if (_renderer == null)
                _renderer = GetComponent<SpriteRenderer>();

            transform.position   = position;
            transform.localScale = scale;
            _start    = position;
            _velocity = velocity;
            _duration = Mathf.Max(0.01f, duration);
            _color    = color;
            _expand   = Mathf.Max(1f, expand);
            _elapsed  = 0f;
            _released = false;

            if (_renderer != null)
            {
                _renderer.color        = color;
                _renderer.sortingOrder = sortingOrder;
            }
        }

        public void OnSpawn()
        {
            _elapsed  = 0f;
            _released = false;
        }

        public void OnDespawn(Transform poolRoot)
        {
            if (poolRoot != null)
                transform.SetParent(poolRoot, false);

            _velocity = Vector3.zero;
            _elapsed  = 0f;
        }

        private void Update()
        {
            if (_released) return;

            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            transform.position = _start + _velocity * EaseOut(t);
            if (_expand > 1f)
                transform.localScale *= 1f + ((_expand - 1f) * Time.deltaTime / _duration);

            if (_renderer != null)
            {
                var c = _color;
                c.a *= 1f - t;
                _renderer.color = c;
            }

            if (t >= 1f)
            {
                _released = true;
                Gem.ReleaseBurstParticle(this);
            }
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    }
}
