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

        [Header("상태이상")]
        [SerializeField] private Transform          _statusRoot;
        [SerializeField] private InfoTooltipUI      _tooltip;
        [SerializeField] private HUDDisplayRegistry _registry;

        private PlayerStatusChangedEvent _lastStatus;
        private static Sprite _defaultSprite;
        private const float StatusIconSize = 48f;

        private void Awake()
        {
            if (_defaultSprite == null)
                _defaultSprite = Sprite.Create(
                    Texture2D.whiteTexture,
                    new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                    new Vector2(0.5f, 0.5f));
        }

        private void OnEnable()
        {
            EventBus.Subscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Subscribe<PlayerHpChangedEvent>(OnHpChanged);
            EventBus.Subscribe<PlayerStatusChangedEvent>(OnStatusChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Unsubscribe<PlayerHpChangedEvent>(OnHpChanged);
            EventBus.Unsubscribe<PlayerStatusChangedEvent>(OnStatusChanged);
        }

        private void OnCombatStarted(CombatStartedEvent evt)
        {
            _hpBar.maxValue = evt.PlayerMaxHp;
            Refresh(evt.PlayerCurrentHp, evt.PlayerMaxHp, evt.PlayerShield);
        }

        private void OnHpChanged(PlayerHpChangedEvent evt)
            => Refresh(evt.CurrentHp, evt.MaxHp, evt.Shield);

        private void OnStatusChanged(PlayerStatusChangedEvent evt)
        {
            _lastStatus = evt;
            RebuildStatusIcons();
        }

        private void Refresh(int current, int max, int shield)
        {
            _hpBar.value     = current;
            _hpText.text     = $"{current}/{max}";
            _shieldText.text = shield > 0 ? $"[{shield}]" : string.Empty;
        }

        // ── 상태이상 아이콘 ───────────────────────────────────────────────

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

        private void CreateDebuffIcon(string name, StatusEffectType type, Sprite icon, int count, Action onEnter)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_statusRoot, false);
            var rt  = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(StatusIconSize, StatusIconSize);
            var le  = go.AddComponent<LayoutElement>();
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
            }

            var trigger = go.AddComponent<EventTrigger>();
            var enter   = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => onEnter?.Invoke());
            trigger.triggers.Add(enter);
            var click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(_ => onEnter?.Invoke());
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
            return tmp;
        }

        private static string DefaultTitleKey(StatusEffectType type) => type switch
        {
            StatusEffectType.Poison      => "status.poison.title",
            StatusEffectType.Weakness    => "status.weakness.title",
            StatusEffectType.SkillCostUp => "status.skill_cost_up.title",
            _                            => "status.unknown.title",
        };

        private static string DefaultBodyKey(StatusEffectType type) => type switch
        {
            StatusEffectType.Poison      => "status.poison.body",
            StatusEffectType.Weakness    => "status.weakness.body",
            StatusEffectType.SkillCostUp => "status.skill_cost_up.body",
            _                            => "status.unknown.body",
        };

        private static string ShortLabel(StatusEffectType type) => type switch
        {
            StatusEffectType.Poison      => "P",
            StatusEffectType.Weakness    => "W",
            StatusEffectType.SkillCostUp => "C",
            _                            => "?",
        };

        private static Color StatusColor(StatusEffectType type) => type switch
        {
            StatusEffectType.Poison      => new Color(0.45f, 0.2f, 0.72f, 1f),
            StatusEffectType.Weakness    => new Color(0.75f, 0.34f, 0.16f, 1f),
            StatusEffectType.SkillCostUp => new Color(0.18f, 0.42f, 0.72f, 1f),
            _                            => new Color(0.22f, 0.24f, 0.3f, 1f),
        };
    }
}
