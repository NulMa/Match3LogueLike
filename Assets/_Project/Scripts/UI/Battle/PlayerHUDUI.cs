using System;
using Match3.Core;
using Match3.Data;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using L = Match3.Core.LocalizationManager;

namespace Match3.UI
{
    public class PlayerHUDUI : MonoBehaviour
    {
        [Header("HP")]
        [SerializeField] private Slider   _hpBar;
        [SerializeField] private TMP_Text _hpText;
        [SerializeField] private TMP_Text _shieldText;

        [Header("Status")]
        [SerializeField] private Transform          _statusRoot;
        [SerializeField] private InfoTooltipUI      _tooltip;
        [SerializeField] private HUDDisplayRegistry _registry;

        private const int StatusEffectCount = (int)StatusEffectType.SkillCostUp + 1;
        private PlayerStatusChangedEvent _lastStatus;
        private readonly StatusEffectProjection[] _eventStatusProjections = new StatusEffectProjection[StatusEffectCount];
        private static Sprite _defaultSprite;
        private const float StatusIconSize = 52f;
        private const float StatusIconSpacing = 6f;

        private void Awake()
        {
            if (_defaultSprite == null)
                _defaultSprite = Sprite.Create(
                    Texture2D.whiteTexture,
                    new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                    new Vector2(0.5f, 0.5f));

            ConfigureLayout();
            TextMeshProStyleUtility.ApplyDefaultFontToChildren(transform);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Subscribe<PlayerHpChangedEvent>(OnHpChanged);
            EventBus.Subscribe<PlayerStatusChangedEvent>(OnStatusChanged);
            EventBus.Subscribe<StatusEffectEvent>(OnStatusEffect);
            EventBus.Subscribe<TurnEndedEvent>(OnTurnEnded);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Unsubscribe<PlayerHpChangedEvent>(OnHpChanged);
            EventBus.Unsubscribe<PlayerStatusChangedEvent>(OnStatusChanged);
            EventBus.Unsubscribe<StatusEffectEvent>(OnStatusEffect);
            EventBus.Unsubscribe<TurnEndedEvent>(OnTurnEnded);
        }

        private void OnCombatStarted(CombatStartedEvent evt)
        {
            _hpBar.maxValue = evt.PlayerMaxHp;
            _lastStatus = default;
            ClearEventStatusProjections();
            Refresh(evt.PlayerCurrentHp, evt.PlayerMaxHp, evt.PlayerShield);
            RebuildStatusIcons();
        }

        private void OnHpChanged(PlayerHpChangedEvent evt)
            => Refresh(evt.CurrentHp, evt.MaxHp, evt.Shield);

        private void OnStatusChanged(PlayerStatusChangedEvent evt)
        {
            _lastStatus = evt;
            ClearAuthoritativeEventStatusProjections();
            RebuildStatusIcons();
        }

        private void OnStatusEffect(StatusEffectEvent evt)
        {
            if (!evt.IsToPlayer || evt.Stacks <= 0) return;

            int index = (int)evt.Type;
            if (index < 0 || index >= _eventStatusProjections.Length) return;

            int count = _eventStatusProjections[index].Active
                ? Mathf.Max(_eventStatusProjections[index].Count, evt.Stacks)
                : evt.Stacks;

            _eventStatusProjections[index] = new StatusEffectProjection
            {
                Active = true,
                Type   = evt.Type,
                Count  = count,
            };

            RebuildStatusIcons();
        }

        private void OnTurnEnded(TurnEndedEvent _)
        {
            bool changed = TickEventStatusProjection(StatusEffectType.ColorSeal);
            changed = ClearEventStatusProjectionIfActive(StatusEffectType.ColorFlood) || changed;
            if (changed)
                RebuildStatusIcons();
        }

        private void Refresh(int current, int max, int shield)
        {
            if (_hpBar != null)
            {
                _hpBar.maxValue = max;
                _hpBar.value = current;
            }

            if (_hpText != null)
            {
                if (shield > 0)
                    _hpText.SetText("{0}/{1}  <color=#6FD5FF>[{2}]</color>", current, max, shield);
                else
                    _hpText.SetText("{0}/{1}", current, max);
                _hpText.ForceMeshUpdate(true, true);
            }

            if (_shieldText != null)
            {
                _shieldText.text = string.Empty;
                _shieldText.gameObject.SetActive(false);
            }
        }

