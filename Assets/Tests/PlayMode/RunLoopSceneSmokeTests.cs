using System.Collections;
using System.Reflection;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;
using Match3.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Match3.Tests
{
    public class RunLoopSceneSmokeTests
    {
        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            SetSceneLoaderBusy(false);
            SetStaticInstance<GameFlowController>(typeof(GameFlowController), null);
            SetStaticInstance<GameManager>(typeof(GameManager), null);
        }

        [UnityTest]
        public IEnumerator CombatVictoryRewardFlowReturnsToMapScene()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            LocalizationManager.SetLanguage("en");
            SetSceneLoaderBusy(false);

            yield return LoadScene(SceneLoader.MAP_SCREEN);
            yield return null;
            yield return null;

            Assert.AreEqual(SceneLoader.MAP_SCREEN, SceneManager.GetActiveScene().name);
            Assert.NotNull(GameFlowController.Instance);
            Assert.That(RunManager.AvailableNodes, Is.Not.Empty);

            var selectedNode = FirstAvailableNode();
            selectedNode.Type = NodeType.Combat;
            var mapCanvas = UiSmokeTestDriver.FindByName("MapCanvas");
            Assert.NotNull(mapCanvas);

            var nodeButton = FindButtonByName(mapCanvas, $"Node_{selectedNode.Row}_{selectedNode.Col}");
            Assert.NotNull(nodeButton);
            Assert.IsTrue(nodeButton.interactable);
            UiSmokeTestDriver.ClickThroughEventSystem(nodeButton);

            yield return WaitForActiveScene(SceneLoader.BATTLE_SCREEN, 180);
            yield return null;
            yield return null;

            EventBus.Emit(new RunEndEvent
            {
                IsVictory = true,
                GoldEarned = 11,
                PlayerHpRemaining = 42,
            });
            yield return null;

            var rewardPanel = UiSmokeTestDriver.FindByName("Panel - ModifierReward");
            Assert.NotNull(rewardPanel);
            Assert.IsTrue(rewardPanel.activeInHierarchy);

            for (int i = 0; i < 3 && SceneManager.GetActiveScene().name != SceneLoader.MAP_SCREEN; i++)
            {
                var button = FirstInteractableButton(rewardPanel);
                Assert.NotNull(button, "Reward flow should expose an interactable choice button.");
                UiSmokeTestDriver.ClickThroughEventSystem(button);
                yield return null;
                yield return null;
            }

            yield return WaitForActiveScene(SceneLoader.MAP_SCREEN, 180);
            yield return null;

            Assert.IsTrue(selectedNode.IsVisited);
            Assert.AreEqual(42, RunManager.CurrentHp);
            Assert.IsTrue(SaveManager.HasSave());
            Assert.That(RunManager.AvailableNodes, Is.Not.Empty);
            Assert.NotNull(UiSmokeTestDriver.FindByName("MapCanvas"));
        }

        private static IEnumerator LoadScene(string sceneName)
        {
            var op = SceneManager.LoadSceneAsync(sceneName);
            Assert.NotNull(op, $"Scene {sceneName} must be in build settings.");
            while (!op.isDone)
                yield return null;
        }

        private static IEnumerator WaitForActiveScene(string sceneName, int maxFrames)
        {
            for (int i = 0; i < maxFrames; i++)
            {
                if (SceneManager.GetActiveScene().name == sceneName)
                    yield break;
                yield return null;
            }

            Assert.Fail($"Timed out waiting for active scene {sceneName}. Current: {SceneManager.GetActiveScene().name}");
        }

        private static MapNode FirstAvailableNode()
        {
            foreach (var node in RunManager.AvailableNodes)
                return node;
            Assert.Fail("Run has no available node.");
            return null;
        }

        private static Button FindButtonByName(GameObject root, string buttonName)
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                if (button.gameObject.name == buttonName)
                    return button;
            return null;
        }

        private static Button FirstInteractableButton(GameObject root)
        {
            foreach (var button in root.GetComponentsInChildren<Button>(true))
                if (button.isActiveAndEnabled && button.interactable && button.gameObject.activeInHierarchy)
                    return button;
            return null;
        }

        private static void SetSceneLoaderBusy(bool isBusy)
        {
            var field = typeof(SceneLoader).GetField("_isLoading", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(field);
            field.SetValue(null, isBusy);
        }

        private static void SetStaticInstance<T>(System.Type type, T value)
        {
            var field = type.GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(field);
            field.SetValue(null, value);
        }
    }
}
