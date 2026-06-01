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
            Assert.Greater(canvas.GetComponent<Canvas>().sortingOrder, 28);

            var restart = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("gameover.restart"));
            var quit = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("gameover.quit"));
            Assert.NotNull(restart);
            Assert.NotNull(quit);

            Assert.AreSame(restart.gameObject, UiSmokeTestDriver.RaycastButton(canvas, restart));
            Assert.AreSame(quit.gameObject, UiSmokeTestDriver.RaycastButton(canvas, quit));

            Assert.NotNull(restart.GetComponent<Outline>());
            var restartLabel = restart.GetComponentInChildren<TextMeshProUGUI>(true);
            Assert.NotNull(restartLabel);
            Assert.IsTrue(restartLabel.enableAutoSizing);
            Assert.AreEqual(TextWrappingModes.Normal, restartLabel.textWrappingMode);
            Assert.AreEqual(0f, restartLabel.outlineWidth);
            Assert.AreEqual(FontStyles.Bold, restartLabel.fontStyle);
            Assert.GreaterOrEqual(restartLabel.fontSizeMax, 42f);
        }

        [UnityTest]
        public IEnumerator DefeatHidesCombatResultSoGameOverButtonsRemainReachable()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");
            UiSmokeTestDriver.EnsureEventSystem("GeneratedBattleUiSmokeEventSystem");

            var resultHost = new GameObject("CombatResultSmokeHost");
            var resultImage = resultHost.AddComponent<Image>();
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
            Assert.IsFalse(resultImage.enabled);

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
            Assert.AreEqual("CloseButton", close.gameObject.name);
            Assert.AreSame(close.gameObject, UiSmokeTestDriver.RaycastButton(canvas, close));

            var closeRect = close.GetComponent<RectTransform>();
            Assert.GreaterOrEqual(closeRect.rect.width, 56f);
            Assert.GreaterOrEqual(closeRect.rect.height, 48f);

            var closeLabel = close.GetComponentInChildren<TextMeshProUGUI>(true);
            Assert.NotNull(closeLabel);
            Assert.IsFalse(string.IsNullOrWhiteSpace(closeLabel.text));
            Assert.AreNotEqual("tutorial.first.close", closeLabel.text);

            var bodyObject = FindChildByName(canvas.transform, "Body");
            Assert.NotNull(bodyObject);
            var body = bodyObject.GetComponent<TextMeshProUGUI>();
            Assert.NotNull(body);
            Assert.IsTrue(body.enableAutoSizing);
            Assert.GreaterOrEqual(body.fontSizeMin, 18f);
            Assert.AreEqual(TextWrappingModes.Normal, body.textWrappingMode);
            Assert.AreEqual(0f, body.outlineWidth);
            Assert.AreEqual(FontStyles.Bold, body.fontStyle);
            Assert.GreaterOrEqual(body.fontSizeMax, 32f);

            var step = FindChildByName(canvas.transform, "Step");
            Assert.NotNull(step);
            Assert.IsFalse(
                WorldRect(closeRect).Overlaps(WorldRect(step.GetComponent<RectTransform>())),
                "First-combat close button overlaps the step label.");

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

        private static GameObject FindChildByName(Transform root, string name)
        {
            foreach (var transform in root.GetComponentsInChildren<Transform>(true))
            {
                if (transform.name == name)
                    return transform.gameObject;
            }

            return null;
        }

        private static Rect WorldRect(RectTransform rectTransform)
        {
            var corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
    }
}