        // Player status icon row.

        private void RebuildStatusIcons()
        {
            if (_statusRoot == null) return;

            if (_tooltip != null) _tooltip.Hide();

            for (int i = _statusRoot.childCount - 1; i >= 0; i--)
                Destroy(_statusRoot.GetChild(i).gameObject);

            var s = _lastStatus;

            if (s.PoisonStacks > 0)
                ShowDebuff(StatusEffectType.Poison, s.PoisonStacks,
                    bodyKey => L.Get(bodyKey, s.PoisonStacks, s.PoisonDmgPerStack));

            if (s.WeaknessPercent > 0 && s.WeaknessDuration > 0)
                ShowDebuff(StatusEffectType.Weakness, s.WeaknessDuration,
                    bodyKey => L.Get(bodyKey, s.WeaknessPercent, s.WeaknessDuration));

            if (s.SkillCostBonus > 0 && s.SkillCostDuration > 0)
                ShowDebuff(StatusEffectType.SkillCostUp, s.SkillCostDuration,
                    bodyKey => L.Get(bodyKey, s.SkillCostBonus, s.SkillCostDuration));

            ShowEventStatusProjections(s);
        }

        private void ShowDebuff(StatusEffectType type, int count, Func<string, string> bodyFormatter)
        {
            var data     = _registry != null ? _registry.Get(type) : null;
            var icon     = data != null && data.Icon != null ? data.Icon : _defaultSprite;
            var titleKey = data != null && !string.IsNullOrEmpty(data.TitleKey) ? data.TitleKey : DefaultTitleKey(type);
            var bodyKey  = data != null && !string.IsNullOrEmpty(data.BodyKey)  ? data.BodyKey  : DefaultBodyKey(type);

            CreateDebuffIcon(type.ToString(), type, icon, count,
                () =>
                {
                    if (_tooltip != null)
                        _tooltip.Show(L.Get(titleKey), bodyFormatter(bodyKey));
                });
        }

        private void ShowEventStatusProjections(PlayerStatusChangedEvent status)
        {
            for (int i = 0; i < _eventStatusProjections.Length; i++)
            {
                var projection = _eventStatusProjections[i];
                if (!projection.Active) continue;
                if (IsRepresentedByAuthoritativeStatus(projection.Type, status)) continue;

                ShowDebuff(projection.Type, projection.Count,
                    bodyKey => FormatProjectedStatusBody(projection.Type, bodyKey, projection.Count));
            }
        }

        private static bool IsRepresentedByAuthoritativeStatus(StatusEffectType type, PlayerStatusChangedEvent status) => type switch
        {
            StatusEffectType.Poison      => status.PoisonStacks > 0,
            StatusEffectType.Weakness    => status.WeaknessDuration > 0,
            StatusEffectType.SkillCostUp => status.SkillCostDuration > 0,
            _                            => false,
        };

        private static string FormatProjectedStatusBody(StatusEffectType type, string bodyKey, int count) => type switch
        {
            StatusEffectType.Burn       => L.Get(bodyKey, count),
            StatusEffectType.ColorSeal  => L.Get(bodyKey),
            StatusEffectType.ColorFlood => L.Get(bodyKey),
            _                           => L.Get("status.unknown.body"),
        };

        private void ClearAuthoritativeEventStatusProjections()
        {
            ClearEventStatusProjection(StatusEffectType.Poison);
            ClearEventStatusProjection(StatusEffectType.Weakness);
            ClearEventStatusProjection(StatusEffectType.SkillCostUp);
        }

        private void ClearEventStatusProjections()
        {
            for (int i = 0; i < _eventStatusProjections.Length; i++)
                _eventStatusProjections[i] = default;
        }

        private void ClearEventStatusProjection(StatusEffectType type)
        {
            int index = (int)type;
            if (index < 0 || index >= _eventStatusProjections.Length) return;
            _eventStatusProjections[index] = default;
        }

