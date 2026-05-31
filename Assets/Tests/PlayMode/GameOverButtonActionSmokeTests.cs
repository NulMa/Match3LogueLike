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
    public class GameOverButtonActionSmokeTests
    {
        [TearDown]
        public void TearDown()
        {
            SetSceneLoaderBusy(false);
            SetGameFlowControllerInstance(null);
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            UiSmokeTestDriver.DestroyByName("GameOverActionSmokeHost");
            UiSmokeTestDriver.DestroyByName("GameOverActionEventSystem");
            UiSmokeTestDriver.DestroyByName("GameFlowActionSmokeHost");
        }

        [UnityTest]
        public IEnumerator RestartButtonFallbackClearsRunStateAndHidesCanvas()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");
            UiSmokeTestDriver.EnsureEventSystem("GameOverActionEventSystem");
            SeedProgressState();
            CreateGameOverHost();

            yield return ShowDefeat();

            var canvas = UiSmokeTestDriver.FindByName("GameOverCanvas");
            var restart = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("gameover.restart"));
            Assert.NotNull(restart);

            SetSceneLoaderBusy(true);
            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, restart);

            Assert.IsFalse(canvas.activeSelf);
            Assert.IsFalse(SaveManager.HasSave());
            Assert.AreEqual(0, RunState.UnlockedSkills.Count);
            Assert.AreEqual(0, RelicManager.OwnedRelics.Count);
        }

        [UnityTest]
        public IEnumerator RestartButtonWithGameFlowStartsFreshRunAndHidesCanvas()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");
            UiSmokeTestDriver.EnsureEventSystem("GameOverActionEventSystem");
            CreateGameFlowHost();
            SeedProgressState();
            RunManager.SetHp(7);
            CreateGameOverHost();

            yield return ShowDefeat();

            var canvas = UiSmokeTestDriver.FindByName("GameOverCanvas");
            var restart = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("gameover.restart"));
            Assert.NotNull(restart);

            SetSceneLoaderBusy(true);
            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, restart);

            Assert.IsFalse(canvas.activeSelf);
            Assert.IsFalse(SaveManager.HasSave());
            Assert.AreEqual(0, RunState.UnlockedSkills.Count);
            Assert.AreEqual(0, RelicManager.OwnedRelics.Count);
            Assert.AreEqual(RunManager.MaxHp, RunManager.CurrentHp);
            Assert.That(RunManager.AvailableNodes, Is.Not.Empty);
        }

        [UnityTest]
        public IEnumerator QuitButtonDeletesSaveAndHidesCanvas()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");
            UiSmokeTestDriver.EnsureEventSystem("GameOverActionEventSystem");
            SeedProgressState();
            CreateGameOverHost();

            yield return ShowDefeat();

            var canvas = UiSmokeTestDriver.FindByName("GameOverCanvas");
            var quit = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("gameover.quit"));
            Assert.NotNull(quit);

            SetSceneLoaderBusy(true);
            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, quit);

            Assert.IsFalse(canvas.activeSelf);
            Assert.IsFalse(SaveManager.HasSave());
        }

        private static void CreateGameOverHost()
        {
            var host = new GameObject("GameOverActionSmokeHost");
            host.AddComponent<GameOverUI>();
        }

        private static void CreateGameFlowHost()
        {
            SetGameFlowControllerInstance(null);
            var host = new GameObject("GameFlowActionSmokeHost");
            host.AddComponent<GameFlowController>();
        }

        private static IEnumerator ShowDefeat()
        {
            yield return null;
            EventBus.Emit(new RunEndEvent
            {
                IsVictory = false,
                GoldEarned = 17,
                PlayerHpRemaining = 0,
            });
            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("GameOverCanvas");
            Assert.NotNull(canvas);
            Assert.IsTrue(canvas.activeInHierarchy);
        }

        private static void SeedProgressState()
        {
            RunManager.StartRun(maxHp: 64, seed: 8675309);
            RunManager.SetHp(21);
            RunState.UnlockSkill(ScriptableObject.CreateInstance<SkillData>());

            var relic = ScriptableObject.CreateInstance<RelicData>();
            relic.EffectType = RelicEffectType.GemColorWeight;
            relic.Value = 1f;
            RelicManager.AddRelic(relic);

            SaveManager.Save();
            Assert.IsTrue(SaveManager.HasSave());
            Assert.That(RunState.UnlockedSkills, Is.Not.Empty);
            Assert.That(RelicManager.OwnedRelics, Is.Not.Empty);
        }

        private static void SetSceneLoaderBusy(bool isBusy)
        {
            var field = typeof(SceneLoader).GetField(
                "_isLoading",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(field);
            field.SetValue(null, isBusy);
        }

        private static void SetGameFlowControllerInstance(GameFlowController instance)
        {
            var field = typeof(GameFlowController).GetField(
                "<Instance>k__BackingField",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(field);
            field.SetValue(null, instance);
        }
    }
}
