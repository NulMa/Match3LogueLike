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

namespace Match3.Tests
{
    public class NodeOverlaySmokeTests
    {
        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            UiSmokeTestDriver.DestroyByName("NodeOverlaySmokeTestHost");
            UiSmokeTestDriver.DestroyByName("OverlayCanvas");
            UiSmokeTestDriver.DestroyByName("NodeOverlaySmokeEventSystem");
        }

        [UnityTest]
        public IEnumerator ShopExitButtonIsRaycastClickableAndCompletesNode()
        {
            var node = CreateSelectedNode(NodeType.Shop);
            CreateOverlayHost();

            int completedCount = 0;
            int inputBlockEvents = 0;
            bool inputBlocked = false;
            System.Action<NodeCompletedEvent> onCompleted = _ => completedCount++;
            System.Action<GameplayInputBlockChangedEvent> onInputBlock = evt =>
            {
                if (evt.Source != "NodeOverlay") return;
                inputBlockEvents++;
                inputBlocked = evt.IsBlocked;
            };
            EventBus.Subscribe(onCompleted);
            EventBus.Subscribe(onInputBlock);

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Shop, Node = node });
            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            Assert.NotNull(canvas);
            Assert.IsTrue(canvas.activeInHierarchy);

            var exitButton = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("node.exit"));
            Assert.NotNull(exitButton);
            Assert.IsTrue(exitButton.interactable);
            Assert.IsTrue(inputBlocked);

            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, exitButton);
            yield return null;

            EventBus.Unsubscribe(onCompleted);
            EventBus.Unsubscribe(onInputBlock);

            Assert.AreEqual(1, completedCount);
            Assert.AreEqual(2, inputBlockEvents);
            Assert.IsFalse(inputBlocked);
            Assert.IsTrue(node.IsVisited);
            Assert.IsFalse(canvas.activeSelf);
        }

        [UnityTest]
        public IEnumerator RestExitButtonIsRaycastClickableAndCompletesNode()
        {
            var node = CreateSelectedNode(NodeType.Rest);
            CreateOverlayHost();

            int completedCount = 0;
            System.Action<NodeCompletedEvent> onCompleted = _ => completedCount++;
            EventBus.Subscribe(onCompleted);

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Rest, Node = node });
            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            var exitButton = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("node.exit"));
            Assert.NotNull(exitButton);

            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, exitButton);
            yield return null;

            EventBus.Unsubscribe(onCompleted);

            Assert.AreEqual(1, completedCount);
            Assert.IsTrue(node.IsVisited);
            Assert.IsFalse(canvas.activeSelf);
        }

        [UnityTest]
        public IEnumerator RestUpgradeAppliesPickedModifierCompletesNodeAndUnblocksInput()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            LocalizationManager.SetLanguage("en");

            var skill = CreateSkill("Rest Strike");
            var modifier = ScriptableObject.CreateInstance<Mod_DamageFlat>();
            modifier.Description = "Rest Damage +2";
            modifier.Rarity = ModifierRarity.Common;
            modifier.ApplicableTo = SkillCategoryFlags.Attack;
            modifier.Amount = 2;
            var library = ScriptableObject.CreateInstance<ModifierLibrary>();
            SetPrivateField(library, "_manualModifiers", new SkillModifierData[] { modifier });
            SetPrivateField(library, "_cache", new SkillModifierData[] { modifier });

            RunManager.StartRun(maxHp: 80, seed: 314159, startingSkills: new[] { skill });
            var node = FirstAvailableNode();
            node.Type = NodeType.Rest;
            if (node.NextCols.Count == 0)
                node.NextCols.Add(0);
            RunManager.SelectNode(node);

            var overlay = CreateOverlayHost();
            SetPrivateField(overlay, "_modifierLibrary", library);

            int completedCount = 0;
            bool inputBlocked = false;
            System.Action<NodeCompletedEvent> onCompleted = _ => completedCount++;
            System.Action<GameplayInputBlockChangedEvent> onInputBlock = evt =>
            {
                if (evt.Source == "NodeOverlay")
                    inputBlocked = evt.IsBlocked;
            };
            EventBus.Subscribe(onCompleted);
            EventBus.Subscribe(onInputBlock);

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Rest, Node = node });
            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            Assert.NotNull(canvas);
            Assert.IsTrue(inputBlocked);

            var upgradeButton = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("node.rest.upgrade_option"));
            Assert.NotNull(upgradeButton);
            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, upgradeButton);
            yield return null;

            var skillButton = UiSmokeTestDriver.FindButtonByText(canvas, skill.SkillName);
            Assert.NotNull(skillButton);
            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, skillButton);
            yield return null;

            var modifierButton = UiSmokeTestDriver.FindButtonByText(canvas, modifier.Description);
            Assert.NotNull(modifierButton);
            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, modifierButton);
            yield return null;

            EventBus.Unsubscribe(onCompleted);
            EventBus.Unsubscribe(onInputBlock);

            Assert.That(RunState.GetModifiers(skill), Has.Some.SameAs(modifier));
            Assert.AreEqual(1, completedCount);
            Assert.IsTrue(node.IsVisited);
            Assert.IsFalse(canvas.activeSelf);
            Assert.IsFalse(inputBlocked);

            Object.DestroyImmediate(library);
            Object.DestroyImmediate(modifier);
            Object.DestroyImmediate(skill);
        }

        [UnityTest]
        public IEnumerator RestUpgradeWithoutCompatibleModifiersCanExitAndUnblockInput()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            LocalizationManager.SetLanguage("en");

            var skill = CreateSkill("Rest Strike");
            var incompatibleModifier = ScriptableObject.CreateInstance<Mod_DamageFlat>();
            incompatibleModifier.Description = "Defense Only";
            incompatibleModifier.Rarity = ModifierRarity.Common;
            incompatibleModifier.ApplicableTo = SkillCategoryFlags.Defense;
            incompatibleModifier.Amount = 2;
            var library = ScriptableObject.CreateInstance<ModifierLibrary>();
            SetPrivateField(library, "_manualModifiers", new SkillModifierData[] { incompatibleModifier });
            SetPrivateField(library, "_cache", new SkillModifierData[] { incompatibleModifier });

            RunManager.StartRun(maxHp: 80, seed: 271828, startingSkills: new[] { skill });
            var node = FirstAvailableNode();
            node.Type = NodeType.Rest;
            if (node.NextCols.Count == 0)
                node.NextCols.Add(0);
            RunManager.SelectNode(node);

            var overlay = CreateOverlayHost();
            SetPrivateField(overlay, "_modifierLibrary", library);

            int completedCount = 0;
            bool inputBlocked = false;
            System.Action<NodeCompletedEvent> onCompleted = _ => completedCount++;
            System.Action<GameplayInputBlockChangedEvent> onInputBlock = evt =>
            {
                if (evt.Source == "NodeOverlay")
                    inputBlocked = evt.IsBlocked;
            };
            EventBus.Subscribe(onCompleted);
            EventBus.Subscribe(onInputBlock);

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Rest, Node = node });
            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            var upgradeButton = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("node.rest.upgrade_option"));
            Assert.NotNull(upgradeButton);
            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, upgradeButton);
            yield return null;

            var skillButton = UiSmokeTestDriver.FindButtonByText(canvas, skill.SkillName);
            Assert.NotNull(skillButton);
            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, skillButton);
            yield return null;

            var missingLabel = UiSmokeTestDriver.FindTextByText(canvas, LocalizationManager.Get("node.rest.no_modifiers"));
            Assert.NotNull(missingLabel);
            Assert.IsNull(UiSmokeTestDriver.FindButtonByText(canvas, incompatibleModifier.Description));

            var exitButton = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("node.exit"));
            Assert.NotNull(exitButton);
            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, exitButton);
            yield return null;

            EventBus.Unsubscribe(onCompleted);
            EventBus.Unsubscribe(onInputBlock);

            Assert.That(RunState.GetModifiers(skill), Is.Empty);
            Assert.AreEqual(1, completedCount);
            Assert.IsTrue(node.IsVisited);
            Assert.IsFalse(canvas.activeSelf);
            Assert.IsFalse(inputBlocked);

            Object.DestroyImmediate(library);
            Object.DestroyImmediate(incompatibleModifier);
            Object.DestroyImmediate(skill);
        }

        [UnityTest]
        public IEnumerator EventFallbackRefuseButtonIsRaycastClickableAndCompletesNode()
        {
            var node = CreateSelectedNode(NodeType.Event);
            node.EventData = null;
            CreateOverlayHost();

            int completedCount = 0;
            System.Action<NodeCompletedEvent> onCompleted = _ => completedCount++;
            EventBus.Subscribe(onCompleted);

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Event, Node = node });
            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            var refuseButton = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("node.event.refuse"));
            Assert.NotNull(refuseButton);

            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, refuseButton);
            yield return null;

            EventBus.Unsubscribe(onCompleted);

            Assert.AreEqual(1, completedCount);
            Assert.IsTrue(node.IsVisited);
            Assert.IsFalse(canvas.activeSelf);
        }

        [UnityTest]
        public IEnumerator EventDataUsesLocalizationKeysWithLiteralFallbackCompatibility()
        {
            var node = CreateSelectedNode(NodeType.Event);
            var eventData = ScriptableObject.CreateInstance<EventData>();
            eventData.Title = "Literal Event Title";
            eventData.TitleKey = "node.event.title";
            eventData.Description = "Literal Event Description";
            eventData.DescriptionKey = "node.event.merchant_desc";
            eventData.Choices = new[]
            {
                new EventData.EventChoice
                {
                    Label = "Literal Refuse",
                    LabelKey = "node.event.refuse",
                    OutcomeType = EventOutcomeType.None,
                },
            };
            node.EventData = eventData;
            CreateOverlayHost();

            int completedCount = 0;
            System.Action<NodeCompletedEvent> onCompleted = _ => completedCount++;
            EventBus.Subscribe(onCompleted);

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Event, Node = node });
            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            Assert.NotNull(UiSmokeTestDriver.FindTextByText(canvas, LocalizationManager.Get("node.event.title")));
            Assert.NotNull(UiSmokeTestDriver.FindTextByText(canvas, LocalizationManager.Get("node.event.merchant_desc")));
            Assert.IsNull(UiSmokeTestDriver.FindButtonByText(canvas, "Literal Refuse"));

            var refuseButton = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("node.event.refuse"));
            Assert.NotNull(refuseButton);
            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, refuseButton);
            yield return null;

            EventBus.Unsubscribe(onCompleted);

            Assert.AreEqual(1, completedCount);
            Assert.IsTrue(node.IsVisited);

            Object.DestroyImmediate(eventData);
        }

        [UnityTest]
        public IEnumerator EventGiveRandomRelicUsesInjectedRelicLibrary()
        {
            var node = CreateSelectedNode(NodeType.Event);
            var relic = ScriptableObject.CreateInstance<RelicData>();
            relic.name = "InjectedEventRelic";
            relic.RelicName = "Injected Event Relic";
            relic.Rarity = RelicRarity.Common;
            var library = ScriptableObject.CreateInstance<RelicLibrary>();
            library.Relics = new[] { relic };
            var eventData = ScriptableObject.CreateInstance<EventData>();
            eventData.Title = "Library Event";
            eventData.Choices = new[]
            {
                new EventData.EventChoice
                {
                    Label = "Take relic",
                    OutcomeType = EventOutcomeType.GiveRandomRelic,
                },
            };
            node.EventData = eventData;
            var overlay = CreateOverlayHost();
            SetPrivateField(overlay, "_relicLibrary", library);

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Event, Node = node });
            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            var choiceButton = UiSmokeTestDriver.FindButtonByText(canvas, "Take relic");
            Assert.NotNull(choiceButton);

            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, choiceButton);
            yield return null;

            Assert.That(RelicManager.OwnedRelics, Has.Some.SameAs(relic));
            Assert.IsTrue(node.IsVisited);

            Object.DestroyImmediate(eventData);
            Object.DestroyImmediate(library);
            Object.DestroyImmediate(relic);
        }

        [UnityTest]
        public IEnumerator EventGiveRandomSkillSkipsRewardUnlockedSkills()
        {
            var node = CreateSelectedNode(NodeType.Event);
            var unlockedSkill = CreateSkill("Unlocked Event Skill");
            var availableSkill = CreateSkill("Available Event Skill");
            var catalog = ScriptableObject.CreateInstance<SaveCatalog>();
            catalog.Skills = new[] { unlockedSkill, availableSkill };
            RunState.UnlockSkill(unlockedSkill);

            var eventData = ScriptableObject.CreateInstance<EventData>();
            eventData.Title = "Skill Event";
            eventData.Choices = new[]
            {
                new EventData.EventChoice
                {
                    Label = "Take skill",
                    OutcomeType = EventOutcomeType.GiveRandomSkill,
                },
            };
            node.EventData = eventData;
            var overlay = CreateOverlayHost();
            SetPrivateField(overlay, "_saveCatalog", catalog);

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Event, Node = node });
            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            var choiceButton = UiSmokeTestDriver.FindButtonByText(canvas, "Take skill");
            Assert.NotNull(choiceButton);

            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, choiceButton);
            yield return null;

            Assert.That(RunManager.PlayerSkills, Has.Some.SameAs(availableSkill));
            Assert.That(RunManager.PlayerSkills, Has.None.SameAs(unlockedSkill));
            Assert.IsTrue(node.IsVisited);

            Object.DestroyImmediate(eventData);
            Object.DestroyImmediate(catalog);
            Object.DestroyImmediate(availableSkill);
            Object.DestroyImmediate(unlockedSkill);
        }

        private static NodeOverlayManager CreateOverlayHost()
        {
            LocalizationManager.SetLanguage("en");

            UiSmokeTestDriver.EnsureEventSystem("NodeOverlaySmokeEventSystem");

            var host = new GameObject("NodeOverlaySmokeTestHost");
            return host.AddComponent<NodeOverlayManager>();
        }

        private static MapNode CreateSelectedNode(NodeType type)
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunManager.StartRun(maxHp: 80, seed: 314159);

            var node = FirstAvailableNode();
            node.Type = type;
            if (node.NextCols.Count == 0)
                node.NextCols.Add(0);

            RunManager.SelectNode(node);
            return node;
        }

        private static MapNode FirstAvailableNode()
        {
            foreach (var node in RunManager.AvailableNodes)
                return node;
            Assert.Fail("Run has no available node.");
            return null;
        }

        private static SkillData CreateSkill(string name)
        {
            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.name = name;
            skill.SkillName = name;
            skill.Category = SkillCategory.Attack;
            return skill;
        }

        private static void SetPrivateField<T>(object target, string name, T value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            field.SetValue(target, value);
        }

    }
}
