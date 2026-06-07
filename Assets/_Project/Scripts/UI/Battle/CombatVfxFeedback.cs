using System;
using Match3.Combat;
using Match3.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Match3.UI
{
    [DefaultExecutionOrder(-89)]
    public sealed class CombatVfxFeedback : MonoBehaviour
    {
        private const int PoolSize = 14;
        private const float AttackFrameSeconds = 0.085f;
        private const float HitFrameSeconds = 0.09f;

        private static CombatVfxFeedback _instance;

        private Sprite[] _attackFrames;
        private Sprite[] _hitFrames;

        private Image[] _images;
        private RectTransform[] _rects;
        private RectTransform _poolRoot;
        private Sprite[][] _activeFrames;
        private Color[] _baseColors;
        private float[] _elapsed;
        private float[] _frameSeconds;
        private int[] _frameIndex;
        private bool[] _active;

        private int _fallbackPoolIndex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (_instance != null) return;
            var go = new GameObject("CombatVfxFeedback");
            DontDestroyOnLoad(go);
            go.AddComponent<CombatVfxFeedback>();
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
            EnsureInitialized();
        }

        private void OnEnable()
        {
            EnsureInitialized();
            EventBus.Subscribe<SkillUsedEvent>(OnSkillUsed);
            EventBus.Subscribe<DamageEvent>(OnDamage);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SkillUsedEvent>(OnSkillUsed);
            EventBus.Unsubscribe<DamageEvent>(OnDamage);
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            for (int i = 0; i < PoolSize; i++)
            {
                if (!_active[i]) continue;
                AdvanceEffect(i, delta);
            }
        }

        private void OnSkillUsed(SkillUsedEvent _)
        {
            PlayAtEnemy(_attackFrames, new Vector2(0f, 18f), new Vector2(420f, 300f), AttackFrameSeconds, new Color(1f, 0.88f, 0.76f, 0.95f));
        }

        private void OnDamage(DamageEvent evt)
        {
            if (evt.Amount <= 0) return;
            if (evt.IsToPlayer) return;

            float size = evt.IsCrit ? 260f : 210f;
            PlayAtEnemy(_hitFrames, Vector2.zero, new Vector2(size, size), HitFrameSeconds, Color.white);
        }

        private void LoadFrames()
        {
            _attackFrames = LoadSorted("Vfx/Pixel/Attack");
            _hitFrames = LoadSorted("Vfx/Pixel/Hit");
        }

        private void EnsureInitialized()
        {
            if (_attackFrames == null || _hitFrames == null)
                LoadFrames();

            if (_images == null || _rects == null || _poolRoot == null)
                BuildPool();
        }

        private static Sprite[] LoadSorted(string path)
        {
            var frames = Resources.LoadAll<Sprite>(path);
            Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
            return frames;
        }

        private void BuildPool()
        {
            var poolGo = new GameObject("CombatVfxPool");
            poolGo.transform.SetParent(transform, false);
            _poolRoot = poolGo.AddComponent<RectTransform>();

            _images = new Image[PoolSize];
            _rects = new RectTransform[PoolSize];
            _activeFrames = new Sprite[PoolSize][];
            _baseColors = new Color[PoolSize];
            _elapsed = new float[PoolSize];
            _frameSeconds = new float[PoolSize];
            _frameIndex = new int[PoolSize];
            _active = new bool[PoolSize];

            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject("CombatVfx");
                go.transform.SetParent(_poolRoot, false);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);

                var image = go.AddComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget = false;
                image.enabled = false;

                _rects[i] = rt;
                _images[i] = image;
            }
        }

        private void PlayAtEnemy(Sprite[] frames, Vector2 offset, Vector2 size, float frameSeconds, Color color)
        {
            if (!TryGetEnemyVfxAnchor(out var enemyAnchor))
                return;

            Play(frames, enemyAnchor, offset, size, frameSeconds, color);
        }

        private static bool TryGetEnemyVfxAnchor(out RectTransform anchor)
        {
            if (EnemyHUDUI.TryGetEnemyPortraitAnchor(out anchor) && anchor != null)
                return true;

            if (DamageNumberUI.TryGetCombatAnchors(out anchor, out _) && anchor != null)
                return true;

            anchor = null;
            return false;
        }

        private void Play(Sprite[] frames, RectTransform parent, Vector2 offset, Vector2 size, float frameSeconds, Color color)
        {
            EnsureInitialized();
            if (frames == null || frames.Length == 0 || parent == null)
                return;

            int index = AcquireSlot();
            _activeFrames[index] = frames;
            _baseColors[index] = color;
            _elapsed[index] = 0f;
            _frameSeconds[index] = frameSeconds;
            _frameIndex[index] = 0;
            _active[index] = true;

            var image = _images[index];
            image.sprite = frames[0];
            image.color = color;
            image.enabled = true;

            var rect = _rects[index];
            rect.SetParent(parent, false);
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
            rect.localScale = Vector3.one;
        }

        private int AcquireSlot()
        {
            for (int i = 0; i < PoolSize; i++)
            {
                if (!_active[i])
                    return i;
            }

            int index = _fallbackPoolIndex;
            _fallbackPoolIndex++;
            if (_fallbackPoolIndex >= PoolSize)
                _fallbackPoolIndex = 0;

            return index;
        }

        private void AdvanceEffect(int index, float delta)
        {
            _elapsed[index] += delta;
            if (_elapsed[index] < _frameSeconds[index])
                return;

            _elapsed[index] -= _frameSeconds[index];
            _frameIndex[index]++;

            var frames = _activeFrames[index];
            if (frames == null || _frameIndex[index] >= frames.Length)
            {
                Deactivate(index);
                return;
            }

            _images[index].sprite = frames[_frameIndex[index]];

            float progress = _frameIndex[index] / (float)Mathf.Max(1, frames.Length - 1);
            var color = _baseColors[index];
            color.a *= 1f - Mathf.Clamp01((progress - 0.7f) / 0.3f);
            _images[index].color = color;
            _rects[index].localScale = Vector3.one * Mathf.Lerp(0.86f, 1.16f, progress);
        }

        private void Deactivate(int index)
        {
            _active[index] = false;
            _activeFrames[index] = null;
            _images[index].enabled = false;
            if (_poolRoot != null)
                _rects[index].SetParent(_poolRoot, false);
        }
    }
}
