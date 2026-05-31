using System.Collections.Generic;
using System.Reflection;
using Match3.Board;
using Match3.Core;
using Match3.Data;
using NUnit.Framework;
using UnityEngine;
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

        [Test]
        public void FullSwapCountAfterTurnEndReopensBoardInputWithoutBlockingUi()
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

            Assert.AreEqual(0, GetPrivateField<int>(board, "_swapsRemaining"));
            Assert.IsFalse(GetPrivateField<bool>(board, "_isDragging"));
            Assert.AreSame(button.gameObject, UiSmokeTestDriver.RaycastButton(canvas, button));

            EventBus.Emit(new SwapUsedEvent
            {
                SwapsRemaining = 3,
                SwapsPerTurn = 3,
            });

            Assert.AreEqual(3, GetPrivateField<int>(board, "_swapsRemaining"));
            Assert.IsFalse(GetPrivateField<bool>(board, "_isProcessing"));
            Assert.IsFalse(GetPrivateField<bool>(board, "_isDragging"));
            Assert.AreSame(button.gameObject, UiSmokeTestDriver.RaycastButton(canvas, button));
        }

        private BoardController CreateInactiveBoardController()
        {
            var host = new GameObject("BoardInputRecoverySmokeBoard");
            host.SetActive(false);
            var board = host.AddComponent<BoardController>();
            SetPrivateField(board, "_gemColorData", CreateGemColorData());
            return board;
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