        private bool ClearEventStatusProjectionIfActive(StatusEffectType type)
        {
            int index = (int)type;
            if (index < 0 || index >= _eventStatusProjections.Length) return false;
            if (!_eventStatusProjections[index].Active) return false;
            _eventStatusProjections[index] = default;
            return true;
        }

        private bool TickEventStatusProjection(StatusEffectType type)
        {
            int index = (int)type;
            if (index < 0 || index >= _eventStatusProjections.Length) return false;
            var projection = _eventStatusProjections[index];
            if (!projection.Active) return false;

            projection.Count--;
            _eventStatusProjections[index] = projection.Count > 0 ? projection : default;
            return true;
        }

        private void CreateDebuffIcon(string name, StatusEffectType type, Sprite icon, int count, Action onEnter)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_statusRoot, false);
            var rt  = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(StatusIconSize, StatusIconSize);
            var le  = go.AddComponent<LayoutElement>();
            le.minWidth = StatusIconSize;
            le.minHeight = StatusIconSize;
            le.preferredWidth  = StatusIconSize;
            le.preferredHeight = StatusIconSize;

            var bg = go.AddComponent<Image>();
            bg.color = StatusColor(type);

            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(go.transform, false);
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = new Vector2(0.12f, 0.12f);
            iconRt.anchorMax = new Vector2(0.88f, 0.88f);
            iconRt.offsetMin = iconRt.offsetMax = Vector2.zero;
            var img = iconGo.AddComponent<Image>();
            img.sprite         = icon;
            img.preserveAspect = true;
            img.raycastTarget  = false;

            if (icon == _defaultSprite)
                MakeLabel(iconGo.transform, "FallbackLabel", ShortLabel(type), 22, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);

