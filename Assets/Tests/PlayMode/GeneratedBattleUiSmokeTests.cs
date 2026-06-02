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
            Screen.SetResolution(1080, 1920, false);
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
            UiSmokeTestDriver.DestroyByName("RuntimeSingletonLifetimeHost");
            UiSmokeTestDriver.DestroyByName("CombatSfxFeedback");
            UiSmokeTestDriver.DestroyByName("RunBgmController");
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

        [UnityTest]
        public IEnumerator GeneratedBattleOverlaysStayReadableAcrossPortraitMatrix()
        {
            var portraitCases = new[]
            {
                new Vector2Int(720, 1280),
                new Vector2Int(1080, 1920),
            };

            for (int i = 0; i < portraitCases.Length; i++)
            {
                var size = portraitCases[i];
                yield return SetPortraitResolution(size.x, size.y);

                yield return AssertFirstCombatGuidePortraitLayout(size);
                yield return AssertGameOverPortraitLayout(size);
            }
        }

        [UnityTest]
        public IEnumerator RuntimeFeedbackSingletonsClearOwnerWhenDestroyed()
        {
            EventBus.Clear();
            ClearStaticInstance<CombatSfxFeedback>();
            ClearStaticInstance<RunBgmController>();
            ClearStaticInstance<FirstCombatGuideUI>();

            yield return AssertSingletonClearsOnDestroy<CombatSfxFeedback>();
            yield return AssertSingletonClearsOnDestroy<RunBgmController>();
            yield return AssertSingletonClearsOnDestroy<FirstCombatGuideUI>();
        }

        private static IEnumerator AssertFirstCombatGuidePortraitLayout(Vector2Int size)
        {
            EventBus.Clear();
            PlayerPrefs.DeleteKey("tutorial.first_combat.completed");
            RunState.Clear();
            RunManager.StartRun(maxHp: 80, seed: 314159 + size.x);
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
            Canvas.ForceUpdateCanvases();

            var canvas = UiSmokeTestDriver.FindByName("FirstCombatGuideCanvas");
            Assert.NotNull(canvas, $"Missing first-combat guide canvas at {size.x}x{size.y}.");
            var canvasRect = canvas.GetComponent<RectTransform>();
            var panel = RequiredRect(canvas.transform, "Panel", size);
            var title = RequiredRect(canvas.transform, "Title", size);
            var body = RequiredRect(canvas.transform, "Body", size);
            var step = RequiredRect(canvas.transform, "Step", size);
            var close = RequiredRect(canvas.transform, "CloseButton", size);

            AssertInside(canvasRect, panel, size, "guide panel");
            AssertInside(panel, title, size, "guide title");
            AssertInside(panel, body, size, "guide body");
            AssertInside(panel, step, size, "guide step");
            AssertInside(panel, close, size, "guide close button");
            AssertMinimumSize(close, 56f, 48f, size, "guide close button");
            AssertNoOverlap(close, title, size, "guide close button", "guide title");
            AssertNoOverlap(close, body, size, "guide close button", "guide body");
            AssertNoOverlap(close, step, size, "guide close button", "guide step");

            Object.DestroyImmediate(host);
            EventBus.Clear();
            RunState.Clear();
            yield return null;
        }

        private static IEnumerator AssertGameOverPortraitLayout(Vector2Int size)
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
            Canvas.ForceUpdateCanvases();

            var canvas = UiSmokeTestDriver.FindByName("GameOverCanvas");
            Assert.NotNull(canvas, $"Missing game-over canvas at {size.x}x{size.y}.");
            var canvasRect = canvas.GetComponent<RectTransform>();
            var card = RequiredRect(canvas.transform, "Card", size);
            var restart = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("gameover.restart"));
            var quit = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("gameover.quit"));
            Assert.NotNull(restart, $"Missing restart button at {size.x}x{size.y}.");
            Assert.NotNull(quit, $"Missing quit button at {size.x}x{size.y}.");

            var restartRect = restart.GetComponent<RectTransform>();
            var quitRect = quit.GetComponent<RectTransform>();

            AssertInside(canvasRect, card, size, "game-over card");
            AssertInside(card, restartRect, size, "restart button");
            AssertInside(card, quitRect, size, "quit button");
            AssertMinimumSize(restartRect, 160f, 64f, size, "restart button");
            AssertMinimumSize(quitRect, 160f, 64f, size, "quit button");
            AssertNoOverlap(restartRect, quitRect, size, "restart button", "quit button");
            Assert.AreSame(restart.gameObject, UiSmokeTestDriver.RaycastButton(canvas, restart));
            Assert.AreSame(quit.gameObject, UiSmokeTestDriver.RaycastButton(canvas, quit));

            Object.DestroyImmediate(host);
            EventBus.Clear();
            yield return null;
        }

        private static IEnumerator SetPortraitResolution(int width, int height)
        {
            Screen.SetResolution(width, height, false);
            yield return null;
            yield return null;
            Canvas.ForceUpdateCanvases();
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

        private static IEnumerator AssertSingletonClearsOnDestroy<T>() where T : Component
        {
            var host = new GameObject("RuntimeSingletonLifetimeHost");
            var component = host.AddComponent<T>();
            yield return null;

            Assert.AreSame(component, GetStaticInstance<T>(), $"{typeof(T).Name} did not claim singleton ownership.");

            Object.Destroy(host);
            yield return null;

            Assert.IsNull(GetStaticInstance<T>(), $"{typeof(T).Name} left a stale singleton owner after destroy.");
        }

        private static void ClearStaticInstance<T>() where T : Component
            => StaticInstanceField<T>().SetValue(null, null);

        private static object GetStaticInstance<T>() where T : Component
            => StaticInstanceField<T>().GetValue(null);

        private static System.Reflection.FieldInfo StaticInstanceField<T>() where T : Component
        {
            var field = typeof(T).GetField(
                "_instance",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing singleton field on {typeof(T).Name}");
            return field;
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

        private static RectTransform RequiredRect(Transform root, string name, Vector2Int size)
        {
            var child = FindChildByName(root, name);
            Assert.NotNull(child, $"Missing {name} at {size.x}x{size.y}.");
            var rect = child.GetComponent<RectTransform>();
            Assert.NotNull(rect, $"Missing RectTransform on {name} at {size.x}x{size.y}.");
            return rect;
        }

        private static void AssertInside(RectTransform container, RectTransform child, Vector2Int size, string label)
        {
            var containerRect = WorldRect(container);
            var childRect = WorldRect(child);
            const float epsilon = 0.5f;
            Assert.GreaterOrEqual(childRect.xMin, containerRect.xMin - epsilon, $"{label} left edge escaped at {size.x}x{size.y}.");
            Assert.GreaterOrEqual(childRect.yMin, containerRect.yMin - epsilon, $"{label} bottom edge escaped at {size.x}x{size.y}.");
            Assert.LessOrEqual(childRect.xMax, containerRect.xMax + epsilon, $"{label} right edge escaped at {size.x}x{size.y}.");
            Assert.LessOrEqual(childRect.yMax, containerRect.yMax + epsilon, $"{label} top edge escaped at {size.x}x{size.y}.");
        }

        private static void AssertMinimumSize(RectTransform rect, float minWidth, float minHeight, Vector2Int size, string label)
        {
            var worldRect = WorldRect(rect);
            Assert.GreaterOrEqual(worldRect.width, minWidth, $"{label} is too narrow at {size.x}x{size.y}.");
            Assert.GreaterOrEqual(worldRect.height, minHeight, $"{label} is too short at {size.x}x{size.y}.");
        }

        private static void AssertNoOverlap(RectTransform a, RectTransform b, Vector2Int size, string aLabel, string bLabel)
            => Assert.IsFalse(WorldRect(a).Overlaps(WorldRect(b)), $"{aLabel} overlaps {bLabel} at {size.x}x{size.y}.");

        private static Rect WorldRect(RectTransform rectTransform)
        {
            var corners = new Vector3[4];
            rectTransform.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
    }
}
