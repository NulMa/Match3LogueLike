using System.Collections;
using System.Collections.Generic;
using Match3.Combat;
using Match3.Core;
using TMPro;
using UnityEngine;

namespace Match3.UI
{
    // Floating combat feedback text uses ObjectPool to avoid runtime churn.
    public class DamageNumberUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text _damageTextPrefab;
        [SerializeField] private RectTransform _enemyAnchor;
        [SerializeField] private RectTransform _playerAnchor;
        [SerializeField] private float _floatDistance = 60f;
        [SerializeField] private float _duration = 0.8f;

        private int  _lastPlayerShield;
        private bool _hasPlayerShieldSnapshot;
        private readonly List<TMP_Text> _activeTexts = new List<TMP_Text>(16);
        private ObjectPool<TMP_Text> _damageTextPool;
        private RectTransform _poolRoot;
        private Vector2 _prefabAnchoredPosition;
        private static DamageNumberUI _activeInstance;

        private static readonly Color EnemyDamageColor  = new Color(1f, 0.88f, 0.42f);
        private static readonly Color PlayerDamageColor = new Color(1f, 0.34f, 0.28f);
        private static readonly Color HealColor         = new Color(0.38f, 1f, 0.48f);

        private void Awake()
        {
            _activeInstance = this;
            TextMeshProStyleUtility.ApplyDefaultFont(_damageTextPrefab, true);
            EnsurePool();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<DamageEvent>(OnDamage);
            EventBus.Subscribe<PlayerHealedEvent>(OnPlayerHealed);
            EventBus.Subscribe<PlayerHpChangedEvent>(OnPlayerHpChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<DamageEvent>(OnDamage);
            EventBus.Unsubscribe<PlayerHealedEvent>(OnPlayerHealed);
            EventBus.Unsubscribe<PlayerHpChangedEvent>(OnPlayerHpChanged);
            StopAllCoroutines();
            ReleaseActiveTexts();
            if (_activeInstance == this)
                _activeInstance = null;
        }

        public static bool TryGetCombatAnchors(out RectTransform enemyAnchor, out RectTransform playerAnchor)
        {
            enemyAnchor = null;
            playerAnchor = null;

            if (_activeInstance == null)
                return false;

            enemyAnchor = _activeInstance._enemyAnchor;
            playerAnchor = _activeInstance._playerAnchor;
            return enemyAnchor != null || playerAnchor != null;
        }

        private void OnDamage(DamageEvent evt)
        {
            var anchor = evt.IsToPlayer ? _playerAnchor : _enemyAnchor;
            if (anchor == null) return;
            var color = evt.IsToPlayer ? PlayerDamageColor : EnemyDamageColor;
            StartCoroutine(SpawnRoutine(evt.Amount.ToString(), anchor, color, 1f));
        }

        private void OnPlayerHealed(PlayerHealedEvent evt)
        {
            if (_playerAnchor == null || evt.Amount <= 0) return;
            StartCoroutine(SpawnRoutine($"+{evt.Amount}", _playerAnchor, HealColor, 0.9f));
        }

        private void OnPlayerHpChanged(PlayerHpChangedEvent evt)
        {
            if (!_hasPlayerShieldSnapshot)
            {
                _lastPlayerShield = evt.Shield;
                _hasPlayerShieldSnapshot = true;
                return;
            }

            _lastPlayerShield = evt.Shield;
        }

        private IEnumerator SpawnRoutine(string text, RectTransform anchor, Color color, float scale)
        {
            EnsurePool();
            if (_damageTextPool == null) yield break;

            var txt = _damageTextPool.Get();
            _activeTexts.Add(txt);
            txt.text = text;
            txt.color = color;
            var rect = txt.rectTransform;
            rect.SetParent(anchor, false);
            rect.anchoredPosition = _prefabAnchoredPosition;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one * scale;

            var startPos = rect.anchoredPosition;
            var endPos   = startPos + Vector2.up * _floatDistance;
            float t = 0f;
            float duration = Mathf.Max(0.01f, _duration);

            while (t < 1f)
            {
                if (txt == null) yield break;
                t += Time.deltaTime / duration;
                rect.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
                txt.color = new Color(color.r, color.g, color.b, 1f - t);
                yield return null;
            }

            ReleaseText(txt);
        }

        private void EnsurePool()
        {
            if (_damageTextPool != null || _damageTextPrefab == null) return;

            var rootGo = new GameObject("DamageTextPool");
            rootGo.transform.SetParent(transform, false);
            _poolRoot = rootGo.AddComponent<RectTransform>();
            _prefabAnchoredPosition = _damageTextPrefab.rectTransform.anchoredPosition;

            _damageTextPool = new ObjectPool<TMP_Text>(
                () => Instantiate(_damageTextPrefab, _poolRoot),
                onRelease: ResetPooledText,
                defaultCapacity: 12,
                maxSize: 64);
        }

        private void ReleaseText(TMP_Text txt)
        {
            if (txt == null || _damageTextPool == null) return;
            if (!_activeTexts.Remove(txt)) return;
            _damageTextPool.Release(txt);
        }

        private void ReleaseActiveTexts()
        {
            if (_damageTextPool == null)
            {
                _activeTexts.Clear();
                return;
            }

            for (int i = _activeTexts.Count - 1; i >= 0; i--)
            {
                var txt = _activeTexts[i];
                _activeTexts.RemoveAt(i);
                if (txt != null)
                    _damageTextPool.Release(txt);
            }
        }

        private void ResetPooledText(TMP_Text txt)
        {
            if (txt == null) return;

            TextMeshProStyleUtility.ApplyDefaultFont(txt, true);
            txt.text = string.Empty;
            txt.color = Color.white;
            var rect = txt.rectTransform;
            if (_poolRoot != null)
                rect.SetParent(_poolRoot, false);
            rect.anchoredPosition = _prefabAnchoredPosition;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
        }
    }

}
