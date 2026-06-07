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
        private TextMeshProUGUI              _fallbackLabel;
        private Color                        _baseButtonColor = Color.white;
        private Image                        _categoryFrame;
        private Image                        _costBadge;

        public void Initialize(SkillInstance skill, System.Action<SkillInstance> onClicked, SkillInfoPopupUI infoPopup, System.Func<int> getRelicCostDelta = null)
        {
            _skill             = skill;
            _onClicked         = onClicked;
            _infoPopup         = infoPopup;
            _getRelicCostDelta = getRelicCostDelta;
            _baseScale         = transform.localScale;
            _buttonImage       = _button != null ? _button.GetComponent<Image>() : null;
            if (_icon == null && _buttonImage != null) _icon = CreateRuntimeIconLayer();
            if (_icon != null) _baseIconColor = _icon.color;
            if (_costText != null)
            {
                TextMeshProStyleUtility.ApplyDefaultFont(_costText, true);
                _baseCostColor = _costText.color;
            }
            if (_buttonImage != null) _baseButtonColor = _buttonImage.color;
            EnsureCategoryFrame();
            EnsureCostBadge();

            ApplyIconVisual(skill.Base);

            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(OnButtonClick);

            // Register hold detection on the button GameObject itself.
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

        // Hold detection.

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
            if (hasResourceSnapshot)
                _costText.SetText("{0}/{1}", have, required);
            else
                _costText.SetText("{0}", required);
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

            if (_categoryFrame != null)
            {
                var frameColor = _categoryFrame.color;
                frameColor.a = usable ? 1f : 0.42f;
                _categoryFrame.color = frameColor;
            }
        }

        private void ApplyIconVisual(SkillData data)
        {
            if (_icon == null || data == null) return;

            EnsureFallbackLabel();
            bool hasIcon = data.Icon != null;
            _icon.sprite = hasIcon ? data.Icon : null;
            _icon.color  = hasIcon ? _baseIconColor : CategoryColor(data.Category);
            ApplyCategoryFrame(data.Category);

            if (_fallbackLabel != null)
            {
                _fallbackLabel.gameObject.SetActive(!hasIcon);
                _fallbackLabel.text = ShortSkillLabel(data);
                _fallbackLabel.transform.SetAsLastSibling();
            }

            _baseIconColor = _icon.color;
        }

        private void EnsureCategoryFrame()
        {
            if (_categoryFrame != null) return;

            var go = new GameObject("CategoryFrame");
            go.transform.SetParent(transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(2f, 2f);
            rt.offsetMax = new Vector2(-2f, -2f);

            _categoryFrame = go.AddComponent<Image>();
            _categoryFrame.sprite = CreateFrameSprite();
            _categoryFrame.type = Image.Type.Sliced;
            _categoryFrame.raycastTarget = false;
            _categoryFrame.color = new Color(0.8f, 0.8f, 0.8f, 0.88f);
            go.transform.SetAsLastSibling();
        }

        private Image CreateRuntimeIconLayer()
        {
            var go = new GameObject("Icon");
            go.transform.SetParent(transform, false);

            var rt = go.AddComponent<RectTransform>();
            var sourceRt = _button != null
                ? _button.GetComponent<RectTransform>()
                : GetComponent<RectTransform>();
            if (sourceRt != null)
            {
                rt.anchorMin = sourceRt.anchorMin;
                rt.anchorMax = sourceRt.anchorMax;
                rt.pivot = sourceRt.pivot;
                rt.anchoredPosition = sourceRt.anchoredPosition;
                rt.sizeDelta = sourceRt.sizeDelta;
            }
            else
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;
            }

            rt.offsetMin += new Vector2(10f, 10f);
            rt.offsetMax -= new Vector2(10f, 10f);

            var image = go.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.color = Color.white;
            return image;
        }

        private void EnsureCostBadge()
        {
            if (_costBadge != null || _costText == null) return;

            var go = new GameObject("CostBadge");
            go.transform.SetParent(transform, false);
            var rt = go.AddComponent<RectTransform>();
            var textRt = _costText.rectTransform;
            rt.anchorMin = textRt.anchorMin;
            rt.anchorMax = textRt.anchorMax;
            rt.pivot = textRt.pivot;
            rt.anchoredPosition = textRt.anchoredPosition;
            rt.sizeDelta = new Vector2(Mathf.Max(42f, textRt.sizeDelta.x + 14f), Mathf.Max(30f, textRt.sizeDelta.y + 8f));

            _costBadge = go.AddComponent<Image>();
            _costBadge.sprite = CreateSolidSprite();
            _costBadge.type = Image.Type.Sliced;
            _costBadge.color = new Color(0.05f, 0.06f, 0.09f, 0.88f);
            _costBadge.raycastTarget = false;

            go.transform.SetSiblingIndex(Mathf.Max(0, _costText.transform.GetSiblingIndex()));
            _costText.transform.SetAsLastSibling();
        }

        private void ApplyCategoryFrame(SkillCategory category)
        {
            if (_categoryFrame == null || _buttonImage == null) return;

            var accent = CategoryAccentColor(category);
            _categoryFrame.color = accent;
            _buttonImage.color = CategoryBackgroundColor(category);
            _baseButtonColor = _buttonImage.color;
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
            _fallbackLabel.fontSizeMin = 18f;
            _fallbackLabel.fontSizeMax = 36f;
            _fallbackLabel.fontSize = 36f;
            _fallbackLabel.fontStyle = FontStyles.Bold;
            _fallbackLabel.color = Color.white;
            TextMeshProStyleUtility.DisableOutline(_fallbackLabel);
            _fallbackLabel.raycastTarget = false;
            _fallbackLabel.textWrappingMode = TextWrappingModes.NoWrap;
            _fallbackLabel.overflowMode = TextOverflowModes.Truncate;
        }

        private static string ShortSkillLabel(SkillData data)
        {
            string source = string.IsNullOrWhiteSpace(data.SkillName)
                ? data.Category.ToString()
                : data.SkillName;

            var chars = new char[3];
            int count = 0;
            for (int i = 0; i < source.Length && count < 3; i++)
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

        private static Color CategoryAccentColor(SkillCategory category) => category switch
        {
            SkillCategory.Attack  => new Color(0.96f, 0.42f, 0.28f, 0.94f),
            SkillCategory.Defense => new Color(0.38f, 0.76f, 1f, 0.94f),
            SkillCategory.Heal    => new Color(0.42f, 0.94f, 0.56f, 0.94f),
            SkillCategory.Debuff  => new Color(0.74f, 0.42f, 1f, 0.94f),
            SkillCategory.Buff    => new Color(1f, 0.78f, 0.26f, 0.94f),
            _                     => new Color(0.68f, 0.70f, 0.78f, 0.9f),
        };

        private static Color CategoryBackgroundColor(SkillCategory category) => category switch
        {
            SkillCategory.Attack  => new Color(0.16f, 0.07f, 0.07f, 0.96f),
            SkillCategory.Defense => new Color(0.06f, 0.10f, 0.16f, 0.96f),
            SkillCategory.Heal    => new Color(0.06f, 0.14f, 0.09f, 0.96f),
            SkillCategory.Debuff  => new Color(0.12f, 0.07f, 0.16f, 0.96f),
            SkillCategory.Buff    => new Color(0.15f, 0.12f, 0.06f, 0.96f),
            _                     => new Color(0.09f, 0.09f, 0.12f, 0.96f),
        };

        private static Sprite _frameSprite;
        private static Sprite _solidSprite;

        private static Sprite CreateFrameSprite()
        {
            if (_frameSprite != null) return _frameSprite;

            const int size = 12;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            var clear = new Color32(0, 0, 0, 0);
            var white = new Color32(255, 255, 255, 255);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool edge = x <= 1 || y <= 1 || x >= size - 2 || y >= size - 2;
                    bool corner = (x <= 1 || x >= size - 2) && (y <= 1 || y >= size - 2);
                    texture.SetPixel(x, y, edge && !corner ? white : clear);
                }
            }
            texture.Apply(false, true);

            _frameSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 12f, 0, SpriteMeshType.FullRect, new Vector4(3f, 3f, 3f, 3f));
            return _frameSprite;
        }

        private static Sprite CreateSolidSprite()
        {
            if (_solidSprite != null) return _solidSprite;

            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            var white = new Color32(255, 255, 255, 255);
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    texture.SetPixel(x, y, white);
            texture.Apply(false, true);

            _solidSprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f, 0, SpriteMeshType.FullRect, new Vector4(1f, 1f, 1f, 1f));
            return _solidSprite;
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
