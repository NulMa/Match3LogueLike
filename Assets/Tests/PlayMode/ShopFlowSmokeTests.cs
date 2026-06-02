using System.Collections;
using System.Reflection;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;
using Match3.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Match3.Tests
{
    public class ShopFlowSmokeTests
    {
        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            UiSmokeTestDriver.DestroyByName("ShopFlowSmokeEventSystem");
            UiSmokeTestDriver.DestroyByName("ShopFlowSmokeHost");
            UiSmokeTestDriver.DestroyByName("ShopFlowSmokeMapHost");
            UiSmokeTestDriver.DestroyByName("OverlayCanvas");
            UiSmokeTestDriver.DestroyByName("MapCanvas");
        }

        [Test]
        public void ShopPriceCalculatorUsesRarityAndDiscountConfig()
        {
            var commonSkill = CreateSkill("Common Skill", SkillRarity.Common);
            var rareSkill = CreateSkill("Rare Skill", SkillRarity.Rare);
            var commonRelic = CreateRelic("Common Relic", RelicRarity.Common);
            var rareRelic = CreateRelic("Rare Relic", RelicRarity.Rare);
            var config = ScriptableObject.CreateInstance<ShopConfig>();
            config.SkillPrice = 70;
            config.RareSkillPrice = 160;
            config.RelicPrice = 140;
            config.RareRelicPrice = 310;
            config.PotionPrice = 40;

            Assert.AreEqual(70, ShopPriceCalculator.SkillPrice(commonSkill, config, 0f));
            Assert.AreEqual(160, ShopPriceCalculator.SkillPrice(rareSkill, config, 0f));
            Assert.AreEqual(140, ShopPriceCalculator.RelicPrice(commonRelic, config, 0f));
            Assert.AreEqual(310, ShopPriceCalculator.RelicPrice(rareRelic, config, 0f));
            Assert.AreEqual(40, ShopPriceCalculator.PotionPrice(config, 0f));

            Assert.AreEqual(60, ShopPriceCalculator.SkillPrice(rareSkill, config, 62.5f));
            Assert.AreEqual(1, ShopPriceCalculator.PotionPrice(config, 100f));

            Object.DestroyImmediate(config);
            Object.DestroyImmediate(commonSkill);
            Object.DestroyImmediate(rareSkill);
            Object.DestroyImmediate(commonRelic);
            Object.DestroyImmediate(rareRelic);
        }

        [UnityTest]
        public IEnumerator ShopShowsRarityPricesAndBuyingRefreshesSoldItem()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            LocalizationManager.SetLanguage("en");
            UiSmokeTestDriver.EnsureEventSystem("ShopFlowSmokeEventSystem");

            RunManager.StartRun(maxHp: 80, seed: 424242);
            RunManager.AddGold(300);
            var node = FirstAvailableNode();
            node.Type = NodeType.Shop;
            if (node.NextCols.Count == 0)
                node.NextCols.Add(0);
            RunManager.SelectNode(node);

            var commonSkill = CreateSkill("Blink", SkillRarity.Common);
            var rareSkill = CreateSkill("Nova", SkillRarity.Rare);
            var catalog = ScriptableObject.CreateInstance<SaveCatalog>();
            catalog.Skills = new[] { commonSkill, rareSkill };

            var config = ScriptableObject.CreateInstance<ShopConfig>();
            config.SkillCount = 2;
            config.RelicCount = 0;
            config.SkillPrice = 70;
            config.RareSkillPrice = 160;
            config.PotionPrice = 40;
            config.PotionHealPercent = 25;

            var host = new GameObject("ShopFlowSmokeHost");
            var overlay = host.AddComponent<NodeOverlayManager>();
            SetPrivateField(overlay, "_saveCatalog", catalog);
            SetPrivateField(overlay, "_shopConfig", config);

            yield return null;

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Shop, Node = node });
            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            Assert.NotNull(canvas);
            Assert.NotNull(UiSmokeTestDriver.FindButtonByText(canvas, ShopLabel("Blink", 70)));
            Assert.NotNull(UiSmokeTestDriver.FindButtonByText(canvas, ShopLabel("Nova", 160)));
            Assert.NotNull(UiSmokeTestDriver.FindButtonByText(canvas, ShopLabel(LocalizationManager.Get("node.shop.potion", 25), 40)));

            var buyBlink = UiSmokeTestDriver.FindButtonByText(canvas, ShopLabel("Blink", 70));
            var buyBlinkLabel = buyBlink.GetComponentInChildren<TMPro.TextMeshProUGUI>(true);
            Assert.NotNull(buyBlinkLabel);
            Assert.IsTrue(buyBlinkLabel.enableAutoSizing);
            Assert.AreEqual(TMPro.TextWrappingModes.Normal, buyBlinkLabel.textWrappingMode);
            Assert.NotNull(buyBlink.GetComponent<Outline>());

            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, buyBlink);
            yield return null;

            Assert.AreEqual(230, RunManager.Gold);
            Assert.That(RunManager.PlayerSkills, Has.Some.SameAs(commonSkill));
            Assert.Null(UiSmokeTestDriver.FindButtonByText(canvas, ShopLabel("Blink", 70)));
            Assert.NotNull(UiSmokeTestDriver.FindButtonByText(canvas, ShopLabel("Nova", 160)));

            Object.DestroyImmediate(config);
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(commonSkill);
            Object.DestroyImmediate(rareSkill);
        }

        [UnityTest]
        public IEnumerator ShopSkillItemsSkipRewardUnlockedSkills()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            LocalizationManager.SetLanguage("en");
            UiSmokeTestDriver.EnsureEventSystem("ShopFlowSmokeEventSystem");

            RunManager.StartRun(maxHp: 80, seed: 242424);
            RunManager.AddGold(300);
            var node = FirstAvailableNode();
            node.Type = NodeType.Shop;
            if (node.NextCols.Count == 0)
                node.NextCols.Add(0);
            RunManager.SelectNode(node);

            var unlockedSkill = CreateSkill("Rewarded", SkillRarity.Common);
            var availableSkill = CreateSkill("Purchasable", SkillRarity.Common);
            RunState.UnlockSkill(unlockedSkill);
            var catalog = ScriptableObject.CreateInstance<SaveCatalog>();
            catalog.Skills = new[] { unlockedSkill, availableSkill };

            var config = ScriptableObject.CreateInstance<ShopConfig>();
            config.SkillCount = 2;
            config.RelicCount = 0;
            config.SkillPrice = 70;
            config.PotionPrice = 40;

            var host = new GameObject("ShopFlowSmokeHost");
            var overlay = host.AddComponent<NodeOverlayManager>();
            SetPrivateField(overlay, "_saveCatalog", catalog);
            SetPrivateField(overlay, "_shopConfig", config);

            yield return null;

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Shop, Node = node });
            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            Assert.NotNull(canvas);
            Assert.Null(UiSmokeTestDriver.FindButtonByText(canvas, ShopLabel("Rewarded", 70)));
            Assert.NotNull(UiSmokeTestDriver.FindButtonByText(canvas, ShopLabel("Purchasable", 70)));

            Object.DestroyImmediate(config);
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(availableSkill);
            Object.DestroyImmediate(unlockedSkill);
        }

        [UnityTest]
        public IEnumerator ShopUsesInjectedRelicLibraryForRelicItems()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            LocalizationManager.SetLanguage("en");
            UiSmokeTestDriver.EnsureEventSystem("ShopFlowSmokeEventSystem");

            RunManager.StartRun(maxHp: 80, seed: 606060);
            RunManager.AddGold(300);
            var node = FirstAvailableNode();
            node.Type = NodeType.Shop;
            if (node.NextCols.Count == 0)
                node.NextCols.Add(0);
            RunManager.SelectNode(node);

            var relic = CreateRelic("Library Relic", RelicRarity.Common);
            var library = ScriptableObject.CreateInstance<RelicLibrary>();
            library.Relics = new[] { relic };

            var config = ScriptableObject.CreateInstance<ShopConfig>();
            config.SkillCount = 0;
            config.RelicCount = 1;
            config.RelicPrice = 140;
            config.PotionPrice = 40;

            var host = new GameObject("ShopFlowSmokeHost");
            var overlay = host.AddComponent<NodeOverlayManager>();
            SetPrivateField(overlay, "_relicLibrary", library);
            SetPrivateField(overlay, "_shopConfig", config);

            yield return null;

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Shop, Node = node });
            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            Assert.NotNull(canvas);
            Assert.NotNull(UiSmokeTestDriver.FindButtonByText(canvas, ShopLabel("Library Relic", 140)));

            Object.DestroyImmediate(config);
            Object.DestroyImmediate(library);
            Object.DestroyImmediate(relic);
        }

        [UnityTest]
        public IEnumerator ShopExitPersistsAndRefreshesNextMapNodeButtons()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            LocalizationManager.SetLanguage("en");
            UiSmokeTestDriver.EnsureEventSystem("ShopFlowSmokeEventSystem");

            RunManager.StartRun(maxHp: 80, seed: 515151);
            var node = FirstAvailableNode();
            node.Type = NodeType.Shop;
            if (node.NextCols.Count == 0)
                node.NextCols.Add(0);
            RunManager.SelectNode(node);

            var mapHost = new GameObject("ShopFlowSmokeMapHost");
            var map = mapHost.AddComponent<MapScreenUI>();
            map.Show();

            var overlayHost = new GameObject("ShopFlowSmokeHost");
            overlayHost.AddComponent<NodeOverlayManager>();

            yield return null;

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Shop, Node = node });
            yield return null;

            var overlayCanvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            Assert.NotNull(overlayCanvas);

            var exit = UiSmokeTestDriver.FindButtonByText(overlayCanvas, LocalizationManager.Get("node.exit"));
            Assert.NotNull(exit);
            UiSmokeTestDriver.ClickThroughEventSystem(exit);
            yield return null;

            Assert.IsFalse(overlayCanvas.activeSelf);
            Assert.IsTrue(SaveManager.HasSave());
            Assert.IsTrue(node.IsVisited);
            Assert.That(RunManager.AvailableNodes, Is.Not.Empty);

            var mapCanvas = UiSmokeTestDriver.FindByName("MapCanvas");
            Assert.NotNull(mapCanvas);
            var nextButton = FirstAvailableMapButton(mapCanvas);
            Assert.NotNull(nextButton);
            Assert.IsTrue(nextButton.interactable);
            Assert.AreSame(nextButton.gameObject, UiSmokeTestDriver.RaycastButtonThroughEventSystem(nextButton));
        }

        private static SkillData CreateSkill(string name, SkillRarity rarity)
        {
            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.name = name;
            skill.SkillName = name;
            skill.Rarity = rarity;
            skill.Category = SkillCategory.Attack;
            return skill;
        }

        private static string ShopLabel(string itemLabel, int price)
            => LocalizationManager.Get("node.shop.item_price", itemLabel, price);

        private static RelicData CreateRelic(string name, RelicRarity rarity)
        {
            var relic = ScriptableObject.CreateInstance<RelicData>();
            relic.name = name;
            relic.RelicName = name;
            relic.Rarity = rarity;
            return relic;
        }

        private static MapNode FirstAvailableNode()
        {
            foreach (var node in RunManager.AvailableNodes)
                return node;
            Assert.Fail("Run has no available node.");
            return null;
        }

        private static Button FirstAvailableMapButton(GameObject mapCanvas)
        {
            foreach (var node in RunManager.AvailableNodes)
            {
                string objectName = $"Node_{node.Row}_{node.Col}";
                foreach (var button in mapCanvas.GetComponentsInChildren<Button>(true))
                {
                    if (button.name == objectName)
                        return button;
                }
            }

            return null;
        }

        private static void SetPrivateField<T>(object target, string name, T value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            field.SetValue(target, value);
        }
    }
}
