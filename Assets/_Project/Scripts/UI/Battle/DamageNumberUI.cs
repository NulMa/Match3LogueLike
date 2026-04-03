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

        private void OnEnable()  => EventBus.Subscribe<DamageEvent>(OnDamage);
        private void OnDisable() => EventBus.Unsubscribe<DamageEvent>(OnDamage);

        private void OnDamage(DamageEvent evt)
        {
            var anchor = evt.IsToPlayer ? _playerAnchor : _enemyAnchor;
            if (anchor == null) return;
            StartCoroutine(SpawnRoutine(evt.Amount, anchor));
        }

        private IEnumerator SpawnRoutine(int amount, RectTransform anchor)
        {
            var txt = Instantiate(_damageTextPrefab, anchor);
            txt.text = amount.ToString();
            txt.color = Color.white;

            var startPos = txt.rectTransform.anchoredPosition;
            var endPos   = startPos + Vector2.up * _floatDistance;
            float t = 0f;

            while (t < 1f)
            {
                t += Time.deltaTime / _duration;
                txt.rectTransform.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
                txt.color = new Color(1f, 1f, 1f, 1f - t);
                yield return null;
            }

            Destroy(txt.gameObject);
        }
    }
}
