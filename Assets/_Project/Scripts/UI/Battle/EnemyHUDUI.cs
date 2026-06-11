using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Match3.Core;
using Match3.Data;
using TMPro;
using L = Match3.Core.LocalizationManager;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Match3.UI
{
    // Enemy HUD: HP, intent, traits, status, and animated portrait.
    public class EnemyHUDUI : MonoBehaviour
    {
        [Header("HP")]
        [SerializeField] private Slider   _hpBar;
        [SerializeField] private TMP_Text _hpText;
        [SerializeField] private TMP_Text _nameText;

        [Header("Portrait")]
        [SerializeField] private Image _enemyPortrait;

        [Header("ASCII Portrait Layout")]
        [SerializeField] private RectTransform _asciiPortraitAnchor;
        [SerializeField] private Vector2 _asciiPortraitSize = new Vector2(560f, 500f);
        [SerializeField] private Vector2 _asciiPortraitOffset = new Vector2(0f, -35f);
        [SerializeField] private float _asciiFontSize = 9f;
        [SerializeField] private TextAlignmentOptions _asciiAlignment = TextAlignmentOptions.Justified;
        [SerializeField, Range(40f, 140f)] private float _asciiLineHeightPercent = 82f;
        [SerializeField, Range(0.1f, 1f)] private float _asciiMonospaceEm = 0.36f;
        [SerializeField, Range(0f, 1f)] private float _asciiColorMinBrightness = 0f;
        [SerializeField] private bool _asciiFillEmptyCells = false;
        [SerializeField] private string _asciiEmptyCellCharacter = "░";
        [SerializeField] private Color _asciiEmptyCellColor = new Color(0.12f, 0.12f, 0.14f, 1f);

        [Header("ASCII TMP Glow")]
        [SerializeField] private bool _asciiGlowEnabled = true;
        [SerializeField, Range(0f, 1f)] private float _asciiGlowAlpha = 0.42f;
        [SerializeField, Range(-1f, 1f)] private float _asciiGlowOffset = 0f;
        [SerializeField, Range(0f, 1f)] private float _asciiGlowInner = 0.05f;
        [SerializeField, Range(0f, 1f)] private float _asciiGlowOuter = 0.42f;
        [SerializeField, Range(0f, 1f)] private float _asciiGlowPower = 0.62f;

        [Header("ASCII URP Bloom Source")]
        [SerializeField] private bool _asciiUrpBloomEnabled = true;
        [SerializeField] private TextMeshProUGUI _asciiBloomSource;
        [SerializeField] private RectTransform _asciiBloomCanvasRect;
        [SerializeField, Range(1f, 8f)] private float _asciiUrpBloomSourceIntensity = 3.5f;

        [Header("Intent")]
        [SerializeField] private Transform    _intentIconsRoot;
        [SerializeField] private TMP_Text     _intentValueText;
        [SerializeField] private InfoTooltipUI _tooltip;

        [Header("Traits & Status")]
        [SerializeField] private Transform        _traitsRoot;
        [SerializeField] private HUDDisplayRegistry _registry;

        private EnemySpecialBehavior _currentTraits;
        private Sprite[] _enemyIdleFrames;
        private int _enemyIdleFrameIndex;
        private float _enemyIdleFrameTimer;
        private float _enemyIdleFrameSeconds = 0.16f;
        private TextMeshProUGUI _asciiPortrait;
        private string[] _asciiIdleFrames;
        private string[] _asciiActiveFrames;
        private Material _asciiGlowMaterial;
        private Material _asciiBloomSourceMaterial;
        private string _currentAsciiResourceId;
        private string _currentEnemyName;
        private int _asciiFrameIndex;
        private float _asciiFrameTimer;
        private float _asciiFrameSeconds = AsciiFrameSeconds;
        private bool _asciiActiveLoops = true;
        private bool _asciiHoldLastFrame;
        private bool _asciiReturnToIdleOnComplete;
        private bool _asciiClipComplete;
        private readonly Vector3[] _asciiSourceCorners = new Vector3[4];
        private static EnemyHUDUI _activeInstance;
        private static Sprite _defaultSprite;
        private static TMP_FontAsset _asciiFontAsset;
        private const float PortraitSize = 144f;
        private const float PortraitGapOffsetY = -470f;
        private const float AsciiFrameSeconds = 0.24f;
        private const string AsciiResourceRoot = "EnemyAsciiArt/";
        private const string AsciiFontResource = "Fonts/neodgm_code";
        private const string AsciiGlowShaderResource = "Shaders/AsciiTMPVertexGlow";
        private static readonly int AsciiGlowIntensityId = Shader.PropertyToID("_AsciiGlowIntensity");
        private static readonly int AsciiFaceEmissionIntensityId = Shader.PropertyToID("_AsciiFaceEmissionIntensity");
        private const float AsciiBloomSourceFaceAlpha = 0.001f;
        private const float IntentIconSize = 56f;
        private const float TraitIconSize = 48f;
        private const float IconSpacing = 6f;

        private void Awake()
        {
            _activeInstance = this;
            _asciiFillEmptyCells = false;

            if (_defaultSprite == null)
                _defaultSprite = Sprite.Create(
                    Texture2D.whiteTexture,
                    new Rect(0, 0, Texture2D.whiteTexture.width, Texture2D.whiteTexture.height),
                    new Vector2(0.5f, 0.5f));

            ConfigureLayout();
            EnsureEnemyPortrait();
            TextMeshProStyleUtility.ApplyDefaultFontToChildren(transform);
        }

        private void OnValidate()
        {
            _asciiPortraitSize.x = Mathf.Max(1f, _asciiPortraitSize.x);
            _asciiPortraitSize.y = Mathf.Max(1f, _asciiPortraitSize.y);
            _asciiFontSize = Mathf.Max(0.1f, _asciiFontSize);

            if (!Application.isPlaying)
                return;

            ApplyAsciiPortraitLayout();
            if (!string.IsNullOrEmpty(_currentAsciiResourceId))
            {
                EnemyAsciiArt art = LoadAsciiArt(_currentAsciiResourceId);
                _asciiIdleFrames = BuildAsciiFrames(art);
                _asciiActiveFrames = _asciiIdleFrames;
                _asciiFrameSeconds = AsciiFrameSecondsFor(art);
                _asciiFrameIndex = 0;
                _asciiFrameTimer = 0f;
                _asciiActiveLoops = true;
                _asciiHoldLastFrame = false;
                _asciiReturnToIdleOnComplete = false;
                _asciiClipComplete = false;
                if (_asciiPortrait != null && _asciiIdleFrames != null && _asciiIdleFrames.Length > 0)
                {
                    SetAsciiPortraitText(_asciiIdleFrames[0]);
                    ApplyAsciiGlowMaterial(_asciiPortrait);
                    ConfigureAsciiBloomSource();
                }
            }
        }

        // Event subscriptions.

        private void OnEnable()
        {
            _activeInstance = this;
            EventBus.Subscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Subscribe<EnemyHpChangedEvent>(OnHpChanged);
            EventBus.Subscribe<EnemyCountdownChangedEvent>(OnNextAction);
            EventBus.Subscribe<EnemyStatusChangedEvent>(OnStatusChanged);
            EventBus.Subscribe<EnemyAnimationRequestedEvent>(OnEnemyAnimationRequested);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CombatStartedEvent>(OnCombatStarted);
            EventBus.Unsubscribe<EnemyHpChangedEvent>(OnHpChanged);
            EventBus.Unsubscribe<EnemyCountdownChangedEvent>(OnNextAction);
            EventBus.Unsubscribe<EnemyStatusChangedEvent>(OnStatusChanged);
            EventBus.Unsubscribe<EnemyAnimationRequestedEvent>(OnEnemyAnimationRequested);
            if (_activeInstance == this)
                _activeInstance = null;
        }

        private void OnDestroy()
        {
            if (_asciiGlowMaterial != null)
            {
                Destroy(_asciiGlowMaterial);
                _asciiGlowMaterial = null;
            }

            if (_asciiBloomSourceMaterial != null)
            {
                Destroy(_asciiBloomSourceMaterial);
                _asciiBloomSourceMaterial = null;
            }
        }

        public static bool TryGetEnemyPortraitAnchor(out RectTransform anchor)
        {
            anchor = null;
            if (_activeInstance == null)
                return false;

            anchor = _activeInstance._asciiPortraitAnchor != null
                ? _activeInstance._asciiPortraitAnchor
                : _activeInstance._enemyPortrait != null
                    ? _activeInstance._enemyPortrait.rectTransform
                    : null;
            return anchor != null;
        }

        // Event handlers.

        private void OnCombatStarted(CombatStartedEvent evt)
        {
            if (_hpBar != null)
                _hpBar.maxValue = evt.EnemyMaxHp;
            RefreshHp(evt.EnemyCurrentHp, evt.EnemyMaxHp);
            if (_nameText != null)
                _nameText.text = string.IsNullOrWhiteSpace(evt.EnemyName)
                    ? L.Get("enemy.name.unknown")
                    : evt.EnemyName;
            _currentEnemyName = evt.EnemyName;
            SetEnemyPortrait(evt.EnemyName, evt.EnemySprite, evt.EnemyIdleFrames, evt.EnemyIdleFrameSeconds);
            _currentTraits = evt.EnemyTraits;
        }

        private void Update()
        {
            AnimateEnemyPortrait();
            AnimateAsciiPortrait();
        }

        private void OnHpChanged(EnemyHpChangedEvent evt)
            => RefreshHp(evt.CurrentHp, evt.MaxHp);

        private void OnNextAction(EnemyCountdownChangedEvent evt)
            => BuildIntentIcons(evt.Actions, evt.DisplayAttackValue);

        private void OnStatusChanged(EnemyStatusChangedEvent evt)
            => RebuildIconRow(evt.ActiveEffects);

        private void OnEnemyAnimationRequested(EnemyAnimationRequestedEvent evt)
            => PlayRequestedAsciiAnimation(evt.EnemyName, evt.State, evt.FrameSeconds, evt.HoldLastFrame);


        // HP.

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

        // Intent icon row.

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

        // Trait and status icon row.

        private void RebuildIconRow(StatusEffect[] effects)
        {
            if (_traitsRoot == null) return;

            for (int i = _traitsRoot.childCount - 1; i >= 0; i--)
                Destroy(_traitsRoot.GetChild(i).gameObject);

            // Trait icons in registry order.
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

            // Runtime status icons with stack or duration badges.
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
            tmp.overflowMode = TextOverflowModes.Truncate;
            TextMeshProStyleUtility.ApplyDefaultFont(tmp, true);
        }

        // Tooltip hover handling.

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
            AlignLabelToBar(_hpText, _hpBar, 0f, 100f);
            ConfigureIconRow(_intentIconsRoot, IconSpacing);
            ConfigureIconRow(_traitsRoot, IconSpacing);
        }

        private void EnsureEnemyPortrait()
        {
            if (_enemyPortrait != null)
            {
                ConfigureEnemyPortraitImage(_enemyPortrait);
                return;
            }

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

            ConfigureEnemyPortraitImage(_enemyPortrait);
        }

        private static void ConfigureEnemyPortraitImage(Image image)
        {
            if (image == null) return;

            var rt = image.rectTransform;
            if (rt != null)
            {
                rt.anchorMin = new Vector2(0.5f, 1f);
                rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(PortraitSize, PortraitSize);
                rt.anchoredPosition = new Vector2(0f, PortraitGapOffsetY);
            }

            image.preserveAspect = true;
            image.raycastTarget = false;

            var layout = image.GetComponent<LayoutElement>();
            if (layout == null)
                layout = image.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;

            var outline = image.GetComponent<Outline>();
            if (outline == null)
                outline = image.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.75f);
            outline.effectDistance = new Vector2(2f, -2f);
        }

        private void SetEnemyPortrait(string enemyName, Sprite sprite, Sprite[] idleFrames, float frameSeconds)
        {
            EnsureEnemyPortrait();
            if (_enemyPortrait == null) return;

            if (TrySetAsciiPortrait(enemyName))
                return;

            if (_asciiPortrait != null)
                _asciiPortrait.gameObject.SetActive(false);
            HideAsciiBloomSource();
            _asciiIdleFrames = null;
            _asciiActiveFrames = null;
            _currentAsciiResourceId = string.Empty;

            _enemyIdleFrames = HasAnimationFrames(idleFrames) ? idleFrames : null;
            _enemyIdleFrameIndex = 0;
            _enemyIdleFrameTimer = 0f;
            _enemyIdleFrameSeconds = Mathf.Max(0.05f, frameSeconds);

            Sprite displaySprite = _enemyIdleFrames != null ? _enemyIdleFrames[0] : sprite;
            bool hasSprite = displaySprite != null;
            _enemyPortrait.sprite = hasSprite ? displaySprite : _defaultSprite;
            _enemyPortrait.color = hasSprite
                ? Color.white
                : new Color(0.62f, 0.14f, 0.14f, 0.96f);
            _enemyPortrait.enabled = true;
        }

        private bool TrySetAsciiPortrait(string enemyName)
        {
            string resourceId = EnemyNameToAsciiResourceId(enemyName);
            if (string.IsNullOrEmpty(resourceId))
                return false;

            EnemyAsciiArt art = LoadAsciiArt(resourceId);
            string[] frames = BuildAsciiFrames(art);
            if (frames == null || frames.Length == 0)
                return false;

            EnsureAsciiPortrait();
            if (_asciiPortrait == null)
                return false;

            ApplyAsciiPortraitLayout();
            _enemyIdleFrames = null;
            _enemyPortrait.enabled = false;
            _currentAsciiResourceId = resourceId;
            _asciiIdleFrames = frames;
            _asciiActiveFrames = frames;
            _asciiFrameSeconds = AsciiFrameSecondsFor(art);
            _asciiFrameIndex = 0;
            _asciiFrameTimer = 0f;
            _asciiActiveLoops = true;
            _asciiHoldLastFrame = false;
            _asciiReturnToIdleOnComplete = false;
            _asciiClipComplete = false;
            SetAsciiPortraitText(_asciiIdleFrames[0]);
            ApplyAsciiGlowMaterial(_asciiPortrait);
            _asciiPortrait.gameObject.SetActive(true);
            ConfigureAsciiBloomSource();
            return true;
        }

        private void PlayRequestedAsciiAnimation(string enemyName, EnemyAnimationState state, float frameSeconds, bool holdLastFrame)
        {
            string resourceId = CurrentOrRequestedAsciiResourceId(enemyName);
            if (string.IsNullOrEmpty(resourceId))
                return;

            if (state == EnemyAnimationState.Idle)
            {
                PlayIdleAsciiAnimation(resourceId, frameSeconds);
                return;
            }

            bool isAttack = state == EnemyAnimationState.Attack;
            bool isDeath = state == EnemyAnimationState.Death;
            if (!isAttack && !isDeath)
                return;

            string stateResourceId = AsciiResourceIdForState(resourceId, state);
            if (!TryLoadAsciiFrames(stateResourceId, out string[] frames, out float artFrameSeconds))
            {
                if (_asciiIdleFrames != null && _asciiIdleFrames.Length > 0)
                    PlayIdleAsciiClip(frameSeconds > 0f ? frameSeconds : _asciiFrameSeconds);
                return;
            }

            float seconds = frameSeconds > 0f ? Mathf.Max(0.01f, frameSeconds) : artFrameSeconds;
            StartAsciiClip(frames, seconds, false, isDeath || holdLastFrame, isAttack && !holdLastFrame);
        }

        private string CurrentOrRequestedAsciiResourceId(string enemyName)
        {
            string name = !string.IsNullOrWhiteSpace(enemyName) ? enemyName : _currentEnemyName;
            string resourceId = EnemyNameToAsciiResourceId(name);
            if (!string.IsNullOrEmpty(resourceId))
                return resourceId;

            return _currentAsciiResourceId;
        }

        private void PlayIdleAsciiAnimation(string resourceId, float frameSeconds)
        {
            if (TryLoadAsciiFrames(resourceId, out string[] frames, out float artFrameSeconds))
            {
                _currentAsciiResourceId = resourceId;
                _asciiIdleFrames = frames;
                float seconds = frameSeconds > 0f ? Mathf.Max(0.01f, frameSeconds) : artFrameSeconds;
                StartAsciiClip(frames, seconds, true, false, false);
                return;
            }

            if (_asciiIdleFrames != null && _asciiIdleFrames.Length > 0)
                PlayIdleAsciiClip(frameSeconds > 0f ? frameSeconds : _asciiFrameSeconds);
        }

        private void PlayIdleAsciiClip(float frameSeconds)
        {
            StartAsciiClip(
                _asciiIdleFrames,
                Mathf.Max(0.01f, frameSeconds),
                true,
                false,
                false);
        }

        private bool TryLoadAsciiFrames(string resourceId, out string[] frames, out float frameSeconds)
        {
            frames = null;
            frameSeconds = AsciiFrameSeconds;
            if (string.IsNullOrEmpty(resourceId))
                return false;

            EnemyAsciiArt art = LoadAsciiArt(resourceId);
            frames = BuildAsciiFrames(art);
            if (frames == null || frames.Length == 0)
                return false;

            frameSeconds = AsciiFrameSecondsFor(art);
            return true;
        }

        private void StartAsciiClip(
            string[] frames,
            float frameSeconds,
            bool loop,
            bool holdLastFrame,
            bool returnToIdleOnComplete)
        {
            if (frames == null || frames.Length == 0)
                return;

            EnsureAsciiPortrait();
            if (_asciiPortrait == null)
                return;

            ApplyAsciiPortraitLayout();
            _enemyIdleFrames = null;
            _enemyPortrait.enabled = false;
            _asciiActiveFrames = frames;
            _asciiFrameSeconds = Mathf.Max(0.01f, frameSeconds);
            _asciiFrameIndex = 0;
            _asciiFrameTimer = 0f;
            _asciiActiveLoops = loop;
            _asciiHoldLastFrame = holdLastFrame;
            _asciiReturnToIdleOnComplete = returnToIdleOnComplete;
            _asciiClipComplete = false;
            SetAsciiPortraitText(frames[0]);
            ApplyAsciiGlowMaterial(_asciiPortrait);
            _asciiPortrait.gameObject.SetActive(true);
            ConfigureAsciiBloomSource();
        }

        private static string AsciiResourceIdForState(string resourceId, EnemyAnimationState state)
        {
            if (state == EnemyAnimationState.Attack)
                return resourceId + "_attack";
            if (state == EnemyAnimationState.Death)
                return resourceId + "_death";

            return resourceId;
        }

        private void AnimateEnemyPortrait()
        {
            if (_enemyPortrait == null || _enemyIdleFrames == null || _enemyIdleFrames.Length <= 1)
                return;

            _enemyIdleFrameTimer += Time.deltaTime;
            if (_enemyIdleFrameTimer < _enemyIdleFrameSeconds)
                return;

            _enemyIdleFrameTimer -= _enemyIdleFrameSeconds;
            _enemyIdleFrameIndex++;
            if (_enemyIdleFrameIndex >= _enemyIdleFrames.Length)
                _enemyIdleFrameIndex = 0;

            var sprite = _enemyIdleFrames[_enemyIdleFrameIndex];
            if (sprite != null)
                _enemyPortrait.sprite = sprite;
        }

        private void AnimateAsciiPortrait()
        {
            if (_asciiPortrait == null || _asciiActiveFrames == null || _asciiActiveFrames.Length == 0)
            {
                UpdateAsciiBloomSourceLayout();
                return;
            }

            if (_asciiClipComplete)
            {
                UpdateAsciiBloomSourceLayout();
                return;
            }

            _asciiFrameTimer += Time.deltaTime;
            if (_asciiFrameTimer < _asciiFrameSeconds)
            {
                UpdateAsciiBloomSourceLayout();
                return;
            }

            _asciiFrameTimer -= _asciiFrameSeconds;
            if (_asciiFrameIndex < _asciiActiveFrames.Length - 1)
            {
                _asciiFrameIndex++;
                SetAsciiPortraitText(_asciiActiveFrames[_asciiFrameIndex]);
                UpdateAsciiBloomSourceLayout();
                return;
            }

            if (_asciiActiveLoops)
            {
                _asciiFrameIndex = 0;
                SetAsciiPortraitText(_asciiActiveFrames[_asciiFrameIndex]);
                UpdateAsciiBloomSourceLayout();
                return;
            }

            if (_asciiReturnToIdleOnComplete && _asciiIdleFrames != null && _asciiIdleFrames.Length > 0)
            {
                PlayIdleAsciiClip(_asciiFrameSeconds);
                UpdateAsciiBloomSourceLayout();
                return;
            }

            if (_asciiHoldLastFrame)
                _asciiFrameIndex = _asciiActiveFrames.Length - 1;
            _asciiClipComplete = true;
            SetAsciiPortraitText(_asciiActiveFrames[_asciiFrameIndex]);
            UpdateAsciiBloomSourceLayout();
        }

        private void EnsureAsciiPortrait()
        {
            EnsureEnemyPortrait();
            if (_enemyPortrait == null) return;

            if (_asciiPortrait != null)
            {
                ApplyAsciiPortraitLayout();
                return;
            }

            var go = new GameObject("AsciiPortrait");
            go.transform.SetParent(_asciiPortraitAnchor != null ? _asciiPortraitAnchor : _enemyPortrait.transform.parent, false);
            go.layer = _enemyPortrait.gameObject.layer;
            _asciiPortrait = go.AddComponent<TextMeshProUGUI>();
            ApplyAsciiPortraitLayout();
            _asciiPortrait.gameObject.SetActive(false);
        }

        private void ApplyAsciiPortraitLayout()
        {
            if (_asciiPortrait == null || _enemyPortrait == null) return;

            ApplyAsciiTextLayout(_asciiPortrait);
        }

        private void ApplyAsciiTextLayout(TextMeshProUGUI text)
        {
            if (text == null || _enemyPortrait == null) return;

            ApplyAsciiRectLayout(text.rectTransform);

            text.alignment = _asciiAlignment;
            text.color = Color.white;
            text.enableAutoSizing = false;
            text.fontSize = Mathf.Max(0.1f, _asciiFontSize);
            text.fontSizeMin = 2f;
            text.fontSizeMax = 6f;
            text.fontStyle = FontStyles.Normal;
            text.richText = true;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Overflow;
            text.characterSpacing = 0f;
            text.wordSpacing = 0f;
            text.lineSpacing = 0f;
            text.paragraphSpacing = 0f;
            text.margin = Vector4.zero;
            text.raycastTarget = false;
            text.maskable = false;
            ApplyAsciiFont(text);
            ApplyAsciiGlowMaterial(text);
            text.transform.SetAsLastSibling();

            var layout = text.GetComponent<LayoutElement>();
            if (layout == null)
                layout = text.gameObject.AddComponent<LayoutElement>();
            layout.ignoreLayout = true;
        }

        private void ApplyAsciiRectLayout(RectTransform rt)
        {
            if (rt == null || _enemyPortrait == null) return;

            rt.pivot = new Vector2(0.5f, 0.5f);

            if (_asciiPortraitAnchor != null && rt.parent == _asciiPortraitAnchor)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = Vector2.zero;
            }
            else if (_asciiPortraitAnchor != null)
            {
                rt.anchorMin = _asciiPortraitAnchor.anchorMin;
                rt.anchorMax = _asciiPortraitAnchor.anchorMax;
                rt.anchoredPosition = _asciiPortraitAnchor.anchoredPosition;
                rt.sizeDelta = _asciiPortraitAnchor.sizeDelta;
            }
            else
            {
                var source = _enemyPortrait.rectTransform;
                rt.anchorMin = source.anchorMin;
                rt.anchorMax = source.anchorMax;
                rt.anchoredPosition = source.anchoredPosition + _asciiPortraitOffset;
                rt.sizeDelta = _asciiPortraitSize;
            }
        }

        private void SetAsciiPortraitText(string text)
        {
            if (_asciiPortrait != null)
                _asciiPortrait.text = text;
            if (_asciiBloomSource != null)
                _asciiBloomSource.text = text;
        }

        private void ConfigureAsciiBloomSource()
        {
            if (!_asciiUrpBloomEnabled || _asciiPortrait == null || _asciiBloomSource == null)
            {
                HideAsciiBloomSource();
                return;
            }

            CopyAsciiTextSettings(_asciiPortrait, _asciiBloomSource);
            _asciiBloomSource.text = _asciiPortrait.text;
            ApplyAsciiBloomSourceMaterial(_asciiBloomSource);
            _asciiBloomSource.gameObject.SetActive(true);
            UpdateAsciiBloomSourceLayout();
        }

        private void UpdateAsciiBloomSourceLayout()
        {
            if (_asciiPortrait == null || _asciiBloomSource == null || !_asciiBloomSource.gameObject.activeSelf)
                return;

            RectTransform canvasRect = _asciiBloomCanvasRect;
            if (canvasRect == null && _asciiBloomSource.canvas != null)
                canvasRect = _asciiBloomSource.canvas.GetComponent<RectTransform>();
            if (canvasRect == null)
                return;

            RectTransform source = _asciiPortrait.rectTransform;
            source.GetWorldCorners(_asciiSourceCorners);

            Camera sourceCamera = null;
            Canvas sourceCanvas = _asciiPortrait.canvas;
            if (sourceCanvas != null && sourceCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                sourceCamera = sourceCanvas.worldCamera;

            Camera targetCamera = null;
            Canvas targetCanvas = _asciiBloomSource.canvas;
            if (targetCanvas != null && targetCanvas.renderMode != RenderMode.ScreenSpaceOverlay)
                targetCamera = targetCanvas.worldCamera;

            if (!WorldCornerToCanvasLocal(_asciiSourceCorners[0], sourceCamera, targetCamera, canvasRect, out Vector2 min))
                return;
            if (!WorldCornerToCanvasLocal(_asciiSourceCorners[2], sourceCamera, targetCamera, canvasRect, out Vector2 max))
                return;

            RectTransform rt = _asciiBloomSource.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = (min + max) * 0.5f;
            rt.sizeDelta = new Vector2(Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y));
        }

        private static bool WorldCornerToCanvasLocal(
            Vector3 worldCorner,
            Camera sourceCamera,
            Camera targetCamera,
            RectTransform targetCanvasRect,
            out Vector2 local)
        {
            Vector2 screenPoint = RectTransformUtility.WorldToScreenPoint(sourceCamera, worldCorner);
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                targetCanvasRect,
                screenPoint,
                targetCamera,
                out local);
        }

        private void HideAsciiBloomSource()
        {
            if (_asciiBloomSource != null)
                _asciiBloomSource.gameObject.SetActive(false);
        }

        private static void CopyAsciiTextSettings(TextMeshProUGUI source, TextMeshProUGUI target)
        {
            if (source == null || target == null)
                return;

            target.font = source.font;
            target.alignment = source.alignment;
            target.enableAutoSizing = source.enableAutoSizing;
            target.fontSize = source.fontSize;
            target.fontSizeMin = source.fontSizeMin;
            target.fontSizeMax = source.fontSizeMax;
            target.fontStyle = source.fontStyle;
            target.fontWeight = source.fontWeight;
            target.richText = source.richText;
            target.textWrappingMode = source.textWrappingMode;
            target.overflowMode = source.overflowMode;
            target.characterSpacing = source.characterSpacing;
            target.wordSpacing = source.wordSpacing;
            target.lineSpacing = source.lineSpacing;
            target.paragraphSpacing = source.paragraphSpacing;
            target.margin = source.margin;
            target.color = Color.white;
            target.raycastTarget = false;
            target.maskable = false;
        }

        private static void ApplyAsciiFont(TMP_Text text)
        {
            if (text == null) return;

            var fontAsset = AsciiFontAsset;
            if (fontAsset != null)
                text.font = fontAsset;

            text.fontStyle = FontStyles.Normal;
            text.fontWeight = FontWeight.Regular;
            text.outlineWidth = 0f;
            text.outlineColor = Color.clear;
        }

        private void ApplyAsciiGlowMaterial(TMP_Text text)
        {
            if (text == null)
                return;

            Material material = AsciiGlowMaterial(text);
            if (material == null)
                return;

            if (_asciiGlowEnabled)
            {
                material.EnableKeyword("GLOW_ON");
                material.SetColor(ShaderUtilities.ID_GlowColor, new Color(1f, 1f, 1f, Mathf.Clamp01(_asciiGlowAlpha)));
                material.SetFloat(ShaderUtilities.ID_GlowOffset, Mathf.Clamp(_asciiGlowOffset, -1f, 1f));
                material.SetFloat(ShaderUtilities.ID_GlowInner, Mathf.Clamp01(_asciiGlowInner));
                material.SetFloat(ShaderUtilities.ID_GlowOuter, Mathf.Clamp01(_asciiGlowOuter));
                material.SetFloat(ShaderUtilities.ID_GlowPower, Mathf.Clamp01(_asciiGlowPower));
                material.SetFloat(AsciiGlowIntensityId, 1f);
                material.SetFloat(AsciiFaceEmissionIntensityId, 0f);
            }
            else
            {
                material.DisableKeyword("GLOW_ON");
                material.SetFloat(AsciiFaceEmissionIntensityId, 0f);
            }

            text.fontMaterial = material;
            text.UpdateMeshPadding();
        }

        private Material AsciiGlowMaterial(TMP_Text text)
        {
            if (_asciiGlowMaterial != null)
                return _asciiGlowMaterial;

            Shader shader = Resources.Load<Shader>(AsciiGlowShaderResource);
            if (shader == null)
                return null;

            Material source = text.fontMaterial != null ? text.fontMaterial : text.fontSharedMaterial;
            _asciiGlowMaterial = source != null
                ? new Material(source)
                : new Material(shader);
            _asciiGlowMaterial.name = "AsciiPortrait TMP Vertex Glow";
            _asciiGlowMaterial.shader = shader;
            _asciiGlowMaterial.hideFlags = HideFlags.DontSave;
            return _asciiGlowMaterial;
        }

        private void ApplyAsciiBloomSourceMaterial(TMP_Text text)
        {
            if (text == null)
                return;

            Material material = AsciiBloomSourceMaterial(text);
            if (material == null)
                return;

            float intensity = Mathf.Max(1f, _asciiUrpBloomSourceIntensity);
            material.DisableKeyword("GLOW_ON");
            material.SetColor(ShaderUtilities.ID_FaceColor, new Color(1f, 1f, 1f, AsciiBloomSourceFaceAlpha));
            material.SetColor(ShaderUtilities.ID_GlowColor, Color.clear);
            material.SetFloat(ShaderUtilities.ID_GlowOffset, 0f);
            material.SetFloat(ShaderUtilities.ID_GlowInner, 0f);
            material.SetFloat(ShaderUtilities.ID_GlowOuter, 0f);
            material.SetFloat(ShaderUtilities.ID_GlowPower, Mathf.Clamp01(_asciiGlowPower));
            material.SetFloat(AsciiGlowIntensityId, 0f);
            material.SetFloat(AsciiFaceEmissionIntensityId, intensity);
            text.fontMaterial = material;
            text.UpdateMeshPadding();
        }

        private Material AsciiBloomSourceMaterial(TMP_Text text)
        {
            if (_asciiBloomSourceMaterial != null)
                return _asciiBloomSourceMaterial;

            Shader shader = Resources.Load<Shader>(AsciiGlowShaderResource);
            if (shader == null)
                return null;

            Material source = text.fontMaterial != null ? text.fontMaterial : text.fontSharedMaterial;
            _asciiBloomSourceMaterial = source != null
                ? new Material(source)
                : new Material(shader);
            _asciiBloomSourceMaterial.name = "AsciiPortrait URP Bloom Source";
            _asciiBloomSourceMaterial.shader = shader;
            _asciiBloomSourceMaterial.hideFlags = HideFlags.DontSave;
            return _asciiBloomSourceMaterial;
        }

        private static TMP_FontAsset AsciiFontAsset
        {
            get
            {
                if (_asciiFontAsset != null) return _asciiFontAsset;

                var font = Resources.Load<Font>(AsciiFontResource);
                if (font == null)
                    return null;

                _asciiFontAsset = TMP_FontAsset.CreateFontAsset(font);
                _asciiFontAsset.name = font.name + " TMP Dynamic";
                _asciiFontAsset.atlasPopulationMode = AtlasPopulationMode.Dynamic;
                return _asciiFontAsset;
            }
        }

        private EnemyAsciiArt LoadAsciiArt(string resourceId)
        {
            var asset = Resources.Load<TextAsset>(AsciiResourceRoot + resourceId);
            if (asset == null)
                return null;

            var art = JsonUtility.FromJson<EnemyAsciiArt>(asset.text);
            if (art == null || (!HasAsciiRows(art.chars, art.colors) && !HasAsciiFrames(art.frames) && !HasFlatAsciiFrames(art)))
                return null;

            return art;
        }

        private string[] BuildAsciiFrames(EnemyAsciiArt art)
        {
            if (art == null)
                return null;

            if (HasFlatAsciiFrames(art))
            {
                var frames = new List<string>(art.frameCount);
                int rowCount = Mathf.Max(1, art.rows);
                for (int frameIndex = 0; frameIndex < art.frameCount; frameIndex++)
                {
                    int start = frameIndex * rowCount;
                    string[] chars = SliceRows(art.frameChars, start, rowCount);
                    string[] colors = SliceRows(art.frameColors, start, rowCount);
                    if (!HasAsciiRows(chars, colors))
                        continue;

                    frames.Add(BuildAsciiRichText(art.columns, art.rows, chars, colors));
                }

                if (frames.Count > 0)
                    return frames.ToArray();
            }

            if (art.frames != null && art.frames.Length > 0)
            {
                var frames = new List<string>(art.frames.Length);
                for (int i = 0; i < art.frames.Length; i++)
                {
                    EnemyAsciiFrame frame = art.frames[i];
                    if (!HasAsciiRows(frame?.chars, frame?.colors))
                        continue;

                    frames.Add(BuildAsciiRichText(art.columns, art.rows, frame.chars, frame.colors));
                }

                if (frames.Count > 0)
                    return frames.ToArray();
            }

            return new[] { BuildAsciiRichText(art.columns, art.rows, art.chars, art.colors) };
        }

        private static bool HasFlatAsciiFrames(EnemyAsciiArt art)
        {
            if (art == null || art.frameCount <= 0 || art.rows <= 0)
                return false;

            int rowCount = art.frameCount * art.rows;
            return art.frameChars != null
                && art.frameColors != null
                && art.frameChars.Length >= rowCount
                && art.frameColors.Length >= rowCount;
        }

        private static string[] SliceRows(string[] rows, int start, int count)
        {
            var sliced = new string[count];
            Array.Copy(rows, start, sliced, 0, count);
            return sliced;
        }

        private static float AsciiFrameSecondsFor(EnemyAsciiArt art)
        {
            if (art == null || art.frameSeconds <= 0f)
                return AsciiFrameSeconds;

            return Mathf.Max(0.01f, art.frameSeconds);
        }

        private string BuildAsciiRichText(int columns, int rows, string[] chars, string[] colors)
        {
            int rowCount = Mathf.Min(rows > 0 ? rows : chars.Length, chars.Length);
            columns = Mathf.Max(1, columns);
            string emptyCellText = AsciiEmptyCellText();
            string emptyCellColor = ColorToHex(_asciiEmptyCellColor);
            var builder = new StringBuilder(rowCount * columns * 22);
            builder.Append("<line-height=");
            builder.Append(Mathf.Clamp(_asciiLineHeightPercent, 40f, 140f).ToString("0.#", CultureInfo.InvariantCulture));
            builder.Append("%><mspace=");
            builder.Append(Mathf.Clamp(_asciiMonospaceEm, 0.1f, 1f).ToString("0.###", CultureInfo.InvariantCulture));
            builder.Append("em>");

            for (int y = 0; y < rowCount; y++)
            {
                string row = chars[y] ?? string.Empty;
                string colorRow = y < colors.Length ? colors[y] : string.Empty;
                for (int x = 0; x < columns; x++)
                {
                    char ch = x < row.Length ? row[x] : ' ';
                    if (ch == ' ')
                    {
                        AppendAsciiEmptyCell(builder, emptyCellText, emptyCellColor);
                        continue;
                    }

                    builder.Append("<color=#");
                    builder.Append(CellColor(colorRow, x));
                    builder.Append('>');
                    AppendAsciiChar(builder, ch);
                    builder.Append("</color>");
                }

                if (y < rowCount - 1)
                    builder.Append('\n');
            }

            builder.Append("</mspace></line-height>");
            return builder.ToString();
        }

        private static bool HasAsciiFrames(EnemyAsciiFrame[] frames)
        {
            if (frames == null || frames.Length == 0)
                return false;

            for (int i = 0; i < frames.Length; i++)
            {
                EnemyAsciiFrame frame = frames[i];
                if (frame != null && HasAsciiRows(frame.chars, frame.colors))
                    return true;
            }

            return false;
        }

        private static bool HasAsciiRows(string[] chars, string[] colors)
        {
            return chars != null && colors != null && chars.Length > 0 && colors.Length > 0;
        }

        private string AsciiEmptyCellText()
        {
            if (!_asciiFillEmptyCells || string.IsNullOrEmpty(_asciiEmptyCellCharacter))
                return string.Empty;

            return StringInfo.GetNextTextElement(_asciiEmptyCellCharacter, 0);
        }

        private static void AppendAsciiEmptyCell(StringBuilder builder, string text, string color)
        {
            if (string.IsNullOrEmpty(text))
            {
                builder.Append(' ');
                return;
            }

            builder.Append("<color=#");
            builder.Append(color);
            builder.Append('>');
            AppendAsciiText(builder, text);
            builder.Append("</color>");
        }

        private string CellColor(string colorRow, int column)
        {
            int start = column * 6;
            if (string.IsNullOrEmpty(colorRow) || start + 6 > colorRow.Length)
                return "c0c0c0";

            return BoostReadableColor(colorRow.Substring(start, 6));
        }

        private string BoostReadableColor(string hex)
        {
            if (!int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int value))
                return "c0c0c0";

            float minBrightness = Mathf.Clamp01(_asciiColorMinBrightness);
            if (minBrightness <= 0f)
                return hex;

            float r = ((value >> 16) & 0xff) / 255f;
            float g = ((value >> 8) & 0xff) / 255f;
            float b = (value & 0xff) / 255f;
            float max = Mathf.Max(r, Mathf.Max(g, b));

            if (max < 0.02f)
            {
                r = minBrightness;
                g = minBrightness;
                b = minBrightness;
            }
            else if (max < minBrightness)
            {
                float scale = minBrightness / max;
                r = Mathf.Clamp01(r * scale);
                g = Mathf.Clamp01(g * scale);
                b = Mathf.Clamp01(b * scale);
            }

            return HexByte(r) + HexByte(g) + HexByte(b);
        }

        private static string ColorToHex(Color color)
            => HexByte(color.r) + HexByte(color.g) + HexByte(color.b);

        private static string HexByte(float value)
        {
            int channel = Mathf.RoundToInt(Mathf.Clamp01(value) * 255f);
            return channel.ToString("x2", CultureInfo.InvariantCulture);
        }

        private static void AppendAsciiText(StringBuilder builder, string text)
        {
            for (int i = 0; i < text.Length; i++)
                AppendAsciiChar(builder, text[i]);
        }

        private static void AppendAsciiChar(StringBuilder builder, char ch)
        {
            if (ch == '<')
                builder.Append("<noparse><</noparse>");
            else
                builder.Append(ch);
        }

        private static string EnemyNameToAsciiResourceId(string enemyName)
        {
            if (string.IsNullOrWhiteSpace(enemyName))
                return string.Empty;

            string id = ToSnakeCase(enemyName);
            return id switch
            {
                "ancient_giant" => "ogre",
                "bone_mage" => "lich",
                "cinder_imp" => "fire_bat",
                "demon_warlord" => "demon_king",
                "doom_priest" => "wraith",
                "ember_hound" => "wolf",
                "goblin_chief" => "goblin",
                "guardian_of_time" => "lich",
                "poison_witch" => "shaman",
                "stone_golem" => "fire_golem",
                _ => id,
            };
        }

        private static string ToSnakeCase(string value)
        {
            var builder = new StringBuilder(value.Length + 4);
            bool pendingSeparator = false;

            for (int i = 0; i < value.Length; i++)
            {
                char ch = value[i];
                if (char.IsLetterOrDigit(ch))
                {
                    if (pendingSeparator && builder.Length > 0)
                        builder.Append('_');
                    builder.Append(char.ToLowerInvariant(ch));
                    pendingSeparator = false;
                }
                else
                {
                    pendingSeparator = builder.Length > 0;
                }
            }

            return builder.ToString();
        }

        [Serializable]
        private class EnemyAsciiArt
        {
            public int columns = 1;
            public int rows = 1;
            public float frameSeconds = AsciiFrameSeconds;
            public int frameCount = 0;
            public string[] frameChars = Array.Empty<string>();
            public string[] frameColors = Array.Empty<string>();
            public string[] chars = Array.Empty<string>();
            public string[] colors = Array.Empty<string>();
            public EnemyAsciiFrame[] frames = Array.Empty<EnemyAsciiFrame>();
        }

        [Serializable]
        private class EnemyAsciiFrame
        {
            public string[] chars = Array.Empty<string>();
            public string[] colors = Array.Empty<string>();
        }

        private static bool HasAnimationFrames(Sprite[] frames)
        {
            if (frames == null || frames.Length <= 1)
                return false;

            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] != null)
                    return true;
            }

            return false;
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
            tmp.overflowMode = TextOverflowModes.Truncate;
            TextMeshProStyleUtility.ApplyDefaultFont(tmp, true);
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

        // Intent tooltip text.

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
