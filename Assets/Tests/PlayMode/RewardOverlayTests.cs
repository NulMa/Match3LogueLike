using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;
using Match3.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Match3.Tests
{
    public class RewardOverlayTests
    {
        [TearDown]
        public void TearDown()
        {
            SetGameFlowControllerInstance(null);
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            DestroyIfFound("RelicRewardUITestHost");
            DestroyIfFound("RelicRewardCanvas");
            DestroyIfFound("ModifierRewardUITestHost");
            DestroyIfFound("GameFlowRewardCandidateHost");
            DestroyIfFound("RewardOverlayTestAudioListener");
            DestroyIfFound("RewardOverlayTestEventSystem");
        }

        [UnityTest]
        public IEnumerator RelicRewardCanvasIsSceneScopedAndOwnedByComponent()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();

            var host = new GameObject("RelicRewardUITestHost");
            host.AddComponent<RelicRewardUI>();

            yield return null;

            EventBus.Emit(new ShowRelicRewardEvent
            {
                Choices = new[] { CreateRelic("Test Relic") },
                GoldEarned = 12,
            });

            yield return null;

            var canvas = FindRelicRewardCanvas(host);

            Assert.NotNull(canvas);
            Assert.IsFalse(canvas.transform.IsChildOf(host.transform));
            Assert.AreEqual(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), canvas.scene);
            Assert.IsTrue(canvas.activeInHierarchy);
            Assert.Greater(canvas.GetComponent<Canvas>().sortingOrder, 28);

            var card = FindChildByName(canvas.transform, "Card");
            Assert.NotNull(card);
            Assert.NotNull(card.GetComponent<Outline>());

            var descObject = FindChildByName(canvas.transform, "Desc");
            Assert.NotNull(descObject);
            var desc = descObject.GetComponent<TextMeshProUGUI>();
            Assert.NotNull(desc);
            Assert.IsTrue(desc.enableAutoSizing);
            Assert.AreEqual(TextWrappingModes.Normal, desc.textWrappingMode);
            Assert.AreEqual(0f, desc.outlineWidth);
            Assert.AreEqual(FontStyles.Bold, desc.fontStyle);
            Assert.GreaterOrEqual(desc.fontSizeMax, 24f);

            var continueButton = FindChildByName(canvas.transform, "ContinueBtn");
            Assert.NotNull(continueButton);
            Assert.NotNull(continueButton.GetComponent<Outline>());
            var continueLabel = continueButton.GetComponentInChildren<TextMeshProUGUI>(true);
            Assert.NotNull(continueLabel);
            Assert.IsTrue(continueLabel.enableAutoSizing);
            Assert.AreEqual(0f, continueLabel.outlineWidth);
            Assert.AreEqual(FontStyles.Bold, continueLabel.fontStyle);
            Assert.GreaterOrEqual(continueLabel.fontSizeMax, 34f);

            Object.DestroyImmediate(host);
            yield return null;

            Assert.IsNull(UiSmokeTestDriver.FindByName("RelicRewardCanvas"));
        }

        [UnityTest]
        public IEnumerator RelicRewardChoiceRaycastClickEmitsRelicAndHidesOverlay()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();
            UiSmokeTestDriver.EnsureEventSystem("RewardOverlayTestEventSystem");

            var host = new GameObject("RelicRewardUITestHost");
            host.AddComponent<RelicRewardUI>();
            var relic = CreateRelic("Choice Relic");

            RelicData acquiredRelic = null;
            int acquiredGold = -1;
            System.Action<RelicAcquiredEvent> onAcquired = evt =>
            {
                acquiredRelic = evt.Relic;
                acquiredGold = evt.GoldEarned;
            };
            EventBus.Subscribe(onAcquired);

            yield return null;

            EventBus.Emit(new ShowRelicRewardEvent
            {
                Choices = new[] { relic },
                GoldEarned = 19,
            });

            yield return null;

            var canvas = FindRelicRewardCanvas(host);
            Assert.NotNull(canvas);
            string common = LocalizationManager.Get("rarity.common");
            string label = LocalizationManager.Get("relic_reward.rarity_label", common, relic.RelicName);
            var choiceButton = UiSmokeTestDriver.FindButtonByText(canvas, label);
            Assert.NotNull(choiceButton);

            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, choiceButton);
            yield return null;

            EventBus.Unsubscribe(onAcquired);
            Assert.AreSame(relic, acquiredRelic);
            Assert.AreEqual(19, acquiredGold);
            Assert.IsFalse(canvas.activeSelf);

            Object.Destroy(relic);
        }

        [UnityTest]
        public IEnumerator RelicRewardSkipRaycastClickEmitsGoldOnlyAndHidesOverlay()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();
            UiSmokeTestDriver.EnsureEventSystem("RewardOverlayTestEventSystem");

            var host = new GameObject("RelicRewardUITestHost");
            host.AddComponent<RelicRewardUI>();
            var relic = CreateRelic("Skipped Relic");

            RelicData acquiredRelic = relic;
            int acquiredGold = -1;
            System.Action<RelicAcquiredEvent> onAcquired = evt =>
            {
                acquiredRelic = evt.Relic;
                acquiredGold = evt.GoldEarned;
            };
            EventBus.Subscribe(onAcquired);

            yield return null;

            EventBus.Emit(new ShowRelicRewardEvent
            {
                Choices = new[] { relic },
                GoldEarned = 23,
            });

            yield return null;

            var canvas = FindRelicRewardCanvas(host);
            Assert.NotNull(canvas);
            var skipButton = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("relic_reward.no_reward"));
            Assert.NotNull(skipButton);

            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, skipButton);
            yield return null;

            EventBus.Unsubscribe(onAcquired);
            Assert.Null(acquiredRelic);
            Assert.AreEqual(23, acquiredGold);
            Assert.IsFalse(canvas.activeSelf);

            Object.Destroy(relic);
        }

        [UnityTest]
        public IEnumerator ModifierRewardCompletesWhenNoSkillChoicesExist()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();

            var ui = CreateModifierRewardUi(out var canvasGroup, out _, out _);
            SetPrivateField(ui, "_unlockableSkills", System.Array.Empty<SkillData>());

            int selectedCount = 0;
            System.Action<ModifierSelectedEvent> onSelected = _ => selectedCount++;
            EventBus.Subscribe(onSelected);

            EventBus.Emit(new RunEndEvent { IsVictory = true, GoldEarned = 4, PlayerHpRemaining = 30 });

            yield return null;
            EventBus.Unsubscribe(onSelected);

            Assert.AreEqual(1, selectedCount);
            Assert.AreEqual(0f, canvasGroup.alpha);
            Assert.IsFalse(canvasGroup.interactable);
            Assert.IsFalse(canvasGroup.blocksRaycasts);
            Assert.IsFalse(canvasGroup.GetComponent<Image>().enabled);
        }

        [UnityTest]
        public IEnumerator ModifierRewardUsesLocalizedUpgradeLabel()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();

            var ui = CreateModifierRewardUi(out _, out _, out var skillRoot);
            SetPrivateField(ui, "_unlockableSkills", System.Array.Empty<SkillData>());

            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.SkillName = "Strike";

            EventBus.Emit(new SkillsReadyEvent
            {
                Skills = new List<SkillInstance> { new SkillInstance(skill) },
            });
            EventBus.Emit(new RunEndEvent { IsVictory = true, GoldEarned = 4, PlayerHpRemaining = 30 });

            yield return null;

            var labels = skillRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
            Assert.That(labels, Has.Some.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.upgrade_skill", "Strike")));

            Object.Destroy(skill);
        }

        [UnityTest]
        public IEnumerator ModifierRewardUnlockChoiceUnlocksSkillAndHidesOverlay()
        {
            EventBus.Clear();
            RunState.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();

            var ui = CreateModifierRewardUi(out var canvasGroup, out _, out var skillRoot);
            var unlockSkill = ScriptableObject.CreateInstance<SkillData>();
            unlockSkill.SkillName = "Spark";
            SetPrivateField(ui, "_unlockableSkills", new[] { unlockSkill });

            int selectedCount = 0;
            System.Action<ModifierSelectedEvent> onSelected = _ => selectedCount++;
            EventBus.Subscribe(onSelected);

            EventBus.Emit(new RunEndEvent { IsVictory = true, GoldEarned = 4, PlayerHpRemaining = 30 });

            yield return null;

            var choice = skillRoot.GetComponentInChildren<Button>(true);
            Assert.NotNull(choice);
            choice.onClick.Invoke();

            yield return null;
            EventBus.Unsubscribe(onSelected);

            Assert.IsTrue(RunState.IsUnlocked(unlockSkill));
            Assert.AreEqual(1, selectedCount);
            Assert.AreEqual(0f, canvasGroup.alpha);
            Assert.IsFalse(canvasGroup.interactable);
            Assert.IsFalse(canvasGroup.blocksRaycasts);
            Assert.IsFalse(canvasGroup.GetComponent<Image>().enabled);

            Object.Destroy(unlockSkill);
        }

        [UnityTest]
        public IEnumerator ModifierRewardUnlockChoicesSkipOwnedAndAlreadyUnlockedSkills()
        {
            EventBus.Clear();
            RunState.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();

            var ui = CreateModifierRewardUi(out _, out _, out var skillRoot);
            var ownedSkill = ScriptableObject.CreateInstance<SkillData>();
            ownedSkill.SkillName = "Owned";
            var unlockedSkill = ScriptableObject.CreateInstance<SkillData>();
            unlockedSkill.SkillName = "Unlocked";
            var availableSkill = ScriptableObject.CreateInstance<SkillData>();
            availableSkill.SkillName = "Available";

            RunState.UnlockSkill(unlockedSkill);
            SetPrivateField(ui, "_unlockableSkills", new[] { ownedSkill, unlockedSkill, availableSkill, availableSkill });

            EventBus.Emit(new SkillsReadyEvent
            {
                Skills = new List<SkillInstance> { new SkillInstance(ownedSkill) },
            });
            EventBus.Emit(new RunEndEvent { IsVictory = true, GoldEarned = 4, PlayerHpRemaining = 30 });

            yield return null;

            var labels = skillRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
            Assert.That(labels, Has.Some.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.upgrade_skill", "Owned")));
            Assert.That(labels, Has.Some.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "Available")));
            Assert.AreEqual(1, CountLabels(labels, LocalizationManager.Get("modifier_reward.unlock_skill", "Available")));
            Assert.That(labels, Has.None.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "Owned")));
            Assert.That(labels, Has.None.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "Unlocked")));

            Object.Destroy(availableSkill);
            Object.Destroy(unlockedSkill);
            Object.Destroy(ownedSkill);
        }

        [UnityTest]
        public IEnumerator ModifierRewardUsesInjectedUnlockCandidatesOverInspectorCandidates()
        {
            EventBus.Clear();
            RunState.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();

            var ui = CreateModifierRewardUi(out _, out _, out var skillRoot);
            var inspectorSkill = ScriptableObject.CreateInstance<SkillData>();
            inspectorSkill.SkillName = "Inspector";
            var injectedSkill = ScriptableObject.CreateInstance<SkillData>();
            injectedSkill.SkillName = "Injected";
            SetPrivateField(ui, "_unlockableSkills", new[] { inspectorSkill });

            EventBus.Emit(new ModifierRewardCandidatesEvent
            {
                UnlockableSkills = new[] { injectedSkill },
            });
            EventBus.Emit(new RunEndEvent { IsVictory = true, GoldEarned = 4, PlayerHpRemaining = 30 });

            yield return null;

            var labels = skillRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
            Assert.That(labels, Has.Some.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "Injected")));
            Assert.That(labels, Has.None.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "Inspector")));

            Object.Destroy(injectedSkill);
            Object.Destroy(inspectorSkill);
        }

        [UnityTest]
        public IEnumerator ModifierRewardInjectedUnlockCandidatesAreConsumedAfterDisplay()
        {
            EventBus.Clear();
            RunState.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();

            var ui = CreateModifierRewardUi(out _, out _, out var skillRoot);
            var inspectorSkill = ScriptableObject.CreateInstance<SkillData>();
            inspectorSkill.SkillName = "Inspector";
            var injectedSkill = ScriptableObject.CreateInstance<SkillData>();
            injectedSkill.SkillName = "Injected";
            SetPrivateField(ui, "_unlockableSkills", new[] { inspectorSkill });

            EventBus.Emit(new ModifierRewardCandidatesEvent
            {
                UnlockableSkills = new[] { injectedSkill },
            });
            EventBus.Emit(new RunEndEvent { IsVictory = true, GoldEarned = 4, PlayerHpRemaining = 30 });

            yield return null;

            var firstLabels = skillRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
            Assert.That(firstLabels, Has.Some.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "Injected")));
            Assert.That(firstLabels, Has.None.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "Inspector")));

            EventBus.Emit(new RunEndEvent { IsVictory = true, GoldEarned = 4, PlayerHpRemaining = 30 });

            yield return null;

            var secondLabels = skillRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
            Assert.That(secondLabels, Has.Some.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "Inspector")));
            Assert.That(secondLabels, Has.None.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "Injected")));

            Object.Destroy(injectedSkill);
            Object.Destroy(inspectorSkill);
        }

        [UnityTest]
        public IEnumerator GameFlowEmitsCatalogUnlockCandidatesBeforeModifierRewardShows()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();
            SetGameFlowControllerInstance(null);

            var ownedSkill = ScriptableObject.CreateInstance<SkillData>();
            ownedSkill.SkillName = "Owned";
            var unlockedSkill = ScriptableObject.CreateInstance<SkillData>();
            unlockedSkill.SkillName = "Unlocked";
            var firstCandidate = ScriptableObject.CreateInstance<SkillData>();
            firstCandidate.SkillName = "First Candidate";
            var secondCandidate = ScriptableObject.CreateInstance<SkillData>();
            secondCandidate.SkillName = "Second Candidate";
            var catalog = ScriptableObject.CreateInstance<SaveCatalog>();
            catalog.Skills = new[] { ownedSkill, unlockedSkill, firstCandidate, secondCandidate };

            var gameFlowHost = new GameObject("GameFlowRewardCandidateHost");
            var gameFlow = gameFlowHost.AddComponent<GameFlowController>();
            SetPrivateField(gameFlow, "_saveCatalog", catalog);

            RunManager.StartRun(maxHp: 80, seed: 97531, startingSkills: new[] { ownedSkill });
            RunState.UnlockSkill(unlockedSkill);

            var ui = CreateModifierRewardUi(out _, out _, out var skillRoot);
            SetPrivateField(ui, "_unlockableSkills", System.Array.Empty<SkillData>());

            EventBus.Emit(new RunEndEvent { IsVictory = true, GoldEarned = 4, PlayerHpRemaining = 30 });

            yield return null;

            var labels = skillRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
            Assert.That(labels, Has.Some.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "First Candidate")));
            Assert.That(labels, Has.Some.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "Second Candidate")));
            Assert.That(labels, Has.None.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "Owned")));
            Assert.That(labels, Has.None.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "Unlocked")));

            Object.Destroy(catalog);
            Object.Destroy(secondCandidate);
            Object.Destroy(firstCandidate);
            Object.Destroy(unlockedSkill);
            Object.Destroy(ownedSkill);
        }

        [UnityTest]
        public IEnumerator GameFlowCatalogUnlockCandidatesDoNotDependOnSubscriptionOrder()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();
            SetGameFlowControllerInstance(null);

            var inspectorSkill = ScriptableObject.CreateInstance<SkillData>();
            inspectorSkill.SkillName = "Inspector";
            var catalogSkill = ScriptableObject.CreateInstance<SkillData>();
            catalogSkill.SkillName = "Catalog";
            var catalog = ScriptableObject.CreateInstance<SaveCatalog>();
            catalog.Skills = new[] { catalogSkill };

            var ui = CreateModifierRewardUi(out _, out _, out var skillRoot);
            SetPrivateField(ui, "_unlockableSkills", new[] { inspectorSkill });

            var gameFlowHost = new GameObject("GameFlowRewardCandidateHost");
            var gameFlow = gameFlowHost.AddComponent<GameFlowController>();
            SetPrivateField(gameFlow, "_saveCatalog", catalog);

            RunManager.StartRun(maxHp: 80, seed: 13531, startingSkills: System.Array.Empty<SkillData>());

            EventBus.Emit(new RunEndEvent { IsVictory = true, GoldEarned = 4, PlayerHpRemaining = 30 });

            yield return null;

            var labels = skillRoot.GetComponentsInChildren<TextMeshProUGUI>(true);
            Assert.That(labels, Has.Some.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "Catalog")));
            Assert.That(labels, Has.None.Matches<TextMeshProUGUI>(
                label => label.text == LocalizationManager.Get("modifier_reward.unlock_skill", "Inspector")));

            Object.Destroy(catalog);
            Object.Destroy(catalogSkill);
            Object.Destroy(inspectorSkill);
        }

        [UnityTest]
        public IEnumerator GameFlowCompletesCombatRewardOnceAfterModifierSelection()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();
            SetGameFlowControllerInstance(null);

            RunManager.StartRun(maxHp: 80, seed: 13579, startingSkills: System.Array.Empty<SkillData>());
            var node = FirstAvailableNode();
            node.Type = NodeType.Combat;
            if (node.NextCols.Count == 0)
                node.NextCols.Add(0);
            RunManager.SelectNode(node);

            var gameFlowHost = new GameObject("GameFlowRewardCandidateHost");
            gameFlowHost.AddComponent<GameFlowController>();

            int completedCount = 0;
            int relicRewardCount = 0;
            System.Action<NodeCompletedEvent> onCompleted = _ => completedCount++;
            System.Action<ShowRelicRewardEvent> onRelicReward = _ => relicRewardCount++;
            EventBus.Subscribe(onCompleted);
            EventBus.Subscribe(onRelicReward);

            EventBus.Emit(new RunEndEvent { IsVictory = true, GoldEarned = 11, PlayerHpRemaining = 37 });

            yield return null;

            Assert.AreEqual(0, completedCount);
            Assert.IsFalse(node.IsVisited);

            EventBus.Emit(new ModifierSelectedEvent());

            yield return null;

            Assert.AreEqual(1, completedCount);
            Assert.AreEqual(0, relicRewardCount);
            Assert.IsTrue(node.IsVisited);
            Assert.AreEqual(37, RunManager.CurrentHp);
            Assert.AreEqual(11, RunManager.Gold);

            EventBus.Emit(new RelicAcquiredEvent { Relic = null, GoldEarned = 11 });

            yield return null;

            EventBus.Unsubscribe(onCompleted);
            EventBus.Unsubscribe(onRelicReward);

            Assert.AreEqual(1, completedCount);
            Assert.AreEqual(11, RunManager.Gold);
        }

        [UnityTest]
        public IEnumerator GameFlowEliteRewardWaitsForRelicAndConsumesCompletionOnce()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();
            SetGameFlowControllerInstance(null);

            RunManager.StartRun(maxHp: 80, seed: 24680, startingSkills: System.Array.Empty<SkillData>());
            var node = FirstAvailableNode();
            node.Type = NodeType.Elite;
            if (node.NextCols.Count == 0)
                node.NextCols.Add(0);
            RunManager.SelectNode(node);

            var relic = CreateRelic("Elite Flow Relic");
            var library = ScriptableObject.CreateInstance<RelicLibrary>();
            library.Relics = new[] { relic };

            var gameFlowHost = new GameObject("GameFlowRewardCandidateHost");
            var gameFlow = gameFlowHost.AddComponent<GameFlowController>();
            SetPrivateField(gameFlow, "_relicLibrary", library);

            int completedCount = 0;
            int relicRewardCount = 0;
            ShowRelicRewardEvent relicReward = default;
            System.Action<NodeCompletedEvent> onCompleted = _ => completedCount++;
            System.Action<ShowRelicRewardEvent> onRelicReward = evt =>
            {
                relicReward = evt;
                relicRewardCount++;
            };
            EventBus.Subscribe(onCompleted);
            EventBus.Subscribe(onRelicReward);

            EventBus.Emit(new RunEndEvent { IsVictory = true, GoldEarned = 17, PlayerHpRemaining = 42 });

            yield return null;

            EventBus.Emit(new ModifierSelectedEvent());

            yield return null;

            Assert.AreEqual(0, completedCount);
            Assert.IsFalse(node.IsVisited);
            Assert.AreEqual(1, relicRewardCount);
            Assert.NotNull(relicReward.Choices);
            Assert.That(relicReward.Choices, Has.Some.SameAs(relic));
            Assert.AreEqual(17, relicReward.GoldEarned);

            EventBus.Emit(new RelicAcquiredEvent { Relic = relic, GoldEarned = 17 });

            yield return null;

            Assert.AreEqual(1, completedCount);
            Assert.IsTrue(node.IsVisited);
            Assert.AreEqual(42, RunManager.CurrentHp);
            Assert.AreEqual(17, RunManager.Gold);
            Assert.That(RelicManager.OwnedRelics, Has.Some.SameAs(relic));

            EventBus.Emit(new RelicAcquiredEvent { Relic = relic, GoldEarned = 17 });

            yield return null;

            EventBus.Unsubscribe(onCompleted);
            EventBus.Unsubscribe(onRelicReward);

            Assert.AreEqual(1, completedCount);
            Assert.AreEqual(17, RunManager.Gold);

            Object.Destroy(library);
            Object.Destroy(relic);
        }

        [UnityTest]
        public IEnumerator GameFlowFinalBossRelicRewardCompletesRunWithoutRewardReentry()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();
            SetGameFlowControllerInstance(null);

            var relic = CreateRelic("Final Boss Flow Relic");
            var library = ScriptableObject.CreateInstance<RelicLibrary>();
            library.Relics = new[] { relic };

            var gameFlowHost = new GameObject("GameFlowRewardCandidateHost");
            var gameFlow = gameFlowHost.AddComponent<GameFlowController>();
            SetPrivateField(gameFlow, "_relicLibrary", library);

            RunManager.StartRun(maxHp: 80, seed: 86420, startingSkills: System.Array.Empty<SkillData>());
            RunManager.RestoreAct(2);
            var node = RunManager.Acts[2].Nodes[ActMap.BOSS_ROW][0];
            RunManager.RestoreCurrentNode(node);

            CreateModifierRewardUi(out _, out _, out _);

            int runEndCount = 0;
            int runCompletedCount = 0;
            int relicRewardCount = 0;
            System.Action<RunEndEvent> onRunEnd = _ => runEndCount++;
            System.Action<RunCompletedEvent> onRunCompleted = _ => runCompletedCount++;
            System.Action<ShowRelicRewardEvent> onRelicReward = _ => relicRewardCount++;
            EventBus.Subscribe(onRunEnd);
            EventBus.Subscribe(onRunCompleted);
            EventBus.Subscribe(onRelicReward);

            EventBus.Emit(new RunEndEvent { IsVictory = true, GoldEarned = 21, PlayerHpRemaining = 45 });

            yield return null;

            Assert.AreEqual(1, runEndCount);

            EventBus.Emit(new ModifierSelectedEvent());

            yield return null;

            Assert.AreEqual(1, relicRewardCount);
            Assert.AreEqual(0, runCompletedCount);
            Assert.IsFalse(node.IsVisited);

            EventBus.Emit(new RelicAcquiredEvent { Relic = relic, GoldEarned = 21 });

            yield return null;

            EventBus.Unsubscribe(onRunEnd);
            EventBus.Unsubscribe(onRunCompleted);
            EventBus.Unsubscribe(onRelicReward);

            Assert.AreEqual(1, runEndCount);
            Assert.AreEqual(1, relicRewardCount);
            Assert.AreEqual(1, runCompletedCount);
            Assert.IsTrue(node.IsVisited);
            Assert.AreEqual(45, RunManager.CurrentHp);
            Assert.AreEqual(21, RunManager.Gold);
            Assert.That(RelicManager.OwnedRelics, Has.Some.SameAs(relic));

            Object.Destroy(library);
            Object.Destroy(relic);
        }

        [Test]
        public void GameFlowModifierRewardCandidatesUseConfiguredUnlockChoiceCount()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            SetGameFlowControllerInstance(null);

            var firstCandidate = ScriptableObject.CreateInstance<SkillData>();
            firstCandidate.SkillName = "First Candidate";
            var secondCandidate = ScriptableObject.CreateInstance<SkillData>();
            secondCandidate.SkillName = "Second Candidate";
            var catalog = ScriptableObject.CreateInstance<SaveCatalog>();
            catalog.Skills = new[] { firstCandidate, secondCandidate };
            var config = ScriptableObject.CreateInstance<ModifierDropConfig>();
            config.UnlockSkillChoiceCount = 1;

            var gameFlowHost = new GameObject("GameFlowRewardCandidateHost");
            var gameFlow = gameFlowHost.AddComponent<GameFlowController>();
            SetPrivateField(gameFlow, "_saveCatalog", catalog);
            SetPrivateField(gameFlow, "_modifierDropConfig", config);

            RunManager.StartRun(maxHp: 80, seed: 97531, startingSkills: System.Array.Empty<SkillData>());

            ModifierRewardCandidatesEvent received = default;
            bool wasReceived = false;
            System.Action<ModifierRewardCandidatesEvent> onCandidates = evt =>
            {
                received = evt;
                wasReceived = true;
            };
            EventBus.Subscribe(onCandidates);
            InvokePrivate(gameFlow, "EmitModifierRewardCandidates");
            EventBus.Unsubscribe(onCandidates);

            Assert.IsTrue(wasReceived);
            Assert.NotNull(received.UnlockableSkills);
            Assert.AreEqual(1, received.UnlockableSkills.Length);

            Object.Destroy(config);
            Object.Destroy(catalog);
            Object.Destroy(secondCandidate);
            Object.Destroy(firstCandidate);
        }

        [Test]
        public void GameFlowPickRelicsUsesInjectedRelicLibrary()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            SetGameFlowControllerInstance(null);

            var relic = CreateRelic("Injected Library Relic");
            var library = ScriptableObject.CreateInstance<RelicLibrary>();
            library.Relics = new[] { relic };

            var gameFlowHost = new GameObject("GameFlowRewardCandidateHost");
            var gameFlow = gameFlowHost.AddComponent<GameFlowController>();
            SetPrivateField(gameFlow, "_relicLibrary", library);

            var choices = InvokePrivate<RelicData[]>(gameFlow, "PickRelics", 12345);

            Assert.AreEqual(1, choices.Length);
            Assert.AreSame(relic, choices[0]);

            Object.Destroy(library);
            Object.Destroy(relic);
        }

        [Test]
        public void GameFlowPickRelicsUsesConfiguredRewardChoiceCount()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            SetGameFlowControllerInstance(null);

            var first = CreateRelic("First Configured Relic");
            var second = CreateRelic("Second Configured Relic");
            var third = CreateRelic("Third Configured Relic");
            var library = ScriptableObject.CreateInstance<RelicLibrary>();
            library.Relics = new[] { first, second, third };
            var config = ScriptableObject.CreateInstance<RelicDropConfig>();
            config.RewardChoiceCount = 2;

            var gameFlowHost = new GameObject("GameFlowRewardCandidateHost");
            var gameFlow = gameFlowHost.AddComponent<GameFlowController>();
            SetPrivateField(gameFlow, "_relicLibrary", library);
            SetPrivateField(gameFlow, "_relicDropConfig", config);

            var choices = InvokePrivate<RelicData[]>(gameFlow, "PickRelics", 12345);

            Assert.AreEqual(2, choices.Length);

            Object.Destroy(config);
            Object.Destroy(library);
            Object.Destroy(third);
            Object.Destroy(second);
            Object.Destroy(first);
        }

        [UnityTest]
        public IEnumerator ModifierRewardUpgradeChoiceAddsModifierToSkillAndRunState()
        {
            EventBus.Clear();
            RunState.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();

            var ui = CreateModifierRewardUi(out var canvasGroup, out var cardRoot, out var skillRoot);
            SetPrivateField(ui, "_unlockableSkills", System.Array.Empty<SkillData>());

            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.SkillName = "Strike";
            skill.Category = SkillCategory.Attack;
            var skillInstance = new SkillInstance(skill);

            var modifier = ScriptableObject.CreateInstance<Mod_DamageFlat>();
            modifier.Description = "Damage +2";
            modifier.Rarity = ModifierRarity.Common;
            modifier.ApplicableTo = SkillCategoryFlags.Attack;
            modifier.Amount = 2;

            var library = ScriptableObject.CreateInstance<ModifierLibrary>();
            SetPrivateField(library, "_manualModifiers", new SkillModifierData[] { modifier });
            SetPrivateField(library, "_cache", new SkillModifierData[] { modifier });
            SetPrivateField(ui, "_library", library);

            EventBus.Emit(new SkillsReadyEvent
            {
                Skills = new List<SkillInstance> { skillInstance },
            });
            EventBus.Emit(new RunEndEvent { IsVictory = true, GoldEarned = 4, PlayerHpRemaining = 30 });

            yield return null;

            var skillChoice = skillRoot.GetComponentInChildren<Button>(true);
            Assert.NotNull(skillChoice);
            skillChoice.onClick.Invoke();

            yield return null;

            Assert.IsFalse(skillRoot.gameObject.activeSelf);
            Assert.IsTrue(cardRoot.gameObject.activeSelf);

            var modifierChoice = cardRoot.GetComponentInChildren<Button>(true);
            Assert.NotNull(modifierChoice);
            modifierChoice.onClick.Invoke();

            yield return null;

            Assert.That(skillInstance.Modifiers, Has.Some.SameAs(modifier));
            Assert.That(RunState.GetModifiers(skill), Has.Some.SameAs(modifier));
            Assert.AreEqual(0f, canvasGroup.alpha);
            Assert.IsFalse(canvasGroup.interactable);
            Assert.IsFalse(canvasGroup.blocksRaycasts);
            Assert.IsFalse(canvasGroup.GetComponent<Image>().enabled);

            Object.Destroy(library);
            Object.Destroy(modifier);
            Object.Destroy(skill);
        }

        [UnityTest]
        public IEnumerator ModifierRewardUpgradeChoicesUseConfiguredChoiceCount()
        {
            EventBus.Clear();
            RunState.Clear();
            LocalizationManager.SetLanguage("en");
            EnsureAudioListener();

            var ui = CreateModifierRewardUi(out _, out var cardRoot, out var skillRoot);
            SetPrivateField(ui, "_unlockableSkills", System.Array.Empty<SkillData>());

            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.SkillName = "Strike";
            skill.Category = SkillCategory.Attack;

            var first = CreateModifier("Damage +1", 1);
            var second = CreateModifier("Damage +2", 2);
            var third = CreateModifier("Damage +3", 3);
            var library = ScriptableObject.CreateInstance<ModifierLibrary>();
            SetPrivateField(library, "_manualModifiers", new SkillModifierData[] { first, second, third });
            SetPrivateField(library, "_cache", new SkillModifierData[] { first, second, third });
            SetPrivateField(ui, "_library", library);

            var config = ScriptableObject.CreateInstance<ModifierDropConfig>();
            config.ModifierChoiceCount = 2;
            SetPrivateField(ui, "_dropConfig", config);

            EventBus.Emit(new SkillsReadyEvent
            {
                Skills = new List<SkillInstance> { new SkillInstance(skill) },
            });
            EventBus.Emit(new RunEndEvent { IsVictory = true, GoldEarned = 4, PlayerHpRemaining = 30 });

            yield return null;

            var skillChoice = skillRoot.GetComponentInChildren<Button>(true);
            Assert.NotNull(skillChoice);
            skillChoice.onClick.Invoke();

            yield return null;

            Assert.AreEqual(2, cardRoot.GetComponentsInChildren<Button>(true).Length);

            Object.Destroy(config);
            Object.Destroy(library);
            Object.Destroy(third);
            Object.Destroy(second);
            Object.Destroy(first);
            Object.Destroy(skill);
        }

        private static RelicData CreateRelic(string name)
        {
            var relic = ScriptableObject.CreateInstance<RelicData>();
            relic.RelicName = name;
            relic.Description = "Test relic description.";
            relic.Rarity = RelicRarity.Common;
            return relic;
        }

        private static Mod_DamageFlat CreateModifier(string description, int amount)
        {
            var modifier = ScriptableObject.CreateInstance<Mod_DamageFlat>();
            modifier.Description = description;
            modifier.Rarity = ModifierRarity.Common;
            modifier.ApplicableTo = SkillCategoryFlags.Attack;
            modifier.Amount = amount;
            return modifier;
        }

        private static GameObject FindRelicRewardCanvas(GameObject host)
        {
            foreach (var candidate in Object.FindObjectsByType<Canvas>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None))
            {
                if (candidate.gameObject.name == "RelicRewardCanvas")
                    return candidate.gameObject;
            }

            return null;
        }

        private static GameObject FindChildByName(Transform root, string name)
        {
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                if (transform.name == name)
                    return transform.gameObject;
            }

            return null;
        }

        private static ModifierRewardUI CreateModifierRewardUi(
            out CanvasGroup canvasGroup,
            out Transform cardRoot,
            out Transform skillRoot)
        {
            var host = new GameObject("ModifierRewardUITestHost");
            host.AddComponent<Image>();
            canvasGroup = host.AddComponent<CanvasGroup>();
            var ui = host.AddComponent<ModifierRewardUI>();

            var titleGo = CreateChild(host.transform, "Title");
            var title = titleGo.AddComponent<TextMeshProUGUI>();

            cardRoot = CreateChild(host.transform, "CardRoot").transform;
            skillRoot = CreateChild(host.transform, "SkillRoot").transform;

            SetPrivateField(ui, "_titleText", title);
            SetPrivateField(ui, "_cardRoot", cardRoot);
            SetPrivateField(ui, "_skillRoot", skillRoot);

            return ui;
        }

        private static GameObject CreateChild(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            return go;
        }

        private static MapNode FirstAvailableNode()
        {
            foreach (var node in RunManager.AvailableNodes)
                return node;
            Assert.Fail("Run has no available node.");
            return null;
        }

        private static void SetPrivateField<T>(object target, string name, T value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            field.SetValue(target, value);
        }

        private static T InvokePrivate<T>(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method, $"Missing private method {name}");
            return (T)method.Invoke(target, args);
        }

        private static void InvokePrivate(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method, $"Missing private method {name}");
            method.Invoke(target, args);
        }

        private static void SetGameFlowControllerInstance(GameFlowController instance)
        {
            var field = typeof(GameFlowController).GetField(
                "<Instance>k__BackingField",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(field);
            field.SetValue(null, instance);
        }

        private static int CountLabels(TextMeshProUGUI[] labels, string text)
        {
            int count = 0;
            for (int i = 0; i < labels.Length; i++)
                if (labels[i] != null && labels[i].text == text)
                    count++;
            return count;
        }

        private static void DestroyIfFound(string name)
        {
            var targets = new List<GameObject>();
            foreach (var transform in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (transform.name == name)
                    targets.Add(transform.gameObject);
            }

            foreach (var target in targets)
            {
                if (target != null)
                    Object.DestroyImmediate(target);
            }
        }

        private static void EnsureAudioListener()
        {
            if (Object.FindAnyObjectByType<AudioListener>() != null) return;

            var go = new GameObject("RewardOverlayTestAudioListener");
            go.AddComponent<AudioListener>();
        }
    }
}
