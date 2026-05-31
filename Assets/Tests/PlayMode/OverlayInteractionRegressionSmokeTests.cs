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
    public class OverlayInteractionRegressionSmokeTests
    {
        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            UiSmokeTestDriver.DestroyByName("OverlayInteractionSmokeEventSystem");
            UiSmokeTestDriver.DestroyByName("OverlayInteractionNodeHost");
            UiSmokeTestDriver.DestroyByName("OverlayInteractionRewardHost");
            UiSmokeTestDriver.DestroyByName("OverlayInteractionGameOverHost");
            UiSmokeTestDriver.DestroyByName("OverlayCanvas");
            UiSmokeTestDriver.DestroyByName("RelicRewardCanvas");
            UiSmokeTestDriver.DestroyByName("GameOverCanvas");
        }

        [UnityTest]
        public IEnumerator ShopExitAndRewardDismissalLeaveGameOverButtonsReachable()
        {
            EventBus.Clear();
            SaveManager.DeleteSave();
            RunState.Clear();
            RelicManager.Clear();
            LocalizationManager.SetLanguage("en");
            UiSmokeTestDriver.EnsureEventSystem("OverlayInteractionSmokeEventSystem");

            var node = CreateSelectedNode(NodeType.Shop);
            var nodeHost = new GameObject("OverlayInteractionNodeHost");
            nodeHost.AddComponent<NodeOverlayManager>();

            yield return null;

            EventBus.Emit(new ShowNodeOverlayEvent { Type = NodeType.Shop, Node = node });
            yield return null;

            var shopCanvas = UiSmokeTestDriver.FindByName("OverlayCanvas");
            Assert.NotNull(shopCanvas);
            Assert.IsTrue(shopCanvas.activeInHierarchy);

            var exit = UiSmokeTestDriver.FindButtonByText(shopCanvas, LocalizationManager.Get("node.exit"));
            Assert.NotNull(exit);
            UiSmokeTestDriver.ClickThroughEventSystem(exit);
            yield return null;

            Assert.IsTrue(node.IsVisited);
            Assert.IsFalse(shopCanvas.activeSelf);

            var rewardHost = new GameObject("OverlayInteractionRewardHost");
            rewardHost.AddComponent<RelicRewardUI>();
            var relic = CreateRelic("Smoke Relic");

            RelicData acquiredRelic = relic;
            int acquiredGold = -1;
            System.Action<RelicAcquiredEvent> onAcquired = evt =>
            {
                acquiredRelic = evt.Relic;
                acquiredGold = evt.GoldEarned;
            };
            EventBus.Subscribe(onAcquired);

            yield return null;

            EventBus.Emit(new ShowRelicRewardEvent
            {
                Choices = new[] { relic },
                GoldEarned = 17,
            });
            yield return null;

            var rewardCanvas = UiSmokeTestDriver.FindByName("RelicRewardCanvas");
            Assert.NotNull(rewardCanvas);
            Assert.IsTrue(rewardCanvas.activeInHierarchy);

            var skipReward = UiSmokeTestDriver.FindButtonByText(rewardCanvas, LocalizationManager.Get("relic_reward.no_reward"));
            Assert.NotNull(skipReward);
            UiSmokeTestDriver.ClickThroughEventSystem(skipReward);
            yield return null;

            EventBus.Unsubscribe(onAcquired);
            Assert.Null(acquiredRelic);
            Assert.AreEqual(17, acquiredGold);
            Assert.IsFalse(rewardCanvas.activeSelf);

            var gameOverHost = new GameObject("OverlayInteractionGameOverHost");
            gameOverHost.AddComponent<GameOverUI>();

            yield return null;

            EventBus.Emit(new RunEndEvent
            {
                IsVictory = false,
                GoldEarned = 7,
                PlayerHpRemaining = 0,
            });
            yield return null;

            var gameOverCanvas = UiSmokeTestDriver.FindByName("GameOverCanvas");
            Assert.NotNull(gameOverCanvas);
            Assert.IsTrue(gameOverCanvas.activeInHierarchy);

            var restart = UiSmokeTestDriver.FindButtonByText(gameOverCanvas, LocalizationManager.Get("gameover.restart"));
            var quit = UiSmokeTestDriver.FindButtonByText(gameOverCanvas, LocalizationManager.Get("gameover.quit"));
            Assert.NotNull(restart);
            Assert.NotNull(quit);

            Assert.AreSame(restart.gameObject, UiSmokeTestDriver.RaycastButtonThroughEventSystem(restart));
            Assert.AreSame(quit.gameObject, UiSmokeTestDriver.RaycastButtonThroughEventSystem(quit));

            Object.Destroy(relic);
        }

        private static MapNode CreateSelectedNode(NodeType type)
        {
            RunManager.StartRun(maxHp: 80, seed: 112358);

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

        private static RelicData CreateRelic(string name)
        {
            var relic = ScriptableObject.CreateInstance<RelicData>();
            relic.RelicName = name;
            relic.Description = "Smoke test relic.";
            relic.Rarity = RelicRarity.Common;
            return relic;
        }
    }
}
