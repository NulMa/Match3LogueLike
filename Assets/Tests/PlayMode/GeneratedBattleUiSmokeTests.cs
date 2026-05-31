using System.Collections;
using Match3.Combat;
using Match3.Core;
using Match3.Roguelike;
using Match3.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Match3.Tests
{
    public class GeneratedBattleUiSmokeTests
    {
        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            PlayerPrefs.DeleteKey("tutorial.first_combat.completed");
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            UiSmokeTestDriver.DestroyByName("GeneratedBattleUiSmokeEventSystem");
            UiSmokeTestDriver.DestroyByName("GameOverSmokeHost");
            UiSmokeTestDriver.DestroyByName("GameOverCanvas");
            UiSmokeTestDriver.DestroyByName("CombatResultSmokeHost");
            UiSmokeTestDriver.DestroyByName("FirstCombatGuideSmokeHost");
            UiSmokeTestDriver.DestroyByName("FirstCombatGuideCanvas");
            UiSmokeTestDriver.DestroyByName("FirstCombatGuideUI");
        }

        [UnityTest]
        public IEnumerator GameOverButtonsAreRaycastReachableOnDefeat()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");
            UiSmokeTestDriver.EnsureEventSystem("GeneratedBattleUiSmokeEventSystem");

            var host = new GameObject("GameOverSmokeHost");
            host.AddComponent<GameOverUI>();

            yield return null;

            EventBus.Emit(new RunEndEvent
            {
                IsVictory = false,
                GoldEarned = 12,
                PlayerHpRemaining = 0,
            });

            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("GameOverCanvas");
            Assert.NotNull(canvas);
            Assert.IsTrue(canvas.activeInHierarchy);

            var restart = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("gameover.restart"));
            var quit = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("gameover.quit"));
            Assert.NotNull(restart);
            Assert.NotNull(quit);

            Assert.AreSame(restart.gameObject, UiSmokeTestDriver.RaycastButton(canvas, restart));
            Assert.AreSame(quit.gameObject, UiSmokeTestDriver.RaycastButton(canvas, quit));
        }

        [UnityTest]
        public IEnumerator DefeatHidesCombatResultSoGameOverButtonsRemainReachable()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");
            UiSmokeTestDriver.EnsureEventSystem("GeneratedBattleUiSmokeEventSystem");

            var resultHost = new GameObject("CombatResultSmokeHost");
            var resultGroup = resultHost.AddComponent<CanvasGroup>();
            var resultUi = resultHost.AddComponent<CombatResultUI>();
            AssignCombatResultFields(resultUi, resultHost.transform);

            var gameOverHost = new GameObject("GameOverSmokeHost");
            gameOverHost.AddComponent<GameOverUI>();

            yield return null;

            EventBus.Emit(new RunEndEvent
            {
                IsVictory = false,
                GoldEarned = 9,
                PlayerHpRemaining = 0,
            });

            yield return null;

            Assert.AreEqual(0f, resultGroup.alpha);
            Assert.IsFalse(resultGroup.interactable);
            Assert.IsFalse(resultGroup.blocksRaycasts);

            var canvas = UiSmokeTestDriver.FindByName("GameOverCanvas");
            var restart = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("gameover.restart"));
            Assert.NotNull(restart);
            Assert.AreSame(restart.gameObject, UiSmokeTestDriver.RaycastButton(canvas, restart));
        }

        [UnityTest]
        public IEnumerator FirstCombatGuideCloseButtonIsRaycastClickableAndHidesPanel()
        {
            EventBus.Clear();
            PlayerPrefs.DeleteKey("tutorial.first_combat.completed");
            RunManager.StartRun(maxHp: 80, seed: 271828);
            LocalizationManager.SetLanguage("en");
            UiSmokeTestDriver.EnsureEventSystem("GeneratedBattleUiSmokeEventSystem");

            var host = new GameObject("FirstCombatGuideSmokeHost");
            host.AddComponent<FirstCombatGuideUI>();

            yield return null;

            EventBus.Emit(new CombatStartedEvent
            {
                PlayerMaxHp = 80,
                PlayerCurrentHp = 80,
                EnemyMaxHp = 30,
                EnemyCurrentHp = 30,
                EnemyName = "Smoke Enemy",
            });

            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("FirstCombatGuideCanvas");
            Assert.NotNull(canvas);
            Assert.IsTrue(canvas.activeInHierarchy);

            var close = canvas.GetComponentInChildren<Button>(true);
            Assert.NotNull(close);

            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, close);
            yield return null;

            Assert.IsFalse(canvas.activeSelf);
        }

        private static void AssignCombatResultFields(CombatResultUI ui, Transform parent)
        {
            var title = CreateText(parent, "Title");
            var gold = CreateText(parent, "Gold");
            var retry = new GameObject("Retry");
            retry.transform.SetParent(parent, false);
            retry.AddComponent<RectTransform>();
            retry.AddComponent<Image>();
            var button = retry.AddComponent<Button>();

            SetPrivateField(ui, "_titleText", title);
            SetPrivateField(ui, "_goldText", gold);
            SetPrivateField(ui, "_retryButton", button);
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            return go.AddComponent<TextMeshProUGUI>();
        }

        private static void SetPrivateField<T>(object target, string name, T value)
        {
            var field = target.GetType().GetField(
                name,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            field.SetValue(target, value);
        }
    }
}
