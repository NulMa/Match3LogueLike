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
        private GemView        _view;
        private Vector3        _originalScale;
        private Sprite         _overrideIcon;
        private bool           _isDestroying;

        public BoardTileType TileType    { get; private set; }
        public bool          HasTile     { get; private set; }
        public int           TileCounter { get; private set; }

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _originalScale  = transform.localScale;
            _view = new GemView(transform, _spriteRenderer);
        }

        private void Update()
        {
            _view?.Update(_isDestroying, Data != null);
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

        public void SetTile(BoardTileType type, int counter = 0)
        {
            HasTile     = true;
            TileType    = type;
            TileCounter = counter;
            _view?.SetTile(type);
        }

        public void ClearTile()
        {
            HasTile = false;
            _view?.ClearTile();
        }

        public bool TickDecay()
        {
            if (!HasTile || TileType != BoardTileType.Decay) return false;
            TileCounter--;
            return TileCounter <= 0;
        }

        internal static UnityEngine.Color TileColor(BoardTileType type) => type switch
        {
            BoardTileType.Rock   => new UnityEngine.Color(0.42f, 0.42f, 0.42f, 0.86f),
            BoardTileType.Ice    => new UnityEngine.Color(0.46f, 0.86f, 1.00f, 0.82f),
            BoardTileType.Cursed => new UnityEngine.Color(0.78f, 0.18f, 0.95f, 0.84f),
            BoardTileType.Decay  => new UnityEngine.Color(1.00f, 0.58f, 0.12f, 0.86f),
            _                    => UnityEngine.Color.clear,
        };

        internal static UnityEngine.Color TileGlyphColor(BoardTileType type) => type switch
        {
            BoardTileType.Rock   => new UnityEngine.Color(0.18f, 0.18f, 0.18f, 0.95f),
            BoardTileType.Ice    => new UnityEngine.Color(0.82f, 0.98f, 1.00f, 0.95f),
            BoardTileType.Cursed => new UnityEngine.Color(1.00f, 0.76f, 1.00f, 0.95f),
            BoardTileType.Decay  => new UnityEngine.Color(1.00f, 0.88f, 0.24f, 0.95f),
            _                    => UnityEngine.Color.clear,
        };

        // ── Highlight ────────────────────────────────────────────────────

        public void SetHighlight(bool active)
        {
            _view?.SetHighlight(active);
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
            _view?.SetShineVisible(false);
            try
            {
                SpawnMatchBurst(matchSize, chainIndex);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[BoardInputDiag] Gem burst skipped after exception. gem={name}, exception={ex.GetType().Name}: {ex.Message}");
            }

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
            _view?.ResetShinePhase();
            _view?.SetShineVisible(false);
            _view?.SetSpecialMarkerVisible(false);
        }

        public void OnDespawn()
        {
            Data          = null;
            GemType       = GemType.Normal;
            _overrideIcon = null;
            SetHighlight(false);
            _view?.SetShineVisible(false);
            _view?.SetSpecialMarkerVisible(false);
            ClearTile();
            transform.localScale = _originalScale;
        }

        // ── Visual ───────────────────────────────────────────────────────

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
                    transform.position + Random.Range(0.02f, 0.07f) * dir,
                    (size * Random.Range(0.75f, 1.25f)) * Vector3.one,
                    _spriteRenderer.sortingOrder + 6,
                    (distance * Random.Range(0.7f, 1.25f)) * dir,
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
            _view?.Refresh(Color, GemType, Data, _overrideIcon, _isDestroying);
        }

        // ── Fallback sprite ───────────────────────────────────────────────

        private static Sprite _fallbackSprite;
        private static Sprite _gemRimSprite;
        private static Sprite _shineSprite;
        private static Sprite _ringSprite;
        private static Sprite _redGlyphSprite;
        private static Sprite _blueGlyphSprite;
        private static Sprite _greenGlyphSprite;
        private static Sprite _yellowGlyphSprite;
        private static Sprite _purpleGlyphSprite;
        private static Sprite _whiteGlyphSprite;
        private static Sprite _tileFrameSprite;
        private static Sprite _specialCrossSprite;
        private static Sprite _rainbowRingSprite;
        private static Sprite _tileRockGlyphSprite;
        private static Sprite _tileIceGlyphSprite;
        private static Sprite _tileCursedGlyphSprite;
        private static Sprite _tileDecayGlyphSprite;
        private static ObjectPool<GemBurstParticle> _burstPool;
        private static GameObject _burstPoolRoot;

        internal static Sprite FallbackSprite
        {
            get
            {
                if (_fallbackSprite != null) return _fallbackSprite;
                var tex    = new Texture2D(32, 32) { filterMode = FilterMode.Point };
                var pixels = new Color32[32 * 32];
                System.Array.Fill(pixels, new Color32(255, 255, 255, 255));
                tex.SetPixels32(pixels);
                tex.Apply();
                _fallbackSprite = Sprite.Create(tex, new Rect(0, 0, 32, 32), Vector2.one * 0.5f, 32f);
                return _fallbackSprite;
            }
        }

        internal static Sprite GemRimSprite
        {
            get
            {
                if (_gemRimSprite != null) return _gemRimSprite;
                _gemRimSprite = CreateRingSprite(40, 0.70f, 0.96f);
                return _gemRimSprite;
            }
        }

        internal static Sprite RingSprite
        {
            get
            {
                if (_ringSprite != null) return _ringSprite;
                _ringSprite = CreateRingSprite(40, 0.72f, 0.94f);
                return _ringSprite;
            }
        }

        internal static Sprite ShineSprite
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

        internal static Sprite ColorGlyphSprite(GemColor color) => color switch
        {
            GemColor.Blue   => BlueGlyphSprite,
            GemColor.Green  => GreenGlyphSprite,
            GemColor.Yellow => YellowGlyphSprite,
            GemColor.Purple => PurpleGlyphSprite,
            GemColor.White  => WhiteGlyphSprite,
            _               => RedGlyphSprite,
        };

        internal static UnityEngine.Color GlyphColor(GemColor color) => color switch
        {
            GemColor.Yellow => new UnityEngine.Color(0.12f, 0.10f, 0.02f, 0.92f),
            GemColor.White  => new UnityEngine.Color(0.12f, 0.13f, 0.16f, 0.92f),
            _               => new UnityEngine.Color(1f, 1f, 1f, 0.92f),
        };

        private static Sprite RedGlyphSprite
        {
            get
            {
                if (_redGlyphSprite != null) return _redGlyphSprite;
                _redGlyphSprite = CreateDiamondGlyphSprite();
                return _redGlyphSprite;
            }
        }

        private static Sprite BlueGlyphSprite
        {
            get
            {
                if (_blueGlyphSprite != null) return _blueGlyphSprite;
                _blueGlyphSprite = CreateCircleGlyphSprite();
                return _blueGlyphSprite;
            }
        }

        private static Sprite GreenGlyphSprite
        {
            get
            {
                if (_greenGlyphSprite != null) return _greenGlyphSprite;
                _greenGlyphSprite = CreateTriangleGlyphSprite();
                return _greenGlyphSprite;
            }
        }

        private static Sprite YellowGlyphSprite
        {
            get
            {
                if (_yellowGlyphSprite != null) return _yellowGlyphSprite;
                _yellowGlyphSprite = CreatePlusGlyphSprite();
                return _yellowGlyphSprite;
            }
        }

        private static Sprite PurpleGlyphSprite
        {
            get
            {
                if (_purpleGlyphSprite != null) return _purpleGlyphSprite;
                _purpleGlyphSprite = CreateXGlyphSprite();
                return _purpleGlyphSprite;
            }
        }

        private static Sprite WhiteGlyphSprite
        {
            get
            {
                if (_whiteGlyphSprite != null) return _whiteGlyphSprite;
                _whiteGlyphSprite = CreateSquareGlyphSprite();
                return _whiteGlyphSprite;
            }
        }

        internal static Sprite TileFrameSprite
        {
            get
            {
                if (_tileFrameSprite != null) return _tileFrameSprite;
                _tileFrameSprite = CreateFrameSprite(36, 3);
                return _tileFrameSprite;
            }
        }

        internal static Sprite SpecialCrossSprite
        {
            get
            {
                if (_specialCrossSprite != null) return _specialCrossSprite;
                _specialCrossSprite = CreateRoundedBarSprite(32, 12);
                return _specialCrossSprite;
            }
        }

        internal static Sprite RainbowRingSprite
        {
            get
            {
                if (_rainbowRingSprite != null) return _rainbowRingSprite;
                _rainbowRingSprite = CreateRingSprite(36, 0.56f, 0.78f);
                return _rainbowRingSprite;
            }
        }

        internal static Sprite TileGlyphSprite(BoardTileType type) => type switch
        {
            BoardTileType.Ice    => TileIceGlyphSprite,
            BoardTileType.Cursed => TileCursedGlyphSprite,
            BoardTileType.Decay  => TileDecayGlyphSprite,
            _                    => TileRockGlyphSprite,
        };

        private static Sprite TileRockGlyphSprite
        {
            get
            {
                if (_tileRockGlyphSprite != null) return _tileRockGlyphSprite;
                _tileRockGlyphSprite = CreateRockGlyphSprite();
                return _tileRockGlyphSprite;
            }
        }

        private static Sprite TileIceGlyphSprite
        {
            get
            {
                if (_tileIceGlyphSprite != null) return _tileIceGlyphSprite;
                _tileIceGlyphSprite = CreateIceGlyphSprite();
                return _tileIceGlyphSprite;
            }
        }

        private static Sprite TileCursedGlyphSprite
        {
            get
            {
                if (_tileCursedGlyphSprite != null) return _tileCursedGlyphSprite;
                _tileCursedGlyphSprite = CreateCursedGlyphSprite();
                return _tileCursedGlyphSprite;
            }
        }

        private static Sprite TileDecayGlyphSprite
        {
            get
            {
                if (_tileDecayGlyphSprite != null) return _tileDecayGlyphSprite;
                _tileDecayGlyphSprite = CreateDecayGlyphSprite();
                return _tileDecayGlyphSprite;
            }
        }

        private static Sprite CreateFrameSprite(int size, int thickness)
        {
            var tex = new Texture2D(size, size) { filterMode = FilterMode.Point };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool edge = x < thickness || x >= size - thickness || y < thickness || y >= size - thickness;
                    bool cornerCut = (x < thickness * 2 || x >= size - thickness * 2)
                        && (y < thickness * 2 || y >= size - thickness * 2);
                    byte alpha = (byte)(edge && !cornerCut ? 255 : 0);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
        }

        private static Sprite CreateRingSprite(int size, float inner, float outer)
        {
            var tex = new Texture2D(size, size) { filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;
                    float d = Mathf.Sqrt(nx * nx + ny * ny);
                    float fadeIn = Mathf.Clamp01((d - inner) / 0.05f);
                    float fadeOut = Mathf.Clamp01((outer - d) / 0.05f);
                    byte alpha = (byte)Mathf.RoundToInt(fadeIn * fadeOut * 255f);
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
        }

        private static Sprite CreateRoundedBarSprite(int width, int height)
        {
            var tex = new Texture2D(width, height) { filterMode = FilterMode.Bilinear };
            var pixels = new Color32[width * height];
            float radius = height * 0.5f;
            float left = radius - 0.5f;
            float right = width - radius - 0.5f;
            float cy = (height - 1) * 0.5f;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float cx = Mathf.Clamp(x, left, right);
                    float dx = x - cx;
                    float dy = y - cy;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte alpha = (byte)Mathf.RoundToInt(Mathf.Clamp01(radius - d) * 255f);
                    pixels[y * width + x] = new Color32(255, 255, 255, alpha);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, height), Vector2.one * 0.5f, 32f);
        }

        private static Sprite CreateDiamondGlyphSprite()
        {
            var tex = new Texture2D(24, 24) { filterMode = FilterMode.Point };
            var pixels = new Color32[24 * 24];
            for (int y = 3; y <= 20; y++)
            {
                int halfWidth = 9 - Mathf.Abs(y - 12);
                FillRect(pixels, 24, 12 - halfWidth, y, halfWidth * 2 + 1, 1);
            }
            return CreateGlyphSprite(tex, pixels, 24);
        }

        private static Sprite CreateCircleGlyphSprite()
        {
            var tex = new Texture2D(24, 24) { filterMode = FilterMode.Point };
            var pixels = new Color32[24 * 24];
            for (int y = 3; y <= 20; y++)
            {
                for (int x = 3; x <= 20; x++)
                {
                    int dx = x - 12;
                    int dy = y - 12;
                    int d2 = dx * dx + dy * dy;
                    if (d2 >= 30 && d2 <= 82)
                        pixels[y * 24 + x] = new Color32(255, 255, 255, 255);
                }
            }
            return CreateGlyphSprite(tex, pixels, 24);
        }

        private static Sprite CreateTriangleGlyphSprite()
        {
            var tex = new Texture2D(24, 24) { filterMode = FilterMode.Point };
            var pixels = new Color32[24 * 24];
            for (int y = 5; y <= 19; y++)
            {
                int width = y - 4;
                FillRect(pixels, 24, 12 - width / 2, y, width, 1);
            }
            return CreateGlyphSprite(tex, pixels, 24);
        }

        private static Sprite CreatePlusGlyphSprite()
        {
            var tex = new Texture2D(24, 24) { filterMode = FilterMode.Point };
            var pixels = new Color32[24 * 24];
            FillRect(pixels, 24, 10, 4, 4, 16);
            FillRect(pixels, 24, 4, 10, 16, 4);
            return CreateGlyphSprite(tex, pixels, 24);
        }

        private static Sprite CreateXGlyphSprite()
        {
            var tex = new Texture2D(24, 24) { filterMode = FilterMode.Point };
            var pixels = new Color32[24 * 24];
            DrawLine(pixels, 24, 5, 5, 19, 19, 3);
            DrawLine(pixels, 24, 19, 5, 5, 19, 3);
            return CreateGlyphSprite(tex, pixels, 24);
        }

        private static Sprite CreateSquareGlyphSprite()
        {
            var tex = new Texture2D(24, 24) { filterMode = FilterMode.Point };
            var pixels = new Color32[24 * 24];
            FillRect(pixels, 24, 5, 5, 14, 3);
            FillRect(pixels, 24, 5, 16, 14, 3);
            FillRect(pixels, 24, 5, 5, 3, 14);
            FillRect(pixels, 24, 16, 5, 3, 14);
            return CreateGlyphSprite(tex, pixels, 24);
        }

        private static Sprite CreateRockGlyphSprite()
        {
            var tex = new Texture2D(24, 24) { filterMode = FilterMode.Point };
            var pixels = new Color32[24 * 24];
            FillRect(pixels, 24, 4, 5, 7, 7);
            FillRect(pixels, 24, 11, 4, 8, 8);
            FillRect(pixels, 24, 7, 13, 10, 7);
            return CreateGlyphSprite(tex, pixels, 24);
        }

        private static Sprite CreateIceGlyphSprite()
        {
            var tex = new Texture2D(24, 24) { filterMode = FilterMode.Point };
            var pixels = new Color32[24 * 24];
            DrawLine(pixels, 24, 12, 3, 12, 20, 2);
            DrawLine(pixels, 24, 4, 12, 20, 12, 2);
            DrawLine(pixels, 24, 6, 6, 18, 18, 1);
            DrawLine(pixels, 24, 18, 6, 6, 18, 1);
            return CreateGlyphSprite(tex, pixels, 24);
        }

        private static Sprite CreateCursedGlyphSprite()
        {
            var tex = new Texture2D(24, 24) { filterMode = FilterMode.Point };
            var pixels = new Color32[24 * 24];
            DrawLine(pixels, 24, 12, 3, 20, 12, 2);
            DrawLine(pixels, 24, 20, 12, 12, 20, 2);
            DrawLine(pixels, 24, 12, 20, 4, 12, 2);
            DrawLine(pixels, 24, 4, 12, 12, 3, 2);
            DrawLine(pixels, 24, 8, 8, 16, 16, 1);
            DrawLine(pixels, 24, 16, 8, 8, 16, 1);
            return CreateGlyphSprite(tex, pixels, 24);
        }

        private static Sprite CreateDecayGlyphSprite()
        {
            var tex = new Texture2D(24, 24) { filterMode = FilterMode.Point };
            var pixels = new Color32[24 * 24];
            FillRect(pixels, 24, 6, 4, 12, 3);
            FillRect(pixels, 24, 6, 17, 12, 3);
            DrawLine(pixels, 24, 8, 7, 16, 17, 2);
            DrawLine(pixels, 24, 16, 7, 8, 17, 2);
            return CreateGlyphSprite(tex, pixels, 24);
        }

        private static Sprite CreateGlyphSprite(Texture2D tex, Color32[] pixels, int size)
        {
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
        }

        private static void FillRect(Color32[] pixels, int size, int x, int y, int width, int height)
        {
            for (int iy = y; iy < y + height; iy++)
            {
                for (int ix = x; ix < x + width; ix++)
                {
                    if (ix < 0 || ix >= size || iy < 0 || iy >= size) continue;
                    pixels[iy * size + ix] = new Color32(255, 255, 255, 255);
                }
            }
        }

        private static void DrawLine(Color32[] pixels, int size, int x0, int y0, int x1, int y1, int thickness)
        {
            int dx = Mathf.Abs(x1 - x0);
            int sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0);
            int sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;

            while (true)
            {
                FillRect(pixels, size, x0 - thickness / 2, y0 - thickness / 2, thickness, thickness);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy)
                {
                    err += dy;
                    x0 += sx;
                }
                if (e2 <= dx)
                {
                    err += dx;
                    y0 += sy;
                }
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
            try
            {
                _burstPool.Release(particle);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[BoardInputDiag] Gem burst particle release failed. exception={ex.GetType().Name}: {ex.Message}");
            }
        }

    }

    internal sealed class GemView
    {
        private const float HIGHLIGHT_PULSE_SPEED = 5.5f;

        private readonly SpriteRenderer _baseRenderer;
        private SpriteRenderer _rimRenderer;
        private SpriteRenderer _highlightRenderer;
        private SpriteRenderer _shineRenderer;
        private SpriteRenderer _colorGlyphRenderer;
        private SpriteRenderer _specialMarkerRenderer;
        private SpriteRenderer _tileRenderer;
        private SpriteRenderer _tileGlyphRenderer;
        private bool _highlightActive;
        private float _shinePhase;
        private float _highlightPhase;

        internal GemView(Transform root, SpriteRenderer baseRenderer)
        {
            _baseRenderer = baseRenderer;
            CreateRim(root);
            CreateHighlight(root);
            CreateShine(root);
            CreateColorGlyph(root);
            CreateSpecialMarker(root);
            CreateTileOverlay(root);
            ResetShinePhase();
        }

        internal void Update(bool isDestroying, bool hasData)
        {
            UpdateShine(isDestroying, hasData);
            UpdateHighlight();
        }

        internal void Refresh(GemColor color, GemType gemType, GemColorData data, Sprite overrideIcon, bool isDestroying)
        {
            if (data == null || _baseRenderer == null) return;

            Sprite icon = overrideIcon != null ? overrideIcon : data.Icon;
            bool hasIcon = icon != null;
            if (icon != null)
            {
                _baseRenderer.sprite = icon;
                _baseRenderer.color  = SpecialTint(gemType, UnityEngine.Color.white);
            }
            else
            {
                _baseRenderer.sprite = Gem.FallbackSprite;
                _baseRenderer.color  = SpecialTint(gemType, GetDebugColor(color));
            }

            ConfigureColorGlyph(color, hasIcon);

            if (!isDestroying)
                SetShineVisible(true);

            ConfigureSpecialMarker(gemType);
        }

        internal void SetTile(BoardTileType type)
        {
            if (_tileRenderer != null)
            {
                _tileRenderer.color = Gem.TileColor(type);
                _tileRenderer.gameObject.SetActive(true);
            }
            if (_tileGlyphRenderer != null)
            {
                _tileGlyphRenderer.sprite = Gem.TileGlyphSprite(type);
                _tileGlyphRenderer.color = Gem.TileGlyphColor(type);
                _tileGlyphRenderer.gameObject.SetActive(true);
            }
        }

        internal void ClearTile()
        {
            if (_tileRenderer != null)
                _tileRenderer.gameObject.SetActive(false);
            if (_tileGlyphRenderer != null)
                _tileGlyphRenderer.gameObject.SetActive(false);
        }

        internal void SetHighlight(bool active)
        {
            _highlightActive = active;
            _highlightPhase  = 0f;
            if (_highlightRenderer != null)
                _highlightRenderer.gameObject.SetActive(active);
        }

        internal void SetShineVisible(bool visible)
        {
            if (_shineRenderer != null)
                _shineRenderer.gameObject.SetActive(visible);
        }

        internal void SetSpecialMarkerVisible(bool visible)
        {
            if (_specialMarkerRenderer != null)
                _specialMarkerRenderer.gameObject.SetActive(visible);
        }

        internal void ResetShinePhase()
        {
            _shinePhase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void CreateRim(Transform root)
        {
            var go = new GameObject("Rim");
            go.transform.SetParent(root, false);
            go.transform.localScale    = Vector3.one * 1.08f;
            go.transform.localPosition = Vector3.zero;

            _rimRenderer              = go.AddComponent<SpriteRenderer>();
            _rimRenderer.sprite       = Gem.GemRimSprite;
            _rimRenderer.color        = new UnityEngine.Color(0.03f, 0.04f, 0.06f, 0.72f);
            _rimRenderer.sortingOrder = _baseRenderer.sortingOrder - 1;
            go.SetActive(true);
        }

        private void CreateHighlight(Transform root)
        {
            var go = new GameObject("Highlight");
            go.transform.SetParent(root, false);
            go.transform.localScale    = Vector3.one * 1.28f;
            go.transform.localPosition = Vector3.zero;

            _highlightRenderer              = go.AddComponent<SpriteRenderer>();
            _highlightRenderer.sprite       = Gem.RingSprite;
            _highlightRenderer.color        = new UnityEngine.Color(0.26f, 0.92f, 1f, 0.88f);
            _highlightRenderer.sortingOrder = _baseRenderer.sortingOrder + 6;
            go.SetActive(false);
        }

        private void CreateShine(Transform root)
        {
            var go = new GameObject("Shine");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(-0.16f, 0.18f, 0f);
            go.transform.localScale    = new Vector3(0.22f, 0.12f, 1f);

            _shineRenderer              = go.AddComponent<SpriteRenderer>();
            _shineRenderer.sprite       = Gem.ShineSprite;
            _shineRenderer.color        = new UnityEngine.Color(1f, 1f, 1f, 0.14f);
            _shineRenderer.sortingOrder = _baseRenderer.sortingOrder + 3;
            go.SetActive(true);
        }

        private void CreateColorGlyph(Transform root)
        {
            var go = new GameObject("ColorGlyph");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(-0.25f, -0.24f, 0f);
            go.transform.localScale    = Vector3.one * 0.36f;

            _colorGlyphRenderer              = go.AddComponent<SpriteRenderer>();
            _colorGlyphRenderer.sprite       = Gem.ColorGlyphSprite(GemColor.Red);
            _colorGlyphRenderer.color        = new UnityEngine.Color(1f, 1f, 1f, 0.92f);
            _colorGlyphRenderer.sortingOrder = _baseRenderer.sortingOrder + 4;
            go.SetActive(false);
        }

        private void CreateSpecialMarker(Transform root)
        {
            var go = new GameObject("SpecialMarker");
            go.transform.SetParent(root, false);
            go.transform.localPosition = Vector3.zero;

            _specialMarkerRenderer              = go.AddComponent<SpriteRenderer>();
            _specialMarkerRenderer.sprite       = Gem.SpecialCrossSprite;
            _specialMarkerRenderer.color        = new UnityEngine.Color(1f, 0.94f, 0.28f, 0.92f);
            _specialMarkerRenderer.sortingOrder = _baseRenderer.sortingOrder + 5;
            go.SetActive(false);
        }

        private void CreateTileOverlay(Transform root)
        {
            var go = new GameObject("TileOverlay");
            go.transform.SetParent(root, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localScale    = Vector3.one * 1.06f;
            _tileRenderer              = go.AddComponent<SpriteRenderer>();
            _tileRenderer.sprite       = Gem.TileFrameSprite;
            _tileRenderer.sortingOrder = _baseRenderer.sortingOrder + 2;
            go.SetActive(false);

            var glyph = new GameObject("TileGlyph");
            glyph.transform.SetParent(root, false);
            glyph.transform.localPosition = new Vector3(0.28f, -0.28f, 0f);
            glyph.transform.localScale    = Vector3.one * 0.3f;
            _tileGlyphRenderer              = glyph.AddComponent<SpriteRenderer>();
            _tileGlyphRenderer.sprite       = Gem.TileGlyphSprite(BoardTileType.Rock);
            _tileGlyphRenderer.sortingOrder = _baseRenderer.sortingOrder + 7;
            glyph.SetActive(false);
        }

        private void UpdateShine(bool isDestroying, bool hasData)
        {
            if (_shineRenderer == null || isDestroying || !hasData)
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
            _highlightRenderer.transform.localScale = Vector3.one * Mathf.Lerp(1.18f, 1.34f, pulse);
            _highlightRenderer.color = new UnityEngine.Color(0.26f, 0.92f, 1f, Mathf.Lerp(0.56f, 0.96f, pulse));
        }

        private void ConfigureColorGlyph(GemColor color, bool hasIcon)
        {
            if (_colorGlyphRenderer == null) return;

            if (hasIcon)
            {
                _colorGlyphRenderer.gameObject.SetActive(false);
                return;
            }

            _colorGlyphRenderer.sprite = Gem.ColorGlyphSprite(color);
            _colorGlyphRenderer.color = Gem.GlyphColor(color);
            _colorGlyphRenderer.gameObject.SetActive(true);
        }

        private void ConfigureSpecialMarker(GemType gemType)
        {
            if (_specialMarkerRenderer == null) return;

            switch (gemType)
            {
                case GemType.CrossH:
                    _specialMarkerRenderer.sprite = Gem.SpecialCrossSprite;
                    _specialMarkerRenderer.transform.localRotation = Quaternion.identity;
                    _specialMarkerRenderer.transform.localScale = new Vector3(0.82f, 0.2f, 1f);
                    _specialMarkerRenderer.color = new UnityEngine.Color(1f, 0.96f, 0.34f, 0.9f);
                    _specialMarkerRenderer.gameObject.SetActive(true);
                    break;

                case GemType.CrossV:
                    _specialMarkerRenderer.sprite = Gem.SpecialCrossSprite;
                    _specialMarkerRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    _specialMarkerRenderer.transform.localScale = new Vector3(0.82f, 0.2f, 1f);
                    _specialMarkerRenderer.color = new UnityEngine.Color(1f, 0.96f, 0.34f, 0.9f);
                    _specialMarkerRenderer.gameObject.SetActive(true);
                    break;

                case GemType.Rainbow:
                    _specialMarkerRenderer.sprite = Gem.RainbowRingSprite;
                    _specialMarkerRenderer.transform.localRotation = Quaternion.identity;
                    _specialMarkerRenderer.transform.localScale = Vector3.one * 0.92f;
                    _specialMarkerRenderer.color = new UnityEngine.Color(0.88f, 0.95f, 1f, 0.95f);
                    _specialMarkerRenderer.gameObject.SetActive(true);
                    break;

                default:
                    SetSpecialMarkerVisible(false);
                    break;
            }
        }

        private static UnityEngine.Color SpecialTint(GemType type, UnityEngine.Color baseColor) =>
            type switch
            {
                GemType.CrossH  => UnityEngine.Color.Lerp(baseColor, UnityEngine.Color.white, 0.45f),
                GemType.CrossV  => UnityEngine.Color.Lerp(baseColor, UnityEngine.Color.white, 0.45f),
                GemType.Rainbow => new UnityEngine.Color(0.95f, 0.95f, 1f),
                _               => baseColor,
            };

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

            try
            {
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
            catch (MissingReferenceException)
            {
                _released = true;
            }
        }

        private static float EaseOut(float t) => 1f - (1f - t) * (1f - t);
    }
}
