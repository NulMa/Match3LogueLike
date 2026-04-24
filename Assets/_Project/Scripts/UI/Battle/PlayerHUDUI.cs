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
            var data = _registry?.Get(type);
            if (data == null) return;

            var d = data;
            CreateDebuffIcon(type.ToString(), data.Icon, count,
                () => _tooltip?.Show(L.Get(d.TitleKey), bodyFormatter(d.BodyKey)));
        }

        private void CreateDebuffIcon(string name, Sprite icon, int count, Action onEnter)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_statusRoot, false);
            var rt  = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(40f, 40f);
            var le  = go.AddComponent<LayoutElement>();
            le.preferredWidth  = 40f;
            le.preferredHeight = 40f;
            var img = go.AddComponent<Image>();
            img.sprite         = icon != null ? icon : _defaultSprite;
            img.preserveAspect = true;

            if (count > 1)
            {
                var label = new GameObject("Count");
                label.transform.SetParent(go.transform, false);
                var lrt   = label.AddComponent<RectTransform>();
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = lrt.offsetMax = Vector2.zero;
                var tmp   = label.AddComponent<TextMeshProUGUI>();
                tmp.text          = count.ToString();
                tmp.fontSize      = 16;
                tmp.alignment     = TextAlignmentOptions.BottomRight;
                tmp.color         = Color.white;
                tmp.raycastTarget = false;
            }

            var trigger = go.AddComponent<EventTrigger>();
            var enter   = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => onEnter?.Invoke());
            trigger.triggers.Add(enter);
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => _tooltip?.Hide());
            trigger.triggers.Add(exit);
        }
    }
}
