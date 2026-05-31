using System.Collections;
using Match3.Combat;
using Match3.Core;
using Match3.Roguelike;
using Match3.UI;
using NUnit.Framework;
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
    }
}
