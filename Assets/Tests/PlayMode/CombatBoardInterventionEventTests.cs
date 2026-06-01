using System.Collections.Generic;
using System.Reflection;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using NUnit.Framework;
using UnityEngine;

namespace Match3.Tests
{
    public class CombatBoardInterventionEventTests
    {
        private readonly List<Object> _createdObjects = new();

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            foreach (var createdObject in _createdObjects)
            {
                if (createdObject != null)
                    Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void SealGemColorEnemyActionEmitsGemColorSealedEventWithDefaultDuration()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.SealGemColor, (int)GemColor.Yellow, 0));

            GemColorSealedEvent received = default;
            bool wasReceived = false;
            void OnSealed(GemColorSealedEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<GemColorSealedEvent>(OnSealed);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<GemColorSealedEvent>(OnSealed);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(GemColor.Yellow, received.Color);
            Assert.AreEqual(2, received.Duration);
        }

        [Test]
        public void SealGemColorEnemyActionUsesConfiguredDuration()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.SealGemColor, (int)GemColor.Purple, 4));

            GemColorSealedEvent received = default;
            bool wasReceived = false;
            void OnSealed(GemColorSealedEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<GemColorSealedEvent>(OnSealed);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<GemColorSealedEvent>(OnSealed);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(GemColor.Purple, received.Color);
            Assert.AreEqual(4, received.Duration);
        }

        [TestCase(EnemyActionType.SpawnCursedTile, BoardTileType.Cursed)]
        [TestCase(EnemyActionType.SpawnRockTile, BoardTileType.Rock)]
        [TestCase(EnemyActionType.SpawnDecayTile, BoardTileType.Decay)]
        [TestCase(EnemyActionType.SpawnIceTile, BoardTileType.Ice)]
        public void SpawnTileEnemyActionsEmitMatchingSpawnBoardTileEvent(
            EnemyActionType actionType,
            BoardTileType expectedTileType)
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(actionType, 3, 0));

            SpawnBoardTileEvent received = default;
            bool wasReceived = false;
            void OnSpawn(SpawnBoardTileEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<SpawnBoardTileEvent>(OnSpawn);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<SpawnBoardTileEvent>(OnSpawn);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(expectedTileType, received.TileType);
            Assert.AreEqual(3, received.Count);
        }

        [Test]
        public void EnemyTurnWithHalfHpTileSpawnerEmitsConfiguredBoardTileEventBeforeAction()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(
                CreateAction(EnemyActionType.Defense, 0, 0),
                EnemySpecialBehavior.SpawnTilesAtHalfHp,
                BoardTileType.Decay,
                4);
            var enemy = GetPrivateField<EnemyEntity>(combat, "_enemy");
            enemy.TakeDamage(20);

            SpawnBoardTileEvent received = default;
            bool wasReceived = false;
            void OnSpawn(SpawnBoardTileEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<SpawnBoardTileEvent>(OnSpawn);
            InvokePrivate(combat, "EnterEnemyTurn");
            EventBus.Unsubscribe<SpawnBoardTileEvent>(OnSpawn);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(BoardTileType.Decay, received.TileType);
            Assert.AreEqual(4, received.Count);
        }

        [Test]
        public void DemonKingComboThirdPatternEmitsCursedTileBoardEventDuringEnemyTurn()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.DemonKingCombo, 6, 8));
            SetPrivateField(combat, "_demonKingComboIndex", 2);

            SpawnBoardTileEvent received = default;
            bool wasReceived = false;
            void OnSpawn(SpawnBoardTileEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<SpawnBoardTileEvent>(OnSpawn);
            InvokePrivate(combat, "EnterEnemyTurn");
            EventBus.Unsubscribe<SpawnBoardTileEvent>(OnSpawn);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(BoardTileType.Cursed, received.TileType);
            Assert.AreEqual(2, received.Count);
        }

        [Test]
        public void EnemyActionSubActionExecutesPrimaryAndSecondaryWithoutSkippingNextSequenceAction()
        {
            EventBus.Clear();
            var primary = CreateAction(EnemyActionType.Attack, 7, 0);
            primary.SubAction = CreateAction(EnemyActionType.WeakenPlayer, 30, 3);
            var next = CreateAction(EnemyActionType.Defense, 0, 0);
            var combat = CreateCombatManager(new[] { primary, next });
            var player = GetPrivateField<PlayerEntity>(combat, "_player");
            var enemy = GetPrivateField<EnemyEntity>(combat, "_enemy");

            InvokePrivate(combat, "ExecuteEnemyAction");

            Assert.AreEqual(73, player.CurrentHp);
            Assert.AreEqual(30, player.EnemyWeaknessPercent);
            Assert.AreEqual(3, player.WeaknessDuration);
            Assert.AreSame(next, enemy.CurrentAction);
        }

        [Test]
        public void EnemyActionSubActionUsesPrimaryBuffForFollowUpAttack()
        {
            EventBus.Clear();
            var primary = CreateAction(EnemyActionType.Buff, 0, 50);
            primary.SubAction = CreateAction(EnemyActionType.Attack, 10, 0);
            var combat = CreateCombatManager(primary);
            var player = GetPrivateField<PlayerEntity>(combat, "_player");

            InvokePrivate(combat, "ExecuteEnemyAction");

            Assert.AreEqual(65, player.CurrentHp);
        }

        private CombatManager CreateCombatManager(
            EnemyActionData action,
            EnemySpecialBehavior specialBehavior = EnemySpecialBehavior.None,
            BoardTileType spawnTileType = BoardTileType.Rock,
            int spawnTileCount = 2)
        {
            return CreateCombatManager(
                new[] { action },
                specialBehavior,
                spawnTileType,
                spawnTileCount);
        }

        private CombatManager CreateCombatManager(
            EnemyActionData[] actions,
            EnemySpecialBehavior specialBehavior = EnemySpecialBehavior.None,
            BoardTileType spawnTileType = BoardTileType.Rock,
            int spawnTileCount = 2)
        {
            var host = new GameObject("CombatBoardInterventionEventHost");
            _createdObjects.Add(host);

            var player = host.AddComponent<PlayerEntity>();
            var enemy = host.AddComponent<EnemyEntity>();
            var combat = host.AddComponent<CombatManager>();

            var enemyData = ScriptableObject.CreateInstance<EnemyData>();
            enemyData.EnemyName = "Board Intervener";
            enemyData.BaseHp = 30;
            enemyData.ActionSequence = actions;
            enemyData.SpecialBehavior = specialBehavior;
            enemyData.SpawnTileType = spawnTileType;
            enemyData.SpawnTileCount = spawnTileCount;
            _createdObjects.Add(enemyData);

            enemy.Initialize(enemyData);
            player.InitFromRun(80, 80);

            SetPrivateField(combat, "_player", player);
            SetPrivateField(combat, "_enemy", enemy);
            SetPrivateField(combat, "_skills", new List<SkillInstance>());
            return combat;
        }

        private EnemyActionData CreateAction(EnemyActionType actionType, int value, int secondaryValue)
        {
            var action = ScriptableObject.CreateInstance<EnemyActionData>();
            action.ActionType = actionType;
            action.Value = value;
            action.SecondaryValue = secondaryValue;
            _createdObjects.Add(action);
            return action;
        }

        private static void SetPrivateField<T>(object target, string name, T value)
        {
            var field = PrivateField(target, name);
            field.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string name)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method, $"Missing private method {name}");
            method.Invoke(target, null);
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
