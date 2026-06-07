using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Match3.Core;
using Match3.Combat;
using Match3.Data;
using Match3.Roguelike;
using TMPro;
using L = Match3.Core.LocalizationManager;

namespace Match3.UI
{
    public class NodeOverlayManager : MonoBehaviour
    {
        [SerializeField] private Material        _uiMaterial;
        [SerializeField] private ModifierLibrary _modifierLibrary;
        [SerializeField] private SaveCatalog     _saveCatalog;
        [SerializeField] private RelicLibrary    _relicLibrary;
        [SerializeField] private ShopConfig      _shopConfig;
        [SerializeField] private RelicDropConfig _relicDropConfig;

        private Canvas     _canvas;
        private GameObject _contentRoot;
        private MapNode    _currentNode;
        private bool       _isInputBlocking;

        private const string INPUT_BLOCK_SOURCE = "NodeOverlay";

        // ?ÅÏ†ê ?∏ÏÖò ??Íµ¨Îß§ ?ÑÎ£å ?ÑÏù¥????(SO name ?êÎäî "potion")
        private readonly HashSet<string> _shopSold = new HashSet<string>();

        // ?Ä?Ä ?ùÎ™ÖÏ£ºÍ∏∞ ?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä

        private void Awake()     => BuildCanvas();
        private void OnEnable()  => EventBus.Subscribe<ShowNodeOverlayEvent>(OnShow);
        private void OnDisable() => EventBus.Unsubscribe<ShowNodeOverlayEvent>(OnShow);

