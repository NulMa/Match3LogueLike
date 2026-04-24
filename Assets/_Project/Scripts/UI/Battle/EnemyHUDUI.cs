using System;
using Match3.Core;
using Match3.Data;
using TMPro;
using L = Match3.Core.LocalizationManager;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Match3.UI
{
    // 적 HUD: HP바 + 다음 행동 아이콘(1~2개) + 특성·상태이상 아이콘
    public class EnemyHUDUI : MonoBehaviour
    {
        [Header("HP")]
        [SerializeField] private Slider   _hpBar;
        [SerializeField] private TMP_Text _hpText;
        [SerializeField] private TMP_Text _nameText;

        [Header("인텐트")]
        [SerializeField] private Transform    _intentIconsRoot;
        [SerializeField] private TMP_Text     _intentValueText;
        [SerializeField] private InfoTooltipUI _tooltip;

        [Header("특성 & 상태이상 (같은 줄)")]
        [SerializeField] private Transform        _traitsRoot;
        [SerializeField] private HUDDisplayRegistry _registry;

        private EnemySpecialBehavior _currentTraits;
        private static Sprite _defaultSprite;

        private void Awake()
        {
            if (_defaultSprite == null)
                _defaultSprite = Sprite.Create(
                    Texture2D.whiteTexture,
                    new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                    new Vector2(0.5f, 0.5f));
        }

        // ── 이벤트 구독 ───────────────────────────────────────────────────

        private void OnEnable()
        {
            EventBus.Subscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Subscribe<EnemyHpChangedEvent>(OnHpChanged);
            EventBus.Subscribe<EnemyCountdownChangedEvent>(OnNextAction);
            EventBus.Subscribe<EnemyStatusChangedEvent>(OnStatusChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Unsubscribe<EnemyHpChangedEvent>(OnHpChanged);
            EventBus.Unsubscribe<EnemyCountdownChangedEvent>(OnNextAction);
            EventBus.Unsubscribe<EnemyStatusChangedEvent>(OnStatusChanged);
        }

        // ── 이벤트 핸들러 ─────────────────────────────────────────────────

        private void OnCombatStarted(CombatStartedEvent evt)
        {
            _hpBar.maxValue = evt.EnemyMaxHp;
            RefreshHp(evt.EnemyCurrentHp, evt.EnemyMaxHp);
            if (_nameText != null) _nameText.text = evt.EnemyName;
            _currentTraits = evt.EnemyTraits;
        }

        private void OnHpChanged(EnemyHpChangedEvent evt)
            => RefreshHp(evt.CurrentHp, evt.MaxHp);

        private void OnNextAction(EnemyCountdownChangedEvent evt)
            => BuildIntentIcons(evt.Actions, evt.DisplayAttackValue);

        private void OnStatusChanged(EnemyStatusChangedEvent evt)
            => RebuildIconRow(evt.ActiveEffects);

        // ── HP ────────────────────────────────────────────────────────────

        private void RefreshHp(int current, int max)
        {
            _hpBar.value = current;
            if (_hpText != null) _hpText.text = $"{current}/{max}";
        }

        // ── 인텐트 아이콘 빌드 ───────────────────────────────────────────

        private void BuildIntentIcons(EnemyActionData[] actions, int displayAttackValue = 0)
        {
            if (_intentIconsRoot == null) return;

            for (int i = _intentIconsRoot.childCount - 1; i >= 0; i--)
                Destroy(_intentIconsRoot.GetChild(i).gameObject);

            if (_intentValueText != null) _intentValueText.text = string.Empty;
            if (actions == null || actions.Length == 0) return;

            foreach (var action in actions)
            {
                if (action == null) continue;
                var go  = new GameObject(action.ActionType.ToString());
                go.transform.SetParent(_intentIconsRoot, false);
                var rt  = go.AddComponent<RectTransform>();
                rt.sizeDelta = new Vector2(40f, 40f);
                var img = go.AddComponent<Image>();
                img.sprite         = action.ActionIcon != null ? action.ActionIcon : _defaultSprite;
                img.preserveAspect = true;

                string title = ActionTitle(action.ActionType);
                string body  = ActionBody(action.ActionType, action.Value, action.SecondaryValue);
                RegisterHoverTrigger(go, () => _tooltip?.Show(title, body));
            }

            if (_intentValueText != null && displayAttackValue > 0)
                _intentValueText.text = displayAttackValue.ToString();
        }

        // ── 특성 + 상태이상 통합 아이콘 줄 ─────────────────────────────────

        private void RebuildIconRow(StatusEffect[] effects)
        {
            if (_traitsRoot == null) return;

            for (int i = _traitsRoot.childCount - 1; i >= 0; i--)
                Destroy(_traitsRoot.GetChild(i).gameObject);

            // 고유 특성 아이콘 (registry 순서대로)
            if (_registry?.Traits != null && _currentTraits != EnemySpecialBehavior.None)
            {
                foreach (var data in _registry.Traits)
                {
                    if (data == null || !_currentTraits.HasFlag(data.Flag)) continue;
                    var d = data;
                    CreateStatusIcon(_traitsRoot, data.Flag.ToString(), data.Icon, 0,
                        () => _tooltip?.Show(L.Get(d.TitleKey), L.Get(d.BodyKey)));
                }
            }

            // 상태이상 아이콘 (동적, 스택/지속 수치 표시)
            if (effects != null && _registry != null)
            {
                foreach (var effect in effects)
                {
                    if (effect.IsExpired) continue;
                    var data = _registry.Get(effect.Type);
                    if (data == null) continue;
                    int count = effect.Type == StatusEffectType.Weakness ? effect.Duration : effect.Stacks;
                    var captured = effect;
                    var d = data;
                    CreateStatusIcon(_traitsRoot, effect.Type.ToString(), data.Icon, count,
                        () => _tooltip?.Show(L.Get(d.TitleKey), FormatStatusBody(d.BodyKey, captured)));
                }
            }
        }

        private static string FormatStatusBody(string bodyKey, StatusEffect effect) => effect.Type switch
        {
            StatusEffectType.Poison    => L.Get(bodyKey, effect.Stacks, effect.Value),
            StatusEffectType.Bleed     => L.Get(bodyKey, effect.Stacks, effect.Value),
            StatusEffectType.Burn      => L.Get(bodyKey, effect.Stacks),
            StatusEffectType.Weakness  => L.Get(bodyKey, effect.Value,  effect.Duration),
            _                          => L.Get(bodyKey),
        };

        private void CreateStatusIcon(Transform parent, string name, Sprite icon, int count, Action onEnter)
        {
            var go  = new GameObject(name);
            go.transform.SetParent(parent, false);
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
                var label    = new GameObject("Count");
                label.transform.SetParent(go.transform, false);
                var lrt      = label.AddComponent<RectTransform>();
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = lrt.offsetMax = Vector2.zero;
                var tmp      = label.AddComponent<TextMeshProUGUI>();
                tmp.text           = count.ToString();
                tmp.fontSize       = 16;
                tmp.alignment      = TextAlignmentOptions.BottomRight;
                tmp.color          = Color.white;
                tmp.raycastTarget  = false;
            }

            RegisterHoverTrigger(go, onEnter);
        }

        // ── 호버 감지 ────────────────────────────────────────────────────

        private void RegisterHoverTrigger(GameObject target, Action onEnter)
        {
            var trigger = target.GetComponent<EventTrigger>() ?? target.AddComponent<EventTrigger>();
            trigger.triggers.Clear();

            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => onEnter?.Invoke());
            trigger.triggers.Add(enter);

            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => _tooltip?.Hide());
            trigger.triggers.Add(exit);
        }

        // ── 인텐트 텍스트 ────────────────────────────────────────────────

        private static string ActionTitle(EnemyActionType type) => type switch
        {
            EnemyActionType.Attack           => L.Get("enemy.action.attack.title"),
            EnemyActionType.Defense          => L.Get("enemy.action.defense.title"),
            EnemyActionType.Buff             => L.Get("enemy.action.buff.title"),
            EnemyActionType.Debuff           => L.Get("enemy.action.debuff.title"),
            EnemyActionType.HealSelf         => L.Get("enemy.action.heal.title"),
            EnemyActionType.PoisonAttack     => L.Get("enemy.action.poison.title"),
            EnemyActionType.WeakenPlayer     => L.Get("enemy.action.weaken.title"),
            EnemyActionType.IncreaseSkillCost=> L.Get("enemy.action.cost.title"),
            EnemyActionType.ShieldSelf       => L.Get("enemy.action.shield.title"),
            EnemyActionType.SealGemColor     => L.Get("enemy.action.seal.title"),
            EnemyActionType.SpawnCursedTile  => L.Get("enemy.action.spawn.title"),
            EnemyActionType.SpawnRockTile    => L.Get("enemy.action.spawn.title"),
            EnemyActionType.SpawnDecayTile   => L.Get("enemy.action.spawn.title"),
            EnemyActionType.SpawnIceTile     => L.Get("enemy.action.spawn.title"),
            EnemyActionType.WeakenAttack     => L.Get("enemy.action.weaken_attack.title"),
            EnemyActionType.MirrorAttack     => L.Get("enemy.action.mirror.title"),
            EnemyActionType.MirrorDefense    => L.Get("enemy.action.mirror.title"),
            EnemyActionType.DemonKingCombo   => L.Get("enemy.action.combo.title"),
            _                                => L.Get("enemy.action.special.title"),
        };

        private static string ActionBody(EnemyActionType type, int value, int secondary) => type switch
        {
            EnemyActionType.Attack           => L.Get("enemy.action.attack.body",  value),
            EnemyActionType.Defense          => L.Get("enemy.action.defense.body", value),
            EnemyActionType.Buff             => L.Get("enemy.action.buff.body",    secondary),
            EnemyActionType.Debuff           => L.Get("enemy.action.debuff.body"),
            EnemyActionType.HealSelf         => L.Get("enemy.action.heal.body",    value),
            EnemyActionType.PoisonAttack     => L.Get("enemy.action.poison.body",  value, secondary),
            EnemyActionType.WeakenPlayer     => L.Get("enemy.action.weaken.body",  value, secondary),
            EnemyActionType.IncreaseSkillCost=> L.Get("enemy.action.cost.body",    value, secondary),
            EnemyActionType.ShieldSelf       => L.Get("enemy.action.shield.body",  value),
            EnemyActionType.SealGemColor     => L.Get("enemy.action.seal.body"),
            EnemyActionType.SpawnCursedTile  => L.Get("enemy.action.spawn.body"),
            EnemyActionType.SpawnRockTile    => L.Get("enemy.action.spawn.body"),
            EnemyActionType.SpawnDecayTile   => L.Get("enemy.action.spawn.body"),
            EnemyActionType.SpawnIceTile     => L.Get("enemy.action.spawn.body"),
            EnemyActionType.WeakenAttack     => L.Get("enemy.action.weaken_attack.body", value, secondary),
            EnemyActionType.MirrorAttack     => L.Get("enemy.action.mirror.body"),
            EnemyActionType.MirrorDefense    => L.Get("enemy.action.mirror.body"),
            EnemyActionType.DemonKingCombo   => L.Get("enemy.action.combo.body",   value, secondary),
            _                                => L.Get("enemy.action.special.body"),
        };
    }
}
