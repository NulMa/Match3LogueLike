using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Match3.Board;
using Match3.Core;
using Match3.Data;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Match3.Tests
{
    public class BoardInputRecoverySmokeTests
    {
        private readonly List<UnityEngine.Object> _createdObjects = new();

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            UiSmokeTestDriver.DestroyByName("BoardInputRecoverySmokeBoard");
            UiSmokeTestDriver.DestroyByName("BoardInputRecoverySmokeCanvas");
            UiSmokeTestDriver.DestroyByName("BoardInputRecoverySmokeEventSystem");
            foreach (var createdObject in _createdObjects)
            {
                if (createdObject != null)
                    UnityEngine.Object.DestroyImmediate(createdObject);
            }
            _createdObjects.Clear();
        }

        [UnityTest]
        public IEnumerator FullSwapCountAfterTurnEndReopensBoardInputWithoutBlockingUi()
        {
            EventBus.Clear();
            UiSmokeTestDriver.EnsureEventSystem("BoardInputRecoverySmokeEventSystem");

            var board = CreateInactiveBoardController();
            var canvas = CreateCanvasWithButton(out var button);

            board.gameObject.SetActive(true);

            SetPrivateField(board, "_isProcessing", true);
            SetPrivateField(board, "_isDragging", true);
            SetPrivateField(board, "_swapsRemaining", 1);

            EventBus.Emit(new TurnEndedEvent());
            yield return null;
            Canvas.ForceUpdateCanvases();

            Assert.AreEqual(0, GetPrivateField<int>(board, "_swapsRemaining"));
            Assert.IsFalse(GetPrivateField<bool>(board, "_isDragging"));
            Assert.AreSame(button.gameObject, UiSmokeTestDriver.RaycastButton(canvas, button));

            EventBus.Emit(new SwapUsedEvent
            {
                SwapsRemaining = 3,
                SwapsPerTurn = 3,
            });
            yield return null;
            Canvas.ForceUpdateCanvases();

            Assert.AreEqual(3, GetPrivateField<int>(board, "_swapsRemaining"));
            Assert.IsFalse(GetPrivateField<bool>(board, "_isProcessing"));
            Assert.IsFalse(GetPrivateField<bool>(board, "_isDragging"));
            Assert.AreSame(button.gameObject, UiSmokeTestDriver.RaycastButton(canvas, button));
        }

        [Test]
        public void FullSwapCountClearsStaleGameplayInputBlockers()
        {
            EventBus.Clear();

            var board = CreateInactiveBoardController();
            board.gameObject.SetActive(true);

            EventBus.Emit(new GameplayInputBlockChangedEvent
            {
                Source = "DismissedOverlay",
                IsBlocked = true,
            });
            SetPrivateField(board, "_isProcessing", true);

            EventBus.Emit(new SwapUsedEvent
            {
                SwapsRemaining = 3,
                SwapsPerTurn = 3,
            });

            Assert.AreEqual(0, GetPrivateField<HashSet<string>>(board, "_inputBlockers").Count);
            Assert.IsFalse(GetPrivateField<bool>(board, "_isProcessing"));
            Assert.IsFalse(GetPrivateField<bool>(board, "_isDragging"));
        }

        [Test]
        public void PortraitViewportFitRaisesBoardOnlyWhenBottomMarginIsTooTight()
        {
            var method = typeof(BoardController).GetMethod(
                "CalculatePortraitViewportFittedY",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(method);

            float fitted = (float)method.Invoke(
                null,
                new object[] { -4f, 0f, 6.6f, 720, 1280, 0.85f, 0.58f, 0.395f });

            Assert.That(fitted, Is.EqualTo(-3.5f).Within(0.001f));

            float unchanged = (float)method.Invoke(
                null,
                new object[] { -3.3f, 0f, 6.6f, 720, 1280, 0.85f, 0.58f, 0.395f });

            Assert.That(unchanged, Is.EqualTo(-3.3f).Within(0.001f));
        }

        [Test]
        public void PortraitViewportFitDoesNotMoveLandscapeBoard()
        {
            var method = typeof(BoardController).GetMethod(
                "CalculatePortraitViewportFittedY",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(method);

            float fitted = (float)method.Invoke(
                null,
                new object[] { -4f, 0f, 6.6f, 1280, 720, 0.85f, 0.58f, 0.395f });

            Assert.That(fitted, Is.EqualTo(-4f).Within(0.001f));
        }

        [Test]
        public void GameplayInputBlockersStackAndClearDragging()
        {
            EventBus.Clear();

            var board = CreateInactiveBoardController();
            board.gameObject.SetActive(true);

            SetPrivateField(board, "_isDragging", true);

            EventBus.Emit(new GameplayInputBlockChangedEvent
            {
                Source = "OverlayA",
                IsBlocked = true,
            });
            EventBus.Emit(new GameplayInputBlockChangedEvent
            {
                Source = "OverlayB",
                IsBlocked = true,
            });

            Assert.IsFalse(GetPrivateField<bool>(board, "_isDragging"));
            Assert.AreEqual(2, GetPrivateField<HashSet<string>>(board, "_inputBlockers").Count);

            EventBus.Emit(new GameplayInputBlockChangedEvent
            {
                Source = "OverlayA",
                IsBlocked = false,
            });

            Assert.AreEqual(1, GetPrivateField<HashSet<string>>(board, "_inputBlockers").Count);

            EventBus.Emit(new GameplayInputBlockChangedEvent
            {
                Source = "OverlayB",
                IsBlocked = false,
            });

            Assert.AreEqual(0, GetPrivateField<HashSet<string>>(board, "_inputBlockers").Count);
        }

        [Test]
        public void GameplayInputBlockerPreventsProcessingWhileBlocked()
        {
            EventBus.Clear();

            var board = CreateInactiveBoardController();
            board.gameObject.SetActive(true);

            SetPrivateField(board, "_isDragging", true);

            EventBus.Emit(new GameplayInputBlockChangedEvent
            {
                Source = "ModalOverlay",
                IsBlocked = true,
            });
            InvokePrivate<object>(board, "Update");

            Assert.IsFalse(GetPrivateField<bool>(board, "_isDragging"));
            Assert.AreEqual(1, GetPrivateField<HashSet<string>>(board, "_inputBlockers").Count);

            EventBus.Emit(new GameplayInputBlockChangedEvent
            {
                Source = "ModalOverlay",
                IsBlocked = false,
            });

            Assert.AreEqual(0, GetPrivateField<HashSet<string>>(board, "_inputBlockers").Count);
        }

        [UnityTest]
        public IEnumerator ScreenHitSwapWorksAfterTurnInputReset()
        {
            EventBus.Clear();

            System.Action<SwapExecutedEvent> onSwap = null;
            try
            {
                var board = CreateInactiveBoardController();
                var prefab = CreateGemPrefab();
                var camera = CreateCamera();

                SetPrivateField(board, "_gemPrefab", prefab);
                SetPrivateField(board, "_mainCamera", camera);
                SetPrivateField(board, "_swapMoveDuration", 0.01f);
                SetPrivateField(board, "_gravityMoveDuration", 0.01f);
                SetPrivateField(board, "_cascadeStepDelay", 0f);

                bool swapExecuted = false;
                onSwap = _ => swapExecuted = true;
                EventBus.Subscribe(onSwap);

                board.gameObject.SetActive(true);
                yield return null;

                EventBus.Emit(new TurnEndedEvent());
                EventBus.Emit(new SwapUsedEvent
                {
                    SwapsRemaining = 3,
                    SwapsPerTurn = 3,
                });

                Assert.IsFalse(GetPrivateField<bool>(board, "_isProcessing"));
                Assert.IsFalse(GetPrivateField<bool>(board, "_isDragging"));

                ForceSingleSwapMatch(board, out var startGem, out var targetGem);

                var hit = InvokePrivate<Gem>(
                    board,
                    "GemAtScreen",
                    (Vector2)camera.WorldToScreenPoint(startGem.transform.position));
                Assert.AreSame(startGem, hit);

                yield return InvokePrivate<IEnumerator>(
                    board,
                    "TrySwapRoutine",
                    new Vector2Int(1, 0),
                    new Vector2Int(1, 1));
                yield return WaitUntilOrTimeout(() => swapExecuted, 1f);
                Assert.IsTrue(swapExecuted);

                yield return WaitUntilOrTimeout(() => !GetPrivateField<bool>(board, "_isProcessing"), 1f);
                Assert.IsFalse(GetPrivateField<bool>(board, "_isProcessing"));
                Assert.IsFalse(GetPrivateField<bool>(board, "_isDragging"));
            }
            finally
            {
                if (onSwap != null)
                    EventBus.Unsubscribe(onSwap);
            }
        }

        private BoardController CreateInactiveBoardController()
        {
            var host = new GameObject("BoardInputRecoverySmokeBoard");
            host.SetActive(false);
            var board = host.AddComponent<BoardController>();
            SetPrivateField(board, "_gemColorData", CreateGemColorData());
            SetPrivateField(board, "_gemPrefab", CreateGemPrefab());
            return board;
        }

        private GameObject CreateGemPrefab()
        {
            var prefab = new GameObject("BoardInputRecoveryGemPrefab");
            prefab.SetActive(false);
            prefab.AddComponent<SpriteRenderer>();
            var collider = prefab.AddComponent<BoxCollider2D>();
            collider.size = Vector2.one * 0.9f;
            prefab.AddComponent<Gem>();
            _createdObjects.Add(prefab);
            return prefab;
        }

        private Camera CreateCamera()
        {
            var cameraObject = new GameObject("BoardInputRecoverySmokeCamera");
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5f;
            _createdObjects.Add(cameraObject);
            return camera;
        }

        private void ForceSingleSwapMatch(BoardController board, out Gem startGem, out Gem targetGem)
        {
            var data = GetPrivateField<GemColorData[]>(board, "_gemColorData");
            var red = FindColor(data, GemColor.Red);
            var blue = FindColor(data, GemColor.Blue);
            var grid = GetPrivateField<Gem[,]>(board, "_grid");

            grid[0, 0].Initialize(red);
            grid[1, 0].Initialize(blue);
            grid[2, 0].Initialize(red);
            grid[1, 1].Initialize(red);

            startGem = grid[1, 0];
            targetGem = grid[1, 1];
        }

        private static GemColorData FindColor(GemColorData[] data, GemColor color)
        {
            foreach (var entry in data)
            {
                if (entry.Color == color)
                    return entry;
            }
            Assert.Fail($"Missing gem color {color}");
            return null;
        }

        private GemColorData[] CreateGemColorData()
        {
            return new[]
            {
                CreateGemColor(GemColor.Red),
                CreateGemColor(GemColor.Blue),
                CreateGemColor(GemColor.Green),
            };
        }

        private GemColorData CreateGemColor(GemColor color)
        {
            var data = ScriptableObject.CreateInstance<GemColorData>();
            data.Color = color;
            data.SpawnWeight = 1f;
            _createdObjects.Add(data);
            return data;
        }

        private static GameObject CreateCanvasWithButton(out Button button)
        {
            var canvasObject = new GameObject("BoardInputRecoverySmokeCanvas");
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<GraphicRaycaster>();

            var buttonObject = new GameObject("StillInteractiveButton");
            buttonObject.transform.SetParent(canvasObject.transform, false);
            var rect = buttonObject.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(160f, 60f);
            buttonObject.AddComponent<Image>();
            button = buttonObject.AddComponent<Button>();

            return canvasObject;
        }

        private static void SetPrivateField<T>(object target, string name, T value)
        {
            var field = PrivateField(target, name);
            field.SetValue(target, value);
        }

        private static T InvokePrivate<T>(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method, $"Missing private method {name}");
            var result = method.Invoke(target, args);
            return result is T value ? value : default;
        }

        private static IEnumerator WaitUntilOrTimeout(System.Func<bool> predicate, float seconds)
        {
            float timeoutAt = Time.realtimeSinceStartup + seconds;
            while (!predicate() && Time.realtimeSinceStartup < timeoutAt)
                yield return null;
        }

        private static T GetPrivateField<T>(object target, string name)
        {
            var field = PrivateField(target, name);
            return (T)field.GetValue(target);
        }

        private static FieldInfo PrivateField(object target, string name)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            return field;
        }
    }
}