        private void OnDestroy()
        {
            SetGameplayInputBlocked(false);
            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        // ?Ä?Ä Canvas Íµ¨ÏÑ± ?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä

        private void BuildCanvas()
        {
            var go = new GameObject("OverlayCanvas");
            DontDestroyOnLoad(go);

            _canvas = go.AddComponent<Canvas>();
            _canvas.renderMode   = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.matchWidthOrHeight  = 0.5f;

            go.AddComponent<GraphicRaycaster>();
            var safeRoot = SafeAreaFitter.CreateRoot("SafeArea", go.transform);

            // Î∞òÌà¨Î™???
            var dim = MakePanel("Dim", go.transform, new Color(0f, 0f, 0f, 0.42f));
            FillParent(dim);

            // ÏΩòÌÖêÏ∏?Ïπ¥Îìú
            var card = MakePanel("Content", safeRoot, new Color(0.1f, 0.11f, 0.16f, 1f));
            var rt   = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.05f, 0.2f);
            rt.anchorMax = new Vector2(0.95f, 0.82f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _contentRoot = card;

            _canvas.gameObject.SetActive(false);
        }

        // ?Ä?Ä ?¥Î≤§???Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä

        private void OnShow(ShowNodeOverlayEvent evt)
        {
            _currentNode = evt.Node;
            ClearContent();
            _canvas.gameObject.SetActive(true);
            SetGameplayInputBlocked(true);

            switch (evt.Type)
            {
                case NodeType.Rest:  BuildRestChoice();  break;
                case NodeType.Event: BuildEvent();       break;
                case NodeType.Shop:  BuildShop();        break;
            }
        }

        private void Hide()
        {
            _canvas.gameObject.SetActive(false);
            SetGameplayInputBlocked(false);
            ClearContent();
            _currentNode = null;
            _shopSold.Clear();
        }

        private void SetGameplayInputBlocked(bool blocked)
        {
            if (_isInputBlocking == blocked)
                return;

            _isInputBlocking = blocked;
            EventBus.Emit(new GameplayInputBlockChangedEvent
            {
                Source = INPUT_BLOCK_SOURCE,
                IsBlocked = blocked,
            });
        }

        private void Complete()
        {
            RunManager.CompleteCurrentNode();
            Hide();
        }

        private void ClearContent()
        {
            foreach (Transform t in _contentRoot.transform)
                Destroy(t.gameObject);
        }

        // ?Ä?Ä REST 0?®Í≥Ñ: ?åÎ≥µ vs ?§ÌÇ¨ Í∞ïÌôî ?†ÌÉù ?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä

        private void BuildRestChoice()
        {
            MakeLabel(L.Get("node.rest.choice_title"), 48, 0.88f);

            int healAmt = Mathf.RoundToInt(RunManager.MaxHp * 0.3f);
            MakeBtn(L.Get("node.rest.heal_option", healAmt), 0.62f, new Color(0.25f, 0.55f, 0.25f), () =>
            {
                RunManager.HealPercent(0.3f);
                Complete();
            });

            MakeBtn(L.Get("node.rest.upgrade_option"), 0.45f, new Color(0.18f, 0.35f, 0.65f), BuildRestSkillSelect);
            MakeBtn(L.Get("node.exit"), 0.15f, new Color(0.35f, 0.35f, 0.35f), Complete);
        }

        // ?Ä?Ä REST 1?®Í≥Ñ: ?§ÌÇ¨ ?†ÌÉù ?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä

        private void BuildRestSkillSelect()
        {
            MakeLabel(L.Get("node.rest.title"), 48, 0.88f);
            MakeLabel(L.Get("node.rest.subtitle"), 28, 0.76f);

            // RunManager ?úÏûë ?§ÌÇ¨ + ??Ï§??¥Í∏à ?§ÌÇ¨ ?©ÏÇ∞ (Ï§ëÎ≥µ ?úÍ±∞)
            var skills = new List<SkillData>(RunManager.PlayerSkills);
            foreach (var s in RunState.UnlockedSkills)
                if (!skills.Contains(s)) skills.Add(s);

            if (skills.Count == 0)
            {
                MakeLabel(L.Get("node.rest.no_skills"), 30, 0.55f);
                MakeBtn(L.Get("node.exit"), 0.15f, new Color(0.5f, 0.2f, 0.2f), Complete);
                return;
            }

            float startY = 0.65f;
            float step   = 0.12f;
            for (int i = 0; i < skills.Count; i++)
            {
                var skill = skills[i];
                float y   = startY - i * step;
                MakeBtn(skill.SkillName, y, new Color(0.18f, 0.35f, 0.65f),
                    () => BuildRestModifierSelect(skill));
            }

            MakeBtn(L.Get("node.exit"), 0.1f, new Color(0.35f, 0.35f, 0.35f), Complete);
        }

        // ?Ä?Ä REST 2?®Í≥Ñ: Î™®Îîî?åÏù¥??5?†ÌÉù ?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä

        private void BuildRestModifierSelect(SkillData skill)
        {
            ClearContent();
            MakeLabel(L.Get("node.rest.skill_upgrade_title", skill.SkillName), 42, 0.9f);
            MakeLabel(L.Get("node.rest.modifier_prompt"), 26, 0.8f);

            var picks = ItemDropSystem.PickModifiersSeeded(
                skill, _modifierLibrary, 5, _currentNode.NodeSeed ^ MapNode.SEED_REWARD);

            if (picks.Count == 0)
            {
                MakeLabel(L.Get("node.rest.no_modifiers"), 30, 0.55f);
                MakeBtn(L.Get("node.exit"), 0.15f, new Color(0.5f, 0.2f, 0.2f), Complete);
                MakeBtn(L.Get("node.back"), 0.08f, new Color(0.35f, 0.35f, 0.35f), BuildRestSkillSelect);
                return;
            }

            float startY = 0.68f;
            float step   = 0.13f;
            for (int i = 0; i < picks.Count; i++)
            {
                var mod = picks[i];
                float y = startY - i * step;
                MakeBtn(mod.Description, y, new Color(0.2f, 0.45f, 0.25f), () =>
                {
                    RunState.AddModifier(skill, mod);
                    Complete();
                });
            }

            MakeBtn(L.Get("node.back"), 0.08f, new Color(0.35f, 0.35f, 0.35f), BuildRestSkillSelect);
        }

        // ?úÎìú Í∏∞Î∞ò Fisher-Yates, countÍ∞?ÎΩëÍ∏∞
        private static List<T> PickRandom<T>(List<T> pool, int count, int seed)
        {
            var copy = new List<T>(pool);
            var rng  = new System.Random(seed);
            for (int i = copy.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (copy[i], copy[j]) = (copy[j], copy[i]);
            }
            count = Mathf.Min(count, copy.Count);
            return copy.GetRange(0, count);
        }

        // ?Ä?Ä EVENT ?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä

        private void BuildEvent()
        {
            var data = _currentNode?.EventData;
            if (data == null) { BuildEventFallback(); return; }

            string titleText = ResolveEventText(data.TitleKey, data.Title);
            string descriptionText = ResolveEventText(data.DescriptionKey, data.Description);
            MakeLabel(titleText, 42, 0.88f);
            if (!string.IsNullOrEmpty(descriptionText))
                MakeLabel(descriptionText, 26, 0.76f);

            float startY = !string.IsNullOrEmpty(descriptionText) ? 0.63f : 0.70f;
            float step   = 0.14f;
            for (int i = 0; i < data.Choices.Length; i++)
            {
                var choice = data.Choices[i];
                float y    = startY - i * step;
                MakeBtn(ResolveEventText(choice.LabelKey, choice.Label), y, ChoiceColor(choice.OutcomeType),
                    () => ApplyEventOutcome(choice));
            }
        }

        private static string ResolveEventText(string key, string fallback)
        {
            if (string.IsNullOrEmpty(key))
                return fallback;

            string localized = L.Get(key);
            return localized == key && !string.IsNullOrEmpty(fallback) ? fallback : localized;
        }

        private void BuildEventFallback()
        {
            MakeLabel(L.Get("node.event.title"), 48, 0.88f);
            MakeLabel(L.Get("node.event.merchant_desc"), 30, 0.74f);
            MakeBtn(L.Get("node.event.gold_30"),           0.57f, new Color(0.5f, 0.4f, 0.1f), () => { RunManager.AddGold(30); Complete(); });
            MakeBtn(L.Get("node.event.risk_gold", 10, 60), 0.43f, new Color(0.4f, 0.2f, 0.1f), () => { RunManager.TakeDamage(10); RunManager.AddGold(60); Complete(); });
            MakeBtn(L.Get("node.event.refuse"),            0.28f, new Color(0.3f, 0.3f, 0.3f), Complete);
        }

        private void ApplyEventOutcome(EventData.EventChoice choice)
        {
            ApplySingleOutcome(choice.OutcomeType, choice.Value);
            if (choice.SecondaryOutcome != EventOutcomeType.None)
                ApplySingleOutcome(choice.SecondaryOutcome, choice.SecondaryValue);
            Complete();
        }

        private void ApplySingleOutcome(EventOutcomeType type, int value)
        {
            switch (type)
            {
                case EventOutcomeType.Gold:        RunManager.AddGold(value);            break;
                case EventOutcomeType.HealFlat:    RunManager.Heal(value);               break;
                case EventOutcomeType.HealPercent: RunManager.HealPercent(value / 100f); break;
                case EventOutcomeType.DamageFlat:  RunManager.TakeDamage(value);         break;
                case EventOutcomeType.MaxHpUp:     RunManager.AddMaxHp(value);           break;

                case EventOutcomeType.GiveRandomRelic:
                {
                    var picks = RelicDropSystem.PickRelicsSeeded(
                        RelicDropSystem.ResolveRelicPool(_relicLibrary),
                        1,
                        _currentNode.NodeSeed ^ 0x3F1A_2B4C,
                        _relicDropConfig);
                    if (picks.Length > 0)
                        RelicManager.AddRelic(picks[0]);
                    break;
                }

                case EventOutcomeType.GiveRandomSkill:
                {
                    if (_saveCatalog == null) break;
                    var picks = SkillRewardSystem.PickUnlockCandidatesSeeded(
                        _saveCatalog.Skills,
                        RunManager.PlayerSkills,
                        RunState.UnlockedSkills,
                        1,
                        _currentNode.NodeSeed ^ 0x7C2D_5E6F);
                    if (picks.Length > 0)
                        RunManager.AddSkill(picks[0]);
                    break;
                }
            }
        }

        private static Color ChoiceColor(EventOutcomeType type) => type switch
        {
            EventOutcomeType.None        => new Color(0.3f, 0.3f, 0.3f),
            EventOutcomeType.Gold        => new Color(0.5f, 0.4f, 0.1f),
            EventOutcomeType.HealFlat    => new Color(0.2f, 0.5f, 0.2f),
            EventOutcomeType.HealPercent => new Color(0.2f, 0.5f, 0.2f),
            EventOutcomeType.DamageFlat  => new Color(0.5f, 0.2f, 0.2f),
            EventOutcomeType.MaxHpUp     => new Color(0.35f, 0.25f, 0.6f),
            _                            => new Color(0.3f, 0.3f, 0.3f),
        };

        // ?Ä?Ä SHOP ?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä

        private class ShopEntry
        {
            public string      Key;
            public string      Label;
            public int         Price;
            public Color       BgColor;
            public Action      Buy;
        }

        private void BuildShop()
        {
            ClearContent();
            MakeLabel(L.Get("node.shop.title"), 48, 0.88f);
            MakeLabel(L.Get("node.shop.gold", RunManager.Gold), 28, 0.79f);

            var items = GenerateShopItems();
            float y    = 0.68f;
            float step = 0.155f;

            foreach (var item in items)
            {
                if (_shopSold.Contains(item.Key)) continue;

                bool canAfford = RunManager.Gold >= item.Price;
                string label   = L.Get("node.shop.item_price", item.Label, item.Price);

                if (canAfford)
                {
                    var captured = item;
                    MakeBtn(label, y, captured.BgColor, () =>
                    {
                        if (!RunManager.SpendGold(captured.Price)) return;
                        captured.Buy();
                        _shopSold.Add(captured.Key);
                        BuildShop();
                    });
                }
                else
                {
                    MakeBtn(label, y, new Color(0.25f, 0.25f, 0.25f), null);
                }

                y -= step;
            }

            MakeBtn(L.Get("node.exit"), 0.1f, new Color(0.35f, 0.35f, 0.35f), Complete);
        }

        private List<ShopEntry> GenerateShopItems()
        {
            var entries = new List<ShopEntry>();
            int seed    = _currentNode?.NodeSeed ?? 0;
            int skillCount  = _shopConfig ? _shopConfig.SkillCount        : 2;
            int relicCount  = _shopConfig ? _shopConfig.RelicCount        : 1;
            int potionHeal  = _shopConfig ? _shopConfig.PotionHealPercent : 30;
            float discount  = Mathf.Clamp(RelicManager.GetShopDiscount(), 0f, 100f);

            // ?§ÌÇ¨ (?åÎ†à?¥Ïñ¥ ÎØ∏Î≥¥??Ï§??úÎç§)
            if (_saveCatalog != null)
            {
                var skills = SkillRewardSystem.PickUnlockCandidatesSeeded(
                    _saveCatalog.Skills,
                    RunManager.PlayerSkills,
                    RunState.UnlockedSkills,
                    skillCount,
                    seed ^ 0x5A1B_2C3D);

                foreach (var skill in skills)
                {
                    var captured = skill;
                    entries.Add(new ShopEntry
                    {
                        Key     = captured.name,
                        Label   = captured.SkillName,
                        Price   = ShopPriceCalculator.SkillPrice(captured, _shopConfig, discount),
                        BgColor = new Color(0.18f, 0.35f, 0.65f),
                        Buy     = () => RunManager.AddSkill(captured),
                    });
                }
            }

            // ?†Î¨º (ÎØ∏Î≥¥??Ï§??úÎç§)
            var relicPicks = RelicDropSystem.PickRelicsSeeded(
                RelicDropSystem.ResolveRelicPool(_relicLibrary),
                relicCount,
                seed ^ 0x1F2E_3D4C,
                _relicDropConfig);
            foreach (var relic in relicPicks)
            {
                var captured = relic;
                entries.Add(new ShopEntry
                {
                    Key     = captured.name,
                    Label   = captured.RelicName,
                    Price   = ShopPriceCalculator.RelicPrice(captured, _shopConfig, discount),
                    BgColor = new Color(0.5f, 0.3f, 0.1f),
                    Buy     = () => RelicManager.AddRelic(captured),
                });
            }

            // ?¨ÏÖò (??ÉÅ 1Í∞?
            int healPct = potionHeal;
            entries.Add(new ShopEntry
            {
                Key     = "potion",
                Label   = L.Get("node.shop.potion", potionHeal),
                Price   = ShopPriceCalculator.PotionPrice(_shopConfig, discount),
                BgColor = new Color(0.25f, 0.55f, 0.25f),
                Buy     = () => RunManager.HealPercent(healPct / 100f),
            });

            return entries;
        }

        // ?Ä?Ä UI ÎπåÎçî ?†Ìã∏ ?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä?Ä

        private GameObject MakePanel(string name, Transform parent, Color color)
        {
            var go  = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.layer = 5;
            go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.color    = color;
            img.material = _uiMaterial;
            img.raycastTarget = false;
            return go;
        }

        private static void FillParent(GameObject go)
        {
            var rt   = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        // anchorY: Ïπ¥Îìú ???∏Î°ú ?ÑÏπò (0=?òÎã®, 1=?ÅÎã®)
        private void MakeLabel(string text, int fontSize, float anchorY)
        {
            var go  = new GameObject("Label");
            go.transform.SetParent(_contentRoot.transform, false);
            go.layer = 5;
            var rt  = go.AddComponent<RectTransform>();
            rt.anchorMin        = new Vector2(0.05f, anchorY - 0.05f);
            rt.anchorMax        = new Vector2(0.95f, anchorY + 0.05f);
            rt.offsetMin        = Vector2.zero;
            rt.offsetMax        = Vector2.zero;
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text      = text;
            int readableFontSize = fontSize + 6;
            tmp.fontSize  = readableFontSize;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color     = Color.white;
            TextMeshProStyleUtility.DisableOutline(tmp);
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = Mathf.Max(18, readableFontSize - 12);
            tmp.fontSizeMax = readableFontSize;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Truncate;
            tmp.raycastTarget = false;
        }

        private void MakeBtn(string label, float anchorY, Color bgColor, Action onClick)
        {
            var go  = new GameObject("Btn");
            go.transform.SetParent(_contentRoot.transform, false);
            go.layer = 5;
            var rt  = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.06f, anchorY - 0.055f);
            rt.anchorMax = new Vector2(0.94f, anchorY + 0.055f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            var img = go.AddComponent<Image>();
            img.color    = onClick != null ? SaturateButtonColor(bgColor) : new Color(0.3f, 0.31f, 0.35f);
            img.material = _uiMaterial;

            var outline = go.AddComponent<Outline>();
            outline.effectColor = onClick != null
                ? new Color(1f, 1f, 1f, 0.32f)
                : new Color(0.55f, 0.55f, 0.6f, 0.18f);
            outline.effectDistance = new Vector2(2f, -2f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            btn.interactable = onClick != null;
            if (onClick != null) btn.onClick.AddListener(() => onClick());
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.82f, 0.82f, 0.88f, 1f);
            colors.disabledColor = Color.white;
            colors.colorMultiplier = 1f;
            btn.colors = colors;

            var txtGO = new GameObject("Text");
            txtGO.transform.SetParent(go.transform, false);
            txtGO.layer = 5;
            var trt = txtGO.AddComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(24f, 6f);
            trt.offsetMax = new Vector2(-24f, -6f);
            var tmp = txtGO.AddComponent<TextMeshProUGUI>();
            tmp.text               = label;
            tmp.fontSize           = 36;
            tmp.fontStyle          = FontStyles.Bold;
            tmp.alignment          = TextAlignmentOptions.Center;
            tmp.color              = Color.white;
            TextMeshProStyleUtility.DisableOutline(tmp);
            tmp.raycastTarget      = false;
            tmp.enableAutoSizing   = true;
            tmp.fontSizeMin        = 22f;
            tmp.fontSizeMax        = 36f;
            tmp.textWrappingMode   = TextWrappingModes.Normal;
            tmp.overflowMode       = TextOverflowModes.Truncate;
        }

        private static Color SaturateButtonColor(Color color)
        {
            Color.RGBToHSV(color, out float h, out float s, out float v);
            s = Mathf.Clamp01(s + 0.12f);
            v = Mathf.Clamp(v + 0.08f, 0.22f, 0.78f);
            return Color.HSVToRGB(h, s, v);
        }
    }

    public static class ShopPriceCalculator
    {
        private const int DefaultCommonSkillPrice = 75;
        private const int DefaultRareSkillPrice = 150;
        private const int DefaultCommonRelicPrice = 150;
        private const int DefaultRareRelicPrice = 300;
        private const int DefaultPotionPrice = 50;

        public static int SkillPrice(SkillData skill, ShopConfig config, float discountPercent)
        {
            int basePrice = skill != null && skill.Rarity == SkillRarity.Rare
                ? (config != null ? config.RareSkillPrice : DefaultRareSkillPrice)
                : (config != null ? config.SkillPrice : DefaultCommonSkillPrice);
            return ApplyDiscount(basePrice, discountPercent);
        }

        public static int RelicPrice(RelicData relic, ShopConfig config, float discountPercent)
        {
            int basePrice = relic != null && relic.Rarity == RelicRarity.Rare
                ? (config != null ? config.RareRelicPrice : DefaultRareRelicPrice)
                : (config != null ? config.RelicPrice : DefaultCommonRelicPrice);
            return ApplyDiscount(basePrice, discountPercent);
        }

        public static int PotionPrice(ShopConfig config, float discountPercent)
        {
            int basePrice = config != null ? config.PotionPrice : DefaultPotionPrice;
            return ApplyDiscount(basePrice, discountPercent);
        }

        private static int ApplyDiscount(int basePrice, float discountPercent)
        {
            float clampedDiscount = Mathf.Clamp(discountPercent, 0f, 100f);
            float multiplier = 1f - clampedDiscount / 100f;
            return Mathf.Max(1, Mathf.RoundToInt(basePrice * multiplier));
        }
    }
}
