using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using Match3.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Match3.Tests
{
    public class CombatTurnTransitionUiSmokeTests
    {
        private readonly List<Object> _createdObjects = new();

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            UiSmokeTestDriver.DestroyByName("CombatTurnTransitionSmokeEventSystem");
            UiSmokeTestDriver.DestroyByName("CombatTurnTransitionSmokeCombat");
            UiSmokeTestDriver.DestroyByName("CombatTurnTransitionSmokeCanvas");

            foreach (var createdObject in _createdObjects)
            {
                if (createdObject != null)
                    Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        [UnityTest]
        public IEnumerator EndTurnButtonRestoresPlayerInputUiAndFullSwapCount()
        {
            EventBus.Clear();
            LocalizationManager.SetLanguage("en");
            UiSmokeTestDriver.EnsureEventSystem("CombatTurnTransitionSmokeEventSystem");

            int swapEventCount = 0;
            int lastRemaining = -1;
            int lastPerTurn = -1;
            bool turnEnded = false;

            System.Action<SwapUsedEvent> onSwapUsed = evt =>
            {
                swapEventCount++;
                lastRemaining = evt.SwapsRemaining;
                lastPerTurn = evt.SwapsPerTurn;
            };
            System.Action<TurnEndedEvent> onTurnEnded = _ => turnEnded = true;

            EventBus.Subscribe(onSwapUsed);
            EventBus.Subscribe(onTurnEnded);

            try
            {
                var combat = CreateCombatManager();
                var canvas = CreateTurnUi(combat, out var endTurnButton, out var swapText);

                yield return null;

                Assert.AreEqual(PlayerEntity.DEFAULT_SWAPS_PER_TURN, lastRemaining);
                Assert.AreEqual(PlayerEntity.DEFAULT_SWAPS_PER_TURN, lastPerTurn);
                Assert.AreEqual(
                    LocalizationManager.Get("swap.count", PlayerEntity.DEFAULT_SWAPS_PER_TURN, PlayerEntity.DEFAULT_SWAPS_PER_TURN),
                    swapText.text);
                Assert.AreSame(endTurnButton.gameObject, UiSmokeTestDriver.RaycastButtonThroughEventSystem(endTurnButton));

                EventBus.Emit(new SwapExecutedEvent());
                yield return null;

                Assert.AreEqual(PlayerEntity.DEFAULT_SWAPS_PER_TURN - 1, lastRemaining);
                Assert.AreEqual(PlayerEntity.DEFAULT_SWAPS_PER_TURN, lastPerTurn);

                UiSmokeTestDriver.ClickThroughEventSystem(endTurnButton);
                yield return WaitUntilOrTimeout(
                    () => turnEnded
                          && swapEventCount >= 3
                          && lastRemaining == PlayerEntity.DEFAULT_SWAPS_PER_TURN
                          && lastPerTurn == PlayerEntity.DEFAULT_SWAPS_PER_TURN,
                    1f);

                Assert.IsTrue(turnEnded, "End-turn UI click did not emit TurnEndedEvent.");
                Assert.AreEqual(PlayerEntity.DEFAULT_SWAPS_PER_TURN, lastRemaining);
                Assert.AreEqual(PlayerEntity.DEFAULT_SWAPS_PER_TURN, lastPerTurn);
                Assert.AreEqual(
                    LocalizationManager.Get("swap.count", PlayerEntity.DEFAULT_SWAPS_PER_TURN, PlayerEntity.DEFAULT_SWAPS_PER_TURN),
                    swapText.text);
                Assert.IsTrue(endTurnButton.interactable);
                Assert.IsTrue(canvas.activeInHierarchy);
                Assert.AreSame(endTurnButton.gameObject, UiSmokeTestDriver.RaycastButtonThroughEventSystem(endTurnButton));
            }
            finally
            {
                EventBus.Unsubscribe(onSwapUsed);
                EventBus.Unsubscribe(onTurnEnded);
            }
        }

        private CombatManager CreateCombatManager()
        {
            var host = new GameObject("CombatTurnTransitionSmokeCombat");
            var player = host.AddComponent<PlayerEntity>();
            var enemy = host.AddComponent<EnemyEntity>();
            var combat = host.AddComponent<CombatManager>();
            player.InitFromRun(80, 80);

            var enemyAction = ScriptableObject.CreateInstance<EnemyActionData>();
            enemyAction.ActionType = EnemyActionType.Defense;
            enemyAction.Value = 0;
            _createdObjects.Add(enemyAction);

            var enemyData = ScriptableObject.CreateInstance<EnemyData>();
            enemyData.EnemyName = "Smoke Defender";
            enemyData.BaseHp = 20;
            enemyData.ActionSequence = new[] { enemyAction };
            _createdObjects.Add(enemyData);

            SetPrivateField(combat, "_player", player);
            SetPrivateField(combat, "_enemy", enemy);
            SetPrivateField(combat, "_enemyData", enemyData);
            SetPrivateField(combat, "_startingSkills", System.Array.Empty<SkillData>());

            return combat;
        }

        private static GameObject CreateTurnUi(CombatManager combat, out Button endTurnButton, out TMP_Text swapText)
        {
            var canvasObject = new GameObject("CombatTurnTransitionSmokeCanvas");
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<GraphicRaycaster>();

            var listenerObject = new GameObject("CombatTurnTransitionSmokeAudioListener");
            listenerObject.transform.SetParent(canvasObject.transform, false);
            listenerObject.AddComponent<AudioListener>();

            var textObject = new GameObject("SwapCountText");
            textObject.transform.SetParent(canvasObject.transform, false);
            var textRect = textObject.AddComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0.5f, 0.5f);
            textRect.anchorMax = new Vector2(0.5f, 0.5f);
            textRect.anchoredPosition = new Vector2(0f, 80f);
            textRect.sizeDelta = new Vector2(240f, 48f);
            swapText = textObject.AddComponent<TextMeshProUGUI>();

            var transitionBar = textObject.AddComponent<TransitionBarUI>();
            SetPrivateField(transitionBar, "_swapCountText", swapText);

            var buttonObject = new GameObject("EndTurnButton");
            buttonObject.transform.SetParent(canvasObject.transform, false);
            var buttonRect = buttonObject.AddComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.5f, 0.5f);
            buttonRect.anchorMax = new Vector2(0.5f, 0.5f);
            buttonRect.anchoredPosition = Vector2.zero;
            buttonRect.sizeDelta = new Vector2(180f, 64f);
            buttonObject.AddComponent<Image>();
            endTurnButton = buttonObject.AddComponent<Button>();
            endTurnButton.onClick.AddListener(combat.OnEndTurnPressed);

            return canvasObject;
        }

        private static IEnumerator WaitUntilOrTimeout(System.Func<bool> predicate, float seconds)
        {
            float timeoutAt = Time.realtimeSinceStartup + seconds;
            while (!predicate() && Time.realtimeSinceStartup < timeoutAt)
                yield return null;
        }

        private static void SetPrivateField<T>(object target, string name, T value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            field.SetValue(target, value);
        }
    }
}