            if (count > 1)
            {
                var badge = new GameObject("CountBadge");
                badge.transform.SetParent(go.transform, false);
                var badgeRt = badge.AddComponent<RectTransform>();
                badgeRt.anchorMin = new Vector2(0.52f, 0f);
                badgeRt.anchorMax = new Vector2(1f, 0.48f);
                badgeRt.offsetMin = badgeRt.offsetMax = Vector2.zero;
                var badgeImage = badge.AddComponent<Image>();
                badgeImage.color = new Color(0f, 0f, 0f, 0.72f);
                badgeImage.raycastTarget = false;

                var tmp = MakeLabel(badge.transform, "Count", count.ToString(), 16,
                                    TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
                tmp.fontStyle = FontStyles.Bold;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.overflowMode = TextOverflowModes.Truncate;
            }

            var trigger = go.AddComponent<EventTrigger>();
            var enter   = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ =>
            {
                if (onEnter != null)
                    onEnter.Invoke();
            });
            trigger.triggers.Add(enter);
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(_ =>
            {
                if (onEnter != null)
                    onEnter.Invoke();
            });
            trigger.triggers.Add(click);
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ =>
            {
                if (_tooltip != null) _tooltip.Hide();
            });
            trigger.triggers.Add(exit);
        }

        private static TextMeshProUGUI MakeLabel(Transform parent, string name, string text, int fontSize,
                                                 TextAlignmentOptions alignment, Vector2 anchorMin, Vector2 anchorMax)
        {
            var label = new GameObject(name);
            label.transform.SetParent(parent, false);
            var rt = label.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            var tmp = label.AddComponent<TextMeshProUGUI>();
            tmp.text          = text;
            tmp.fontSize      = fontSize;
            tmp.alignment     = alignment;
            tmp.color         = Color.white;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Truncate;
            TextMeshProStyleUtility.ApplyDefaultFont(tmp);
            return tmp;
        }

        private void ConfigureLayout()
        {
            ConfigureValueLabel(_hpText);
            ConfigureValueLabel(_shieldText);
            AlignLabelToBar(_hpText, _hpBar, 0f, 100f);
            if (_shieldText != null)
                _shieldText.gameObject.SetActive(false);

            if (_statusRoot != null)
            {
                var layout = _statusRoot.GetComponent<HorizontalLayoutGroup>();
                if (layout == null) layout = _statusRoot.gameObject.AddComponent<HorizontalLayoutGroup>();
                layout.spacing = StatusIconSpacing;
                layout.childAlignment = TextAnchor.MiddleLeft;
                layout.childControlWidth = false;
                layout.childControlHeight = false;
                layout.childForceExpandWidth = false;
                layout.childForceExpandHeight = false;
            }
        }

        private static void ConfigureValueLabel(TMP_Text text)
        {
            if (text == null) return;
            TextMeshProStyleUtility.ApplyDefaultFont(text, true);
            text.enabled = true;
            text.color = Color.white;
            text.alpha = 1f;
            text.fontStyle |= FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.richText = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Truncate;
            text.transform.SetAsLastSibling();
        }

        private static void AlignLabelToBar(TMP_Text text, Slider bar, float yOffset, float height)
        {
            if (text == null || bar == null) return;

            var barRect = bar.GetComponent<RectTransform>();
            var textRect = text.rectTransform;
            if (barRect == null || textRect == null) return;

            textRect.anchorMin = barRect.anchorMin;
            textRect.anchorMax = barRect.anchorMax;
            textRect.pivot = barRect.pivot;
            textRect.anchoredPosition = barRect.anchoredPosition + new Vector2(0f, yOffset);
            textRect.sizeDelta = new Vector2(barRect.sizeDelta.x, height);
            text.transform.SetAsLastSibling();
        }

        private static string DefaultTitleKey(StatusEffectType type) => type switch
        {
            StatusEffectType.Poison      => "status.poison.title",
            StatusEffectType.Bleed       => "status.bleed.title",
            StatusEffectType.Burn        => "status.burn.title",
            StatusEffectType.Weakness    => "status.weakness.title",
            StatusEffectType.ColorSeal   => "status.color_seal.title",
            StatusEffectType.ColorFlood  => "status.color_flood.title",
            StatusEffectType.SkillCostUp => "status.skill_cost_up.title",
            _                            => "status.unknown.title",
        };

        private static string DefaultBodyKey(StatusEffectType type) => type switch
        {
            StatusEffectType.Poison      => "status.poison.body",
            StatusEffectType.Bleed       => "status.bleed.body",
            StatusEffectType.Burn        => "status.burn.body",
            StatusEffectType.Weakness    => "status.weakness.body",
            StatusEffectType.ColorSeal   => "status.color_seal.body",
            StatusEffectType.ColorFlood  => "status.color_flood.body",
            StatusEffectType.SkillCostUp => "status.skill_cost_up.body",
            _                            => "status.unknown.body",
        };

        private static string ShortLabel(StatusEffectType type) => type switch
        {
            StatusEffectType.Poison      => L.Get("status.short.poison"),
            StatusEffectType.Bleed       => L.Get("status.short.bleed"),
            StatusEffectType.Burn        => L.Get("status.short.burn"),
            StatusEffectType.Weakness    => L.Get("status.short.weakness"),
            StatusEffectType.ColorSeal   => L.Get("status.short.color_seal"),
            StatusEffectType.ColorFlood  => L.Get("status.short.color_flood"),
            StatusEffectType.SkillCostUp => L.Get("status.short.skill_cost_up"),
            _                            => L.Get("status.short.unknown"),
        };

        private static Color StatusColor(StatusEffectType type) => type switch
        {
            StatusEffectType.Poison      => new Color(0.45f, 0.2f, 0.72f, 1f),
            StatusEffectType.Bleed       => new Color(0.62f, 0.08f, 0.12f, 1f),
            StatusEffectType.Burn        => new Color(0.78f, 0.26f, 0.08f, 1f),
            StatusEffectType.Weakness    => new Color(0.75f, 0.34f, 0.16f, 1f),
            StatusEffectType.ColorSeal   => new Color(0.24f, 0.34f, 0.46f, 1f),
            StatusEffectType.ColorFlood  => new Color(0.12f, 0.48f, 0.52f, 1f),
            StatusEffectType.SkillCostUp => new Color(0.18f, 0.42f, 0.72f, 1f),
            _                            => new Color(0.22f, 0.24f, 0.3f, 1f),
        };

        private struct StatusEffectProjection
        {
            public bool             Active;
            public StatusEffectType Type;
            public int              Count;
        }
    }
}
