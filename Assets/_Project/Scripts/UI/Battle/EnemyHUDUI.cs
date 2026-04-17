using System;
using Match3.Core;
using Match3.Data;
using TMPro;
using L = Match3.Core.LocalizationManager;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

namespace Match3.UI
{
    // 적 HUD: HP바 + 다음 행동 아이콘(1~2개) + 특성 아이콘들
    // 아이콘 호버 → InfoTooltipUI 팝업
    public class EnemyHUDUI : MonoBehaviour
    {
        [Header("HP")]
        [SerializeField] private Slider   _hpBar;
        [SerializeField] private TMP_Text _hpText;
        [SerializeField] private TMP_Text _nameText;

        [Header("인텐트")]
        [SerializeField] private Transform    _intentIconsRoot; // HorizontalLayoutGroup — 아이콘 동적 생성
        [SerializeField] private TMP_Text     _intentValueText; // 공격 수치만 표시
        [SerializeField] private InfoTooltipUI _tooltip;

        [Header("특성 & 상태이상 (같은 줄)")]
        [SerializeField] private Transform             _traitsRoot;          // HorizontalLayoutGroup — 특성+상태이상 통합
        [SerializeField] private TraitIconEntry[]      _traitIconMap;        // Inspector: 특성 플래그 → 스프라이트
        [SerializeField] private StatusEffectIconEntry[] _statusEffectIconMap; // Inspector: 상태이상 타입 → 스프라이트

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

        [Serializable]
        public struct TraitIconEntry
        {
            public EnemySpecialBehavior Flag;
            public Sprite               Icon;
        }

        [Serializable]
        public struct StatusEffectIconEntry
        {
            public StatusEffectType Type;
            public Sprite           Icon;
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
        {
            BuildIntentIcons(evt.Actions, evt.DisplayAttackValue);
        }

        private void OnStatusChanged(EnemyStatusChangedEvent evt)
        {
            RebuildIconRow(evt.ActiveEffects);
        }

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

            // 주 행동이 공격이면 약화 적용된 수치 표시
            if (_intentValueText != null && displayAttackValue > 0)
                _intentValueText.text = displayAttackValue.ToString();
        }

        // ── 특성 + 상태이상 통합 아이콘 줄 ─────────────────────────────────

        private void RebuildIconRow(StatusEffect[] effects)
        {
            if (_traitsRoot == null) return;

            for (int i = _traitsRoot.childCount - 1; i >= 0; i--)
                Destroy(_traitsRoot.GetChild(i).gameObject);

            // 고유 특성 아이콘 (정적)
            if (_traitIconMap != null && _currentTraits != EnemySpecialBehavior.None)
            {
                foreach (var entry in _traitIconMap)
                {
                    if (!_currentTraits.HasFlag(entry.Flag)) continue;
                    var flag = entry.Flag;
                    CreateStatusIcon(_traitsRoot, flag.ToString(), entry.Icon, 0,
                        () => _tooltip?.Show(TraitTitle(flag), TraitBody(flag)));
                }
            }

            // 상태이상 아이콘 (동적, 스택/지속 수치 표시)
            if (effects != null && _statusEffectIconMap != null)
            {
                foreach (var effect in effects)
                {
                    if (effect.IsExpired) continue;
                    Sprite icon = FindStatusIcon(effect.Type);
                    int count = effect.Type == StatusEffectType.Weakness ? effect.Duration : effect.Stacks;
                    var type = effect.Type;
                    var captured = effect;
                    CreateStatusIcon(_traitsRoot, type.ToString(), icon, count,
                        () => _tooltip?.Show(StatusEffectTitle(type), StatusEffectBody(captured)));
                }
            }
        }

        private Sprite FindStatusIcon(StatusEffectType type)
        {
            if (_statusEffectIconMap == null) return _defaultSprite;
            foreach (var e in _statusEffectIconMap)
                if (e.Type == type) return e.Icon != null ? e.Icon : _defaultSprite;
            return _defaultSprite;
        }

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
                tmp.text      = count.ToString();
                tmp.fontSize  = 16;
                tmp.alignment = TextAlignmentOptions.BottomRight;
                tmp.color     = Color.white;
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

        // ── 텍스트 빌드 ──────────────────────────────────────────────────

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
            EnemyActionType.HealSelf         => L.Get("enemy.action.heal.body",    value),
            EnemyActionType.PoisonAttack     => L.Get("enemy.action.poison.body",  value, secondary),
            EnemyActionType.WeakenPlayer     => L.Get("enemy.action.weaken.body",  value, secondary),
            EnemyActionType.IncreaseSkillCost=> L.Get("enemy.action.cost.body",    value, secondary),
            EnemyActionType.ShieldSelf       => L.Get("enemy.action.shield.body",  value),
            EnemyActionType.WeakenAttack     => L.Get("enemy.action.weaken_attack.body", value, secondary),
            EnemyActionType.DemonKingCombo   => L.Get("enemy.action.combo.body",   value, secondary),
            _                                => L.Get("enemy.action.special.body"),
        };

