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
        private const float CardWidth = 220f;
        private const float CardHeight = 156f;
        private const float TouchTargetSize = 96f;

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
        private TextMeshProUGUI              _fallbackLabel;
        private Color                        _baseButtonColor = Color.white;

        public void Initialize(SkillInstance skill, System.Action<SkillInstance> onClicked, SkillInfoPopupUI infoPopup, System.Func<int> getRelicCostDelta = null)
        {
            ConfigureLayout();
            _skill             = skill;
            _onClicked         = onClicked;
            _infoPopup         = infoPopup;
            _getRelicCostDelta = getRelicCostDelta;
            _baseScale         = transform.localScale;
            _buttonImage       = _button != null ? _button.GetComponent<Image>() : null;
            if (_icon == null && _buttonImage != null) _icon = _buttonImage;
            if (_icon != null) _baseIconColor = _icon.color;
            if (_costText != null) _baseCostColor = _costText.color;
            if (_buttonImage != null) _baseButtonColor = _buttonImage.color;

            ApplyIconVisual(skill.Base);

            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(OnButtonClick);

            // 버튼 GO에 직접 EventTrigger 등록 — Button 계층 관계와 무관하게 확실히 수신
            RegisterHoldTriggers(_button.gameObject);

            RefreshCostText();
        }

        private void OnDisable()
        {
            if (_holdCoroutine != null)
            {
                StopCoroutine(_holdCoroutine);
                _holdCoroutine = null;
            }

            if (_readyPulseCoroutine != null)
            {
                StopCoroutine(_readyPulseCoroutine);
                _readyPulseCoroutine = null;
            }

            _holdTriggered = false;
            if (_baseScale != Vector3.zero)
                transform.localScale = _baseScale;
            if (_infoPopup != null)
                _infoPopup.Hide();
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
            var trigger = target.GetComponent<EventTrigger>();
            if (trigger == null) trigger = target.AddComponent<EventTrigger>();
            trigger.triggers.Clear();

            var down = new EventTrigger.Entry { eventID = EventTriggerType.PointerDown };
            down.callback.AddListener(_ => OnHoldDown());
            trigger.triggers.Add(down);

            var up = new EventTrigger.Entry { eventID = EventTriggerType.PointerUp };
            up.callback.AddListener(_ => OnHoldUp());
            trigger.triggers.Add(up);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => CancelHold());
            trigger.triggers.Add(exit);

            var cancel = new EventTrigger.Entry { eventID = EventTriggerType.Cancel };
            cancel.callback.AddListener(_ => CancelHold());
            trigger.triggers.Add(cancel);
        }

        private void OnHoldDown()
        {
            _holdTriggered = false;
            if (_holdCoroutine != null) StopCoroutine(_holdCoroutine);
            _holdCoroutine = StartCoroutine(HoldRoutine());
        }

        private void OnHoldUp()
        {
            CancelHold();
        }

        private void CancelHold()
        {
            if (_holdCoroutine != null)
            {
                StopCoroutine(_holdCoroutine);
                _holdCoroutine = null;
            }

            if (_holdTriggered && _infoPopup != null)
                _infoPopup.Hide();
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
            if (_onClicked != null)
                _onClicked.Invoke(_skill);
        }

        private void ShowInfo()
        {
            if (_skill == null || _infoPopup == null) return;
            _infoPopup.transform.SetAsLastSibling();
            _infoPopup.Show(_skill);
        }

        private void RefreshCostText(IReadOnlyDictionary<GemColor, int> resources = null)
        {
            if (_costText == null || _skill == null || _skill.Base.Costs == null || _skill.Base.Costs.Length == 0)
            {
                if (_costText != null) _costText.text = string.Empty;
                return;
            }

            var computed   = _skill.Compute();
            var cost       = _skill.Base.Costs[0];
            int relicDelta = _getRelicCostDelta != null ? _getRelicCostDelta.Invoke() : 0;
            int required   = SkillExecutor.ScaleCost(cost.Amount, computed.CostScale, computed.CostFlatDelta + relicDelta);
            bool hasResourceSnapshot = resources != null;
            int have       = hasResourceSnapshot && resources.TryGetValue(cost.Color, out int v) ? v : 0;
            _costText.SetText("{0}/{1}", required, have);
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

        private void ApplyIconVisual(SkillData data)
        {
            if (_icon == null || data == null) return;

            EnsureFallbackLabel();
            bool hasIcon = data.Icon != null;
            _icon.sprite = hasIcon ? data.Icon : null;
            _icon.color  = hasIcon ? _baseIconColor : CategoryColor(data.Category);

            if (_fallbackLabel != null)
            {
                _fallbackLabel.gameObject.SetActive(!hasIcon);
                _fallbackLabel.text = ShortSkillLabel(data);
                _fallbackLabel.transform.SetAsLastSibling();
            }

            _baseIconColor = _icon.color;
        }

        private void EnsureFallbackLabel()
        {
            if (_fallbackLabel != null || _icon == null) return;

            var go = new GameObject("FallbackLabel");
            go.transform.SetParent(transform, false);
            var rt = go.AddComponent<RectTransform>();
            var sourceRt = _button != null
                ? _button.GetComponent<RectTransform>()
                : _icon.GetComponent<RectTransform>();
            if (sourceRt != null)
            {
                rt.anchorMin = sourceRt.anchorMin;
                rt.anchorMax = sourceRt.anchorMax;
                rt.offsetMin = sourceRt.offsetMin + new Vector2(8f, 8f);
                rt.offsetMax = sourceRt.offsetMax - new Vector2(8f, 8f);
            }
            else
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(8f, 8f);
                rt.offsetMax = new Vector2(-8f, -8f);
            }

            _fallbackLabel = go.AddComponent<TextMeshProUGUI>();
            _fallbackLabel.alignment = TextAlignmentOptions.Center;
            _fallbackLabel.enableAutoSizing = true;
            _fallbackLabel.fontSizeMin = 16f;
            _fallbackLabel.fontSizeMax = 28f;
            _fallbackLabel.fontSize = 28f;
            _fallbackLabel.fontStyle = FontStyles.Bold;
            _fallbackLabel.color = Color.white;
            _fallbackLabel.raycastTarget = false;
            _fallbackLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _fallbackLabel.overflowMode = TextOverflowModes.Ellipsis;
        }

        private static string ShortSkillLabel(SkillData data)
        {
            string source = string.IsNullOrWhiteSpace(data.SkillName)
                ? data.Category.ToString()
                : data.SkillName;

            var chars = new char[2];
            int count = 0;
            for (int i = 0; i < source.Length && count < 2; i++)
            {
                if (char.IsWhiteSpace(source[i])) continue;
                chars[count++] = char.ToUpperInvariant(source[i]);
            }

            if (count > 0)
                return new string(chars, 0, count);

            string category = data.Category.ToString();
            return category.Length > 0 ? category[0].ToString().ToUpperInvariant() : string.Empty;
        }

        private static Color CategoryColor(SkillCategory category) => category switch
        {
            SkillCategory.Attack  => new Color(0.62f, 0.16f, 0.14f, 1f),
            SkillCategory.Defense => new Color(0.16f, 0.34f, 0.62f, 1f),
            SkillCategory.Heal    => new Color(0.14f, 0.48f, 0.28f, 1f),
            SkillCategory.Debuff  => new Color(0.42f, 0.18f, 0.52f, 1f),
            SkillCategory.Buff    => new Color(0.55f, 0.38f, 0.10f, 1f),
            _                     => new Color(0.28f, 0.28f, 0.34f, 1f),
        };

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

        private void ConfigureLayout()
        {
            var rect = GetComponent<RectTransform>();
            if (rect != null && (rect.sizeDelta.x < CardWidth || rect.sizeDelta.y < CardHeight))
                rect.sizeDelta = new Vector2(Mathf.Max(rect.sizeDelta.x, CardWidth), Mathf.Max(rect.sizeDelta.y, CardHeight));

            var layout = GetComponent<LayoutElement>();
            if (layout == null) layout = gameObject.AddComponent<LayoutElement>();
            layout.minWidth = Mathf.Max(layout.minWidth, CardWidth);
            layout.preferredWidth = Mathf.Max(layout.preferredWidth, CardWidth);
            layout.minHeight = Mathf.Max(layout.minHeight, CardHeight);
            layout.preferredHeight = Mathf.Max(layout.preferredHeight, CardHeight);
            layout.flexibleWidth = 0f;
            layout.flexibleHeight = 0f;

            ConfigureButtonTarget();
            ConfigureCostLabel();
            ConfigureDimOverlay();
        }

        private void ConfigureButtonTarget()
        {
            if (_button == null) return;

            var rect = _button.GetComponent<RectTransform>();
            if (rect != null && (rect.sizeDelta.x < TouchTargetSize || rect.sizeDelta.y < TouchTargetSize))
                rect.sizeDelta = new Vector2(Mathf.Max(rect.sizeDelta.x, TouchTargetSize), Mathf.Max(rect.sizeDelta.y, TouchTargetSize));

            var layout = _button.GetComponent<LayoutElement>();
            if (layout == null) layout = _button.gameObject.AddComponent<LayoutElement>();
            layout.minWidth = Mathf.Max(layout.minWidth, TouchTargetSize);
            layout.minHeight = Mathf.Max(layout.minHeight, TouchTargetSize);
        }

        private void ConfigureCostLabel()
        {
            if (_costText == null) return;
            _costText.textWrappingMode = TextWrappingModes.NoWrap;
            _costText.overflowMode = TextOverflowModes.Ellipsis;
            _costText.fontSize = Mathf.Max(_costText.fontSize, 20f);
            _costText.fontStyle |= FontStyles.Bold;
        }

        private void ConfigureDimOverlay()
        {
            if (_dimOverlay == null) return;
            _dimOverlay.raycastTarget = false;
            _dimOverlay.color = new Color(0f, 0f, 0f, 0.46f);
        }
    }
}
