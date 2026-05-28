using System.Collections;
using Match3.Core;
using TMPro;
using UnityEngine;

namespace Match3.UI
{
    // Phase 0: 단순 생성·코루틴. Phase 1에서 ObjectPool로 교체 예정.
    public class DamageNumberUI : MonoBehaviour
    {
        [SerializeField] private TMP_Text _damageTextPrefab;
        [SerializeField] private RectTransform _enemyAnchor;
        [SerializeField] private RectTransform _playerAnchor;
        [SerializeField] private float _floatDistance = 60f;
        [SerializeField] private float _duration = 0.8f;

        private int  _lastPlayerShield;
        private bool _hasPlayerShieldSnapshot;

        private static readonly Color EnemyDamageColor  = new Color(1f, 0.88f, 0.42f);
        private static readonly Color PlayerDamageColor = new Color(1f, 0.34f, 0.28f);
        private static readonly Color HealColor         = new Color(0.38f, 1f, 0.48f);
        private static readonly Color ShieldColor       = new Color(0.42f, 0.82f, 1f);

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

            int delta = evt.Shield - _lastPlayerShield;
            _lastPlayerShield = evt.Shield;

            if (_playerAnchor == null || delta <= 0) return;
            StartCoroutine(SpawnRoutine($"+{delta}", _playerAnchor, ShieldColor, 0.82f));
        }

        private IEnumerator SpawnRoutine(string text, RectTransform anchor, Color color, float scale)
        {
            var txt = Instantiate(_damageTextPrefab, anchor);
            txt.text = text;
            txt.color = color;
            txt.rectTransform.localScale = Vector3.one * scale;

            var startPos = txt.rectTransform.anchoredPosition;
            var endPos   = startPos + Vector2.up * _floatDistance;
            float t = 0f;

            while (t < 1f)
            {
                t += Time.deltaTime / _duration;
                txt.rectTransform.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
                txt.color = new Color(color.r, color.g, color.b, 1f - t);
                yield return null;
            }

            Destroy(txt.gameObject);
        }
    }
}
