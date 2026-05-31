using System.Collections;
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
    public class NodeOverlaySmokeTests
    {
        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            UiSmokeTestDriver.DestroyByName("NodeOverlaySmokeTestHost");
            UiSmokeTestDriver.DestroyByName("OverlayCanvas");
            UiSmokeTestDriver.DestroyByName("NodeOverlaySmokeEventSystem");
        }

        [UnityTest]
        public IEnumerator ShopExitButtonIsRaycastClickableAndCompletesNode()
        {
            var node = CreateSelectedNode(NodeType.Shop);
            CreateOverlayHost();

            int completedCount = 0;
            int inputBlockEvents = 0;
            bool inputBlocked = false;
            System.Action<NodeCompletedEvent> onCompleted = _ => completedCount++;
            System.Action<GameplayInputBlockChangedEvent> onInputBlock = evt =>
            {
                if (evt.Source != "NodeOverlay") return;
                inputBlockEvents++;
                inputBlocked = evt.IsBlocked;
            };
            EventBus.Subscribe(onCompleted);
            EventBus.Subscribe(onInputBlock);

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Shop, Node = node });
            yield return null;

            var canvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            Assert.NotNull(canvas);
            Assert.IsTrue(canvas.activeInHierarchy);

            var exitButton = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("node.exit"));
            Assert.NotNull(exitButton);
            Assert.IsTrue(exitButton.interactable);
            Assert.IsTrue(inputBlocked);

            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, exitButton);
            yield return null;

            EventBus.Unsubscribe(onCompleted);
            EventBus.Unsubscribe(onInputBlock);

            Assert.AreEqual(1, completedCount);
            Assert.AreEqual(2, inputBlockEvents);
            Assert.IsFalse(inputBlocked);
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

            var canvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            var exitButton = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("node.exit"));
            Assert.NotNull(exitButton);

            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, exitButton);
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

            var canvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            var refuseButton = UiSmokeTestDriver.FindButtonByText(canvas, LocalizationManager.Get("node.event.refuse"));
            Assert.NotNull(refuseButton);

            UiSmokeTestDriver.ClickThroughGraphicRaycaster(canvas, refuseButton);
            yield return null;

            EventBus.Unsubscribe(onCompleted);

            Assert.AreEqual(1, completedCount);
            Assert.IsTrue(node.IsVisited);
            Assert.IsFalse(canvas.activeSelf);
        }

        private static void CreateOverlayHost()
        {
            LocalizationManager.SetLanguage("en");

            UiSmokeTestDriver.EnsureEventSystem("NodeOverlaySmokeEventSystem");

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

    }
}
