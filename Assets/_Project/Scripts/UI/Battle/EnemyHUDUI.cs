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

        [Header("Portrait")]
        [SerializeField] private Image _enemyPortrait;

        [Header("인텐트")]
        [SerializeField] private Transform    _intentIconsRoot;
        [SerializeField] private TMP_Text     _intentValueText;
        [SerializeField] private InfoTooltipUI _tooltip;

        [Header("특성 & 상태이상 (같은 줄)")]
        [SerializeField] private Transform        _traitsRoot;
        [SerializeField] private HUDDisplayRegistry _registry;

        private EnemySpecialBehavior _currentTraits;
        private static Sprite _defaultSprite;
        private const float PortraitSize = 144f;
        private const float PortraitGapOffsetY = -470f;
        private const float IntentIconSize = 56f;
        private const float TraitIconSize = 48f;
        private const float IconSpacing = 6f;

        private void Awake()
        {
            if (_defaultSprite == null)
                _defaultSprite = Sprite.Create(
                    Texture2D.whiteTexture,
                    new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                    new Vector2(0.5f, 0.5f));

            ConfigureLayout();
            EnsureEnemyPortrait();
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
            if (_hpBar != null)
                _hpBar.maxValue = evt.EnemyMaxHp;
            RefreshHp(evt.EnemyCurrentHp, evt.EnemyMaxHp);
            if (_nameText != null)
                _nameText.text = string.IsNullOrWhiteSpace(evt.EnemyName)
                    ? L.Get("enemy.name.unknown")
                    : evt.EnemyName;
            SetEnemyPortrait(evt.EnemySprite);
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
            if (_hpBar != null)
            {
                _hpBar.maxValue = max;
                _hpBar.value = current;
            }

            if (_hpText != null)
                _hpText.SetText("{0}/{1}", current, max);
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
                int value = IntentBadgeValue(action, displayAttackValue);
                if (value <= 0 && action.ActionType == EnemyActionType.FloodGemColor)
                    value = Mathf.Max(1, action.SecondaryValue);
                var go = CreateIntentIcon(action.ActionType.ToString(), action.ActionIcon, action.ActionType, value);

                string title = ActionTitle(action.ActionType);
                string body  = ActionBody(action.ActionType, action.Value, action.SecondaryValue);
                RegisterHoverTrigger(go, () =>
                {
                    if (_tooltip != null)
                        _tooltip.Show(title, body);
                });
            }

            if (_intentValueText != null && displayAttackValue > 0)
                _intentValueText.text = displayAttackValue.ToString();
        }

        private GameObject CreateIntentIcon(string name, Sprite icon, EnemyActionType type, int value)
        {
            var go  = new GameObject(name);
            go.transform.SetParent(_intentIconsRoot, false);
            var rt  = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(IntentIconSize, IntentIconSize);
            var le = go.AddComponent<LayoutElement>();
            le.minWidth = IntentIconSize;
            le.minHeight = IntentIconSize;
            le.preferredWidth  = IntentIconSize;
            le.preferredHeight = IntentIconSize;

            var bg = go.AddComponent<Image>();
            bg.sprite = _defaultSprite;
            bg.color  = IntentColor(type);

            var iconGo = new GameObject("Icon");
            iconGo.transform.SetParent(go.transform, false);
            var iconRt = iconGo.AddComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(5f, 5f);
            iconRt.offsetMax = new Vector2(-5f, -5f);
            var img = iconGo.AddComponent<Image>();
            img.sprite         = icon;
            img.preserveAspect = true;
            img.raycastTarget  = false;

            if (icon == null)
            {
                img.enabled = false;
                var label = CreateCenteredLabel(iconGo.transform, "FallbackLabel", L.Get(ShortActionLabelKey(type)), 15);
                label.fontStyle = FontStyles.Bold;
            }

            if (value > 0)
                CreateBadge(go.transform, value.ToString());

            return go;
        }

        private static int IntentBadgeValue(EnemyActionData action, int displayAttackValue)
        {
            if (action.ActionType == EnemyActionType.Attack && displayAttackValue > 0)
                return displayAttackValue;

            return action.ActionType switch
            {
                EnemyActionType.Attack           => action.Value,
                EnemyActionType.PoisonAttack     => action.Value,
                EnemyActionType.WeakenAttack     => action.Value,
                EnemyActionType.ShieldSelf       => action.Value,
                EnemyActionType.HealSelf         => action.Value,
                EnemyActionType.SpawnCursedTile  => action.Value,
                EnemyActionType.SpawnRockTile    => action.Value,
                EnemyActionType.SpawnDecayTile   => action.Value,
                EnemyActionType.SpawnIceTile     => action.Value,
                EnemyActionType.FloodGemColor    => action.SecondaryValue > 0 ? action.SecondaryValue : 1,
                _                                => 0,
            };
        }

        private static Color IntentColor(EnemyActionType type) => type switch
        {
            EnemyActionType.Attack          => new Color(0.55f, 0.12f, 0.10f, 0.92f),
            EnemyActionType.PoisonAttack    => new Color(0.38f, 0.16f, 0.48f, 0.92f),
            EnemyActionType.WeakenAttack    => new Color(0.48f, 0.20f, 0.42f, 0.92f),
            EnemyActionType.ShieldSelf      => new Color(0.14f, 0.30f, 0.56f, 0.92f),
            EnemyActionType.HealSelf        => new Color(0.12f, 0.42f, 0.22f, 0.92f),
            EnemyActionType.Buff            => new Color(0.46f, 0.34f, 0.10f, 0.92f),
            EnemyActionType.SpawnCursedTile => new Color(0.34f, 0.12f, 0.42f, 0.92f),
            EnemyActionType.SpawnRockTile   => new Color(0.28f, 0.28f, 0.28f, 0.92f),
            EnemyActionType.SpawnDecayTile  => new Color(0.45f, 0.26f, 0.08f, 0.92f),
            EnemyActionType.SpawnIceTile    => new Color(0.14f, 0.44f, 0.58f, 0.92f),
            EnemyActionType.FloodGemColor   => new Color(0.18f, 0.40f, 0.48f, 0.92f),
            _                               => new Color(0.18f, 0.18f, 0.24f, 0.92f),
        };

        // ── 특성 + 상태이상 통합 아이콘 줄 ─────────────────────────────────

        private void RebuildIconRow(StatusEffect[] effects)
        {
            if (_traitsRoot == null) return;

            for (int i = _traitsRoot.childCount - 1; i >= 0; i--)
                Destroy(_traitsRoot.GetChild(i).gameObject);

            // 고유 특성 아이콘 (registry 순서대로)
            if (_registry != null && _registry.Traits != null && _currentTraits != EnemySpecialBehavior.None)
            {
                foreach (var data in _registry.Traits)
                {
                    if (data == null || !_currentTraits.HasFlag(data.Flag)) continue;
                    var d = data;
                    CreateStatusIcon(_traitsRoot, data.Flag.ToString(), data.Icon, 0, ShortLocalizedLabel(d.TitleKey, data.Flag.ToString()),
                        () =>
                        {
                            if (_tooltip != null)
                                _tooltip.Show(L.Get(d.TitleKey), L.Get(d.BodyKey));
                        });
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
                    CreateStatusIcon(_traitsRoot, effect.Type.ToString(), data.Icon, count, ShortLocalizedLabel(d.TitleKey, effect.Type.ToString()),
                        () =>
                        {
                            if (_tooltip != null)
                                _tooltip.Show(L.Get(d.TitleKey), FormatStatusBody(d.BodyKey, captured));
                        });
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

        private void CreateStatusIcon(Transform parent, string name, Sprite icon, int count, string fallbackLabel, Action onEnter)
        {
            var go  = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt  = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(TraitIconSize, TraitIconSize);
            var le  = go.AddComponent<LayoutElement>();
            le.minWidth = TraitIconSize;
            le.minHeight = TraitIconSize;
            le.preferredWidth  = TraitIconSize;
            le.preferredHeight = TraitIconSize;
            var img = go.AddComponent<Image>();
            img.sprite         = icon;
            img.preserveAspect = true;

            if (icon == null)
            {
                img.sprite = _defaultSprite;
                img.color = new Color(0.18f, 0.18f, 0.24f, 0.92f);
                var label = CreateCenteredLabel(go.transform, "FallbackLabel", fallbackLabel, 18);
                label.fontStyle = FontStyles.Bold;
            }

            if (count > 1)
            {
                CreateBadge(go.transform, count.ToString());
            }

            RegisterHoverTrigger(go, onEnter);
        }

        private static void CreateBadge(Transform parent, string text)
        {
            var label = new GameObject("Badge");
            label.transform.SetParent(parent, false);
            var lrt = label.AddComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0.48f, 0f);
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            var bg = label.AddComponent<Image>();
            bg.color = new Color(0f, 0f, 0f, 0.72f);
            bg.raycastTarget = false;

            var textGo = new GameObject("Text");
            textGo.transform.SetParent(label.transform, false);
            var textRt = textGo.AddComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;

            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.text          = text;
            tmp.fontSize      = 16;
            tmp.fontStyle     = FontStyles.Bold;
            tmp.alignment     = TextAlignmentOptions.Center;
            tmp.color         = Color.white;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
        }

        // ── 호버 감지 ────────────────────────────────────────────────────

        private void RegisterHoverTrigger(GameObject target, Action onEnter)
        {
            var trigger = target.GetComponent<EventTrigger>();
            if (trigger == null) trigger = target.AddComponent<EventTrigger>();
            trigger.triggers.Clear();

            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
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
                if (_tooltip != null)
                    _tooltip.Hide();
            });
            trigger.triggers.Add(exit);
        }

        private void ConfigureLayout()
        {
            ConfigureValueLabel(_hpText);
            ConfigureValueLabel(_nameText);
            ConfigureValueLabel(_intentValueText);
            ConfigureIconRow(_intentIconsRoot, IconSpacing);
            ConfigureIconRow(_traitsRoot, IconSpacing);
        }

        private void EnsureEnemyPortrait()
        {
            if (_enemyPortrait != null) return;

            if (GetComponent<RectTransform>() == null)
                gameObject.AddComponent<RectTransform>();

            var go = new GameObject("EnemyPortrait");
            go.transform.SetParent(transform, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(PortraitSize, PortraitSize);
            rt.anchoredPosition = new Vector2(0f, PortraitGapOffsetY);

            var layout = go.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;

            _enemyPortrait = go.AddComponent<Image>();
            _enemyPortrait.sprite = _defaultSprite;
            _enemyPortrait.color = new Color(0.62f, 0.14f, 0.14f, 0.96f);
            _enemyPortrait.preserveAspect = true;
            _enemyPortrait.raycastTarget = false;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        private void SetEnemyPortrait(Sprite sprite)
        {
            EnsureEnemyPortrait();
            if (_enemyPortrait == null) return;

            bool hasSprite = sprite != null;
            _enemyPortrait.sprite = hasSprite ? sprite : _defaultSprite;
            _enemyPortrait.color = hasSprite
                ? Color.white
                : new Color(0.62f, 0.14f, 0.14f, 0.96f);
            _enemyPortrait.enabled = true;
        }

        private static void ConfigureValueLabel(TMP_Text text)
        {
            if (text == null) return;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
        }

        private static void ConfigureIconRow(Transform root, float spacing)
        {
            if (root == null) return;
            var layout = root.GetComponent<HorizontalLayoutGroup>();
            if (layout == null) layout = root.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = spacing;
            layout.childAlignment = TextAnchor.MiddleLeft;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
        }

        private static TextMeshProUGUI CreateCenteredLabel(Transform parent, string name, string text, int fontSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var rt = go.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(4f, 4f);
            rt.offsetMax = new Vector2(-4f, -4f);

            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            return tmp;
        }

        private static string ShortActionLabelKey(EnemyActionType type) => type switch
        {
            EnemyActionType.Attack            => "enemy.action.short.attack",
            EnemyActionType.Defense           => "enemy.action.short.defense",
            EnemyActionType.Buff              => "enemy.action.short.buff",
            EnemyActionType.Debuff            => "enemy.action.short.debuff",
            EnemyActionType.HealSelf          => "enemy.action.short.heal",
            EnemyActionType.PoisonAttack      => "enemy.action.short.poison",
            EnemyActionType.WeakenPlayer      => "enemy.action.short.weaken",
            EnemyActionType.IncreaseSkillCost => "enemy.action.short.cost",
            EnemyActionType.ShieldSelf        => "enemy.action.short.shield",
            EnemyActionType.SealGemColor      => "enemy.action.short.seal",
            EnemyActionType.SpawnCursedTile   => "enemy.action.short.spawn",
            EnemyActionType.SpawnRockTile     => "enemy.action.short.spawn",
            EnemyActionType.SpawnDecayTile    => "enemy.action.short.spawn",
            EnemyActionType.SpawnIceTile      => "enemy.action.short.spawn",
            EnemyActionType.FloodGemColor     => "enemy.action.short.flood",
            EnemyActionType.WeakenAttack      => "enemy.action.short.weaken_attack",
            EnemyActionType.MirrorAttack      => "enemy.action.short.mirror",
            EnemyActionType.MirrorDefense     => "enemy.action.short.mirror",
            EnemyActionType.DemonKingCombo    => "enemy.action.short.combo",
            _                                 => "enemy.action.short.default",
        };

        private static string ShortLocalizedLabel(string key, string fallbackName)
        {
            string localized = L.Get(key);
            if (!string.IsNullOrEmpty(localized) && localized != key)
                return localized.Substring(0, 1);
            return !string.IsNullOrEmpty(fallbackName) ? fallbackName.Substring(0, 1) : L.Get("enemy.action.short.default");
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
            EnemyActionType.FloodGemColor    => L.Get("enemy.action.flood.title"),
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
            EnemyActionType.FloodGemColor    => L.Get("enemy.action.flood.body", Mathf.Max(1, secondary)),
            EnemyActionType.WeakenAttack     => L.Get("enemy.action.weaken_attack.body", value, secondary),
            EnemyActionType.MirrorAttack     => L.Get("enemy.action.mirror.body"),
            EnemyActionType.MirrorDefense    => L.Get("enemy.action.mirror.body"),
            EnemyActionType.DemonKingCombo   => L.Get("enemy.action.combo.body",   value, secondary),
            _                                => L.Get("enemy.action.special.body"),
        };
    }
}