        private static string TraitTitle(EnemySpecialBehavior flag) => flag switch
        {
            EnemySpecialBehavior.HealHalfDamageTaken      => L.Get("enemy.trait.heal_half.title"),
            EnemySpecialBehavior.ReviveOnce               => L.Get("enemy.trait.revive.title"),
            EnemySpecialBehavior.SelfHealUnblockedDmg     => L.Get("enemy.trait.lifesteal.title"),
            EnemySpecialBehavior.HealWithPlayerHeal       => L.Get("enemy.trait.mirror_heal.title"),
            EnemySpecialBehavior.BonusDmgVsShield         => L.Get("enemy.trait.shield_breaker.title"),
            EnemySpecialBehavior.ShieldAbsorb             => L.Get("enemy.trait.shield_absorb.title"),
            EnemySpecialBehavior.FleeAtThreshold          => L.Get("enemy.trait.flee.title"),
            EnemySpecialBehavior.SpawnTilesAtHalfHp       => L.Get("enemy.trait.spawn_tiles.title"),
            EnemySpecialBehavior.PierceShield             => L.Get("enemy.trait.pierce.title"),
            EnemySpecialBehavior.EscalatingAttacks        => L.Get("enemy.trait.escalate.title"),
            EnemySpecialBehavior.PoisonReflectOnHit       => L.Get("enemy.trait.poison_reflect.title"),
            EnemySpecialBehavior.ReduceSkillGaugeOnAttack => L.Get("enemy.trait.gauge_drain.title"),
            EnemySpecialBehavior.IceOuterOnEnter          => L.Get("enemy.trait.ice_board.title"),
            EnemySpecialBehavior.BossShieldPhase          => L.Get("enemy.trait.boss_shield.title"),
            _                                             => L.Get("enemy.trait.unknown.title"),
        };

        private static string TraitBody(EnemySpecialBehavior flag) => flag switch
        {
            EnemySpecialBehavior.HealHalfDamageTaken      => L.Get("enemy.trait.heal_half.body"),
            EnemySpecialBehavior.ReviveOnce               => L.Get("enemy.trait.revive.body"),
            EnemySpecialBehavior.SelfHealUnblockedDmg     => L.Get("enemy.trait.lifesteal.body"),
            EnemySpecialBehavior.HealWithPlayerHeal       => L.Get("enemy.trait.mirror_heal.body"),
            EnemySpecialBehavior.BonusDmgVsShield         => L.Get("enemy.trait.shield_breaker.body"),
            EnemySpecialBehavior.ShieldAbsorb             => L.Get("enemy.trait.shield_absorb.body"),
            EnemySpecialBehavior.FleeAtThreshold          => L.Get("enemy.trait.flee.body"),
            EnemySpecialBehavior.SpawnTilesAtHalfHp       => L.Get("enemy.trait.spawn_tiles.body"),
            EnemySpecialBehavior.PierceShield             => L.Get("enemy.trait.pierce.body"),
            EnemySpecialBehavior.EscalatingAttacks        => L.Get("enemy.trait.escalate.body"),
            EnemySpecialBehavior.PoisonReflectOnHit       => L.Get("enemy.trait.poison_reflect.body"),
            EnemySpecialBehavior.ReduceSkillGaugeOnAttack => L.Get("enemy.trait.gauge_drain.body"),
            EnemySpecialBehavior.IceOuterOnEnter          => L.Get("enemy.trait.ice_board.body"),
            EnemySpecialBehavior.BossShieldPhase          => L.Get("enemy.trait.boss_shield.body"),
            _                                             => string.Empty,
        };

        private static string StatusEffectTitle(StatusEffectType type) => type switch
        {
            StatusEffectType.Poison    => L.Get("status.poison.title"),
            StatusEffectType.Bleed     => L.Get("status.bleed.title"),
            StatusEffectType.Burn      => L.Get("status.burn.title"),
            StatusEffectType.Weakness  => L.Get("status.weakness.title"),
            StatusEffectType.ColorSeal => L.Get("status.color_seal.title"),
            StatusEffectType.ColorFlood=> L.Get("status.color_flood.title"),
            _                          => L.Get("status.unknown.title"),
        };

        private static string StatusEffectBody(StatusEffect effect) => effect.Type switch
        {
            StatusEffectType.Poison    => L.Get("status.poison.body",    effect.Stacks, effect.Value),
            StatusEffectType.Bleed     => L.Get("status.bleed.body",     effect.Stacks, effect.Value),
            StatusEffectType.Burn      => L.Get("status.burn.body",      effect.Stacks),
            StatusEffectType.Weakness  => L.Get("status.weakness.body",  effect.Value,  effect.Duration),
            StatusEffectType.ColorSeal => L.Get("status.color_seal.body"),
            StatusEffectType.ColorFlood=> L.Get("status.color_flood.body"),
            _                          => string.Empty,
        };
    }
}
