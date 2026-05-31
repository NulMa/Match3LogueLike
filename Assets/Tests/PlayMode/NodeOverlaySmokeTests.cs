using System.Collections;
using System.Collections.Generic;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;
using Match3.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;
using UnityEngine.UI;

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
            DestroyByName("NodeOverlaySmokeTestHost");
            DestroyByName("OverlayCanvas");
            DestroyByName("NodeOverlaySmokeEventSystem");
        }

        [UnityTest]
        public IEnumerator ShopExitButtonIsRaycastClickableAndCompletesNode()
        {
            var node = CreateSelectedNode(NodeType.Shop);
            CreateOverlayHost();

            int completedCount = 0;
            System.Action<NodeCompletedEvent> onCompleted = _ => completedCount++;
            EventBus.Subscribe(onCompleted);

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Shop, Node = node });
            yield return null;

            var canvas = FindByName("OverlayCanvas");
            Assert.NotNull(canvas);
            Assert.IsTrue(canvas.activeInHierarchy);

            var exitButton = FindButtonByText(canvas, LocalizationManager.Get("node.exit"));
            Assert.NotNull(exitButton);
            Assert.IsTrue(exitButton.interactable);

            ClickThroughGraphicRaycaster(canvas, exitButton);
            yield return null;

            EventBus.Unsubscribe(onCompleted);

            Assert.AreEqual(1, completedCount);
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

            var canvas = FindByName("OverlayCanvas");
            var exitButton = FindButtonByText(canvas, LocalizationManager.Get("node.exit"));
            Assert.NotNull(exitButton);

            ClickThroughGraphicRaycaster(canvas, exitButton);
            yield return null;

            EventBus.Unsubscribe(onCompleted);

            Assert.AreEqual(1, completedCount);
            Assert.IsTrue(node.IsVisited);
            Assert.IsFalse(canvas.activeSelf);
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

            var canvas = FindByName("OverlayCanvas");
            var refuseButton = FindButtonByText(canvas, LocalizationManager.Get("node.event.refuse"));
            Assert.NotNull(refuseButton);

            ClickThroughGraphicRaycaster(canvas, refuseButton);
            yield return null;

            EventBus.Unsubscribe(onCompleted);

            Assert.AreEqual(1, completedCount);
            Assert.IsTrue(node.IsVisited);
            Assert.IsFalse(canvas.activeSelf);
        }

        private static void CreateOverlayHost()
        {
            LocalizationManager.SetLanguage("en");

            if (EventSystem.current == null)
            {
                var eventSystem = new GameObject("NodeOverlaySmokeEventSystem");
                eventSystem.AddComponent<EventSystem>();
            }

            var host = new GameObject("NodeOverlaySmokeTestHost");
            host.AddComponent<NodeOverlayManager>();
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

        private static Button FindButtonByText(GameObject root, string text)
        {
            if (root == null) return null;

            var buttons = root.GetComponentsInChildren<Button>(true);
            foreach (var button in buttons)
            {
                var labels = button.GetComponentsInChildren<TMP_Text>(true);
                foreach (var label in labels)
                {
                    if (label.text == text)
                        return button;
                }
            }

            return null;
        }

        private static GameObject FindByName(string objectName)
        {
            foreach (var transform in Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None))
            {
                if (transform.name == objectName)
                    return transform.gameObject;
            }

            return null;
        }

        private static void ClickThroughGraphicRaycaster(GameObject canvasObject, Button button)
        {
            var eventSystem = EventSystem.current;
            Assert.NotNull(eventSystem);

            var raycaster = canvasObject.GetComponent<GraphicRaycaster>();
            Assert.NotNull(raycaster);

            var rect = button.GetComponent<RectTransform>();
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var center = (corners[0] + corners[2]) * 0.5f;
            var screenPosition = RectTransformUtility.WorldToScreenPoint(null, center);

            var eventData = new PointerEventData(eventSystem)
            {
                position = screenPosition,
                button = PointerEventData.InputButton.Left,
            };
            var results = new List<RaycastResult>();
            raycaster.Raycast(eventData, results);

            Assert.That(results, Has.Some.Matches<RaycastResult>(
                hit => hit.gameObject == button.gameObject || hit.gameObject.transform.IsChildOf(button.transform)));

            var target = results[0].gameObject;
            ExecuteEvents.ExecuteHierarchy(target, eventData, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(target, eventData, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(target, eventData, ExecuteEvents.pointerClickHandler);
        }

        private static void DestroyByName(string objectName)
        {
            var targets = new List<GameObject>();
            foreach (var transform in Object.FindObjectsByType<Transform>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None))
            {
                if (transform.name == objectName)
                    targets.Add(transform.gameObject);
            }

            foreach (var target in targets)
            {
                if (target != null)
                    Object.DestroyImmediate(target);
            }
        }
    }
}
