using System.Collections;
using System.Collections.Generic;
using Match3.Combat;

using Match3.Core;
using Match3.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Match3.UI
{
    public class SkillSlotUI : MonoBehaviour
    {
        [SerializeField] private Button   _button;
        [SerializeField] private Image    _icon;
        [SerializeField] private Image    _dimOverlay;
        [SerializeField] private TMP_Text _costText;

        private const float HOLD_THRESHOLD = 0.5f;

        private SkillInstance                _skill;
        private System.Action<SkillInstance> _onClicked;
        private SkillInfoPopupUI             _infoPopup;
        private System.Func<int>             _getRelicCostDelta;
        private bool                         _holdTriggered;
        private bool                         _lastUsable;
        private bool                         _hasUsableState;
        private Coroutine                    _holdCoroutine;
        private Coroutine                    _readyPulseCoroutine;
        private Vector3                      _baseScale;
        private Color                        _baseIconColor = Color.white;
        private Color                        _baseCostColor = Color.white;
        private Image                        _buttonImage;
        private Color                        _baseButtonColor = Color.white;

        public void Initialize(SkillInstance skill, System.Action<SkillInstance> onClicked, SkillInfoPopupUI infoPopup, System.Func<int> getRelicCostDelta = null)
        {
            _skill             = skill;
            _onClicked         = onClicked;
            _infoPopup         = infoPopup;
            _getRelicCostDelta = getRelicCostDelta;
            _baseScale         = transform.localScale;
            _buttonImage       = _button != null ? _button.GetComponent<Image>() : null;
            if (_icon != null) _baseIconColor = _icon.color;
            if (_costText != null) _baseCostColor = _costText.color;
            if (_buttonImage != null) _baseButtonColor = _buttonImage.color;

            if (_icon != null && skill.Base.Icon != null)
                _icon.sprite = skill.Base.Icon;

            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(OnButtonClick);

            // 버튼 GO에 직접 EventTrigger 등록 — Button 계층 관계와 무관하게 확실히 수신
            RegisterHoldTriggers(_button.gameObject);

            RefreshCostText();
        }

        public void RefreshUsable(bool usable, IReadOnlyDictionary<GemColor, int> resources)
        {
            _button.interactable = usable;
            ApplyUsableVisuals(usable);
            if (_dimOverlay != null)
            {
                _dimOverlay.gameObject.SetActive(!usable);
                _dimOverlay.raycastTarget = false;
            }
            RefreshCostText(resources);

            if (usable && (!_hasUsableState || !_lastUsable))
                PlayReadyPulse();

            _lastUsable      = usable;
            _hasUsableState  = true;
        }

        // ── 홀드 감지 ─────────────────────────────────────────────────────

        private void RegisterHoldTriggers(GameObject target)
        {
            var trigger = target.GetComponent<EventTrigger>() ?? target.AddComponent<EventTrigger>();
            trigger.triggers.Clear();

            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => OnHoldDown());
            trigger.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => OnHoldUp());
            trigger.triggers.Add(up);
        }

        private void OnHoldDown()
        {
            _holdTriggered = false;
            if (_holdCoroutine != null) StopCoroutine(_holdCoroutine);
            _holdCoroutine = StartCoroutine(HoldRoutine());
        }

        private void OnHoldUp()
        {
            if (_holdCoroutine != null)
            {
                StopCoroutine(_holdCoroutine);
                _holdCoroutine = null;
            }
            if (_holdTriggered)
                _infoPopup?.Hide();
        }

        private IEnumerator HoldRoutine()
        {
            yield return new WaitForSeconds(HOLD_THRESHOLD);
            _holdTriggered = true;
            ShowInfo();
        }

        private void OnButtonClick()
        {
            if (_holdTriggered) return;
            _onClicked?.Invoke(_skill);
        }

        private void ShowInfo()
        {
            if (_skill == null || _infoPopup == null) return;
            _infoPopup.transform.SetAsLastSibling();
            _infoPopup.Show(_skill);
        }

        private void RefreshCostText(IReadOnlyDictionary<GemColor, int> resources = null)
        {
            if (_costText == null || _skill?.Base.Costs == null || _skill.Base.Costs.Length == 0)
            {
                if (_costText != null) _costText.text = string.Empty;
                return;
            }

            var computed   = _skill.Compute();
            var cost       = _skill.Base.Costs[0];
            int relicDelta = _getRelicCostDelta?.Invoke() ?? 0;
            int required   = SkillExecutor.ScaleCost(cost.Amount, computed.CostScale, computed.CostFlatDelta + relicDelta);
            bool hasResourceSnapshot = resources != null;
            int have       = hasResourceSnapshot && resources.TryGetValue(cost.Color, out int v) ? v : 0;
            _costText.text = $"{required}/{have}";
            _costText.color = !hasResourceSnapshot || have >= required
                ? _baseCostColor
                : new Color(1f, 0.42f, 0.32f, 1f);
        }

        private void ApplyUsableVisuals(bool usable)
        {
            if (_icon != null)
                _icon.color = usable ? _baseIconColor : new Color(_baseIconColor.r, _baseIconColor.g, _baseIconColor.b, 0.48f);

            if (_buttonImage != null)
                _buttonImage.color = usable
                    ? Color.Lerp(_baseButtonColor, Color.white, 0.08f)
                    : Color.Lerp(_baseButtonColor, Color.black, 0.28f);
        }

        private void PlayReadyPulse()
        {
            if (!gameObject.activeInHierarchy) return;
            if (_readyPulseCoroutine != null)
                StopCoroutine(_readyPulseCoroutine);
            _readyPulseCoroutine = StartCoroutine(ReadyPulseRoutine());
        }

        private IEnumerator ReadyPulseRoutine()
        {
            const float DURATION = 0.16f;
            float elapsed = 0f;

            while (elapsed < DURATION)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / DURATION);
                float bump = Mathf.Sin(t * Mathf.PI) * 0.08f;
                transform.localScale = _baseScale * (1f + bump);
                yield return null;
            }

            transform.localScale = _baseScale;
            _readyPulseCoroutine = null;
        }
    }
}
