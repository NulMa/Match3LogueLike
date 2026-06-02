using System.Collections.Generic;
using System.Reflection;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using NUnit.Framework;
using UnityEngine;

namespace Match3.Tests
{
    public class CombatPlayerDebuffEventTests
    {
        private readonly List<Object> _createdObjects = new();

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            foreach (var obj in _createdObjects)
            {
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void PoisonAttack_EmitsPlayerPoisonStatusSnapshotAndAppliedEffect()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.PoisonAttack, 7, 3));

            var probe = new EventProbe();
            probe.Subscribe();
            InvokePrivate(combat, "ExecuteEnemyAction");
            probe.Unsubscribe();

            Assert.IsTrue(probe.StatusChangedReceived);
            Assert.AreEqual(3, probe.StatusChanged.PoisonStacks);
            Assert.AreEqual(1, probe.StatusChanged.PoisonDmgPerStack);
            Assert.AreEqual(0, probe.StatusChanged.WeaknessPercent);
            Assert.IsTrue(probe.EffectReceived);
            Assert.AreEqual(StatusEffectType.Poison, probe.Effect.Type);
            Assert.AreEqual(3, probe.Effect.Stacks);
            Assert.IsTrue(probe.Effect.IsToPlayer);
        }

        [Test]
        public void WeakenAttack_EmitsPlayerWeaknessStatusSnapshotAndAppliedEffect()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.WeakenAttack, 6, 35));

            var probe = new EventProbe();
            probe.Subscribe();
            InvokePrivate(combat, "ExecuteEnemyAction");
            probe.Unsubscribe();

            Assert.IsTrue(probe.StatusChangedReceived);
            Assert.AreEqual(35, probe.StatusChanged.WeaknessPercent);
            Assert.AreEqual(2, probe.StatusChanged.WeaknessDuration);
            Assert.IsTrue(probe.EffectReceived);
            Assert.AreEqual(StatusEffectType.Weakness, probe.Effect.Type);
            Assert.AreEqual(2, probe.Effect.Stacks);
            Assert.IsTrue(probe.Effect.IsToPlayer);
        }

        [Test]
        public void WeakenPlayer_EmitsConfiguredWeaknessStatusSnapshotAndAppliedEffect()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.WeakenPlayer, 30, 4));

            var probe = new EventProbe();
            probe.Subscribe();
            InvokePrivate(combat, "ExecuteEnemyAction");
            probe.Unsubscribe();

            Assert.IsTrue(probe.StatusChangedReceived);
            Assert.AreEqual(30, probe.StatusChanged.WeaknessPercent);
            Assert.AreEqual(4, probe.StatusChanged.WeaknessDuration);
            Assert.IsTrue(probe.EffectReceived);
            Assert.AreEqual(StatusEffectType.Weakness, probe.Effect.Type);
            Assert.AreEqual(4, probe.Effect.Stacks);
            Assert.IsTrue(probe.Effect.IsToPlayer);
        }

        [Test]
        public void IncreaseSkillCost_EmitsSkillCostStatusSnapshot()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.IncreaseSkillCost, 2, 5));

            var probe = new EventProbe();
            probe.Subscribe();
            InvokePrivate(combat, "ExecuteEnemyAction");
            probe.Unsubscribe();

            Assert.IsTrue(probe.StatusChangedReceived);
            Assert.AreEqual(2, probe.StatusChanged.SkillCostBonus);
            Assert.AreEqual(5, probe.StatusChanged.SkillCostDuration);
            Assert.IsFalse(probe.EffectReceived);
        }

        [Test]
        public void ApplyEnemyWeakness_WhenWeakerReapplies_PreservesStrongerPercentAndExtendsDuration()
        {
            var player = CreatePlayerEntity();

            player.ApplyEnemyWeakness(40, 3);
            player.ApplyEnemyWeakness(15, 2);

            Assert.AreEqual(40, player.EnemyWeaknessPercent);
            Assert.AreEqual(5, player.WeaknessDuration);
        }

        [Test]
        public void ApplyEnemyWeakness_WhenStrongerReapplies_UpgradesPercentAndExtendsDuration()
        {
            var player = CreatePlayerEntity();

            player.ApplyEnemyWeakness(20, 2);
            player.ApplyEnemyWeakness(45, 4);

            Assert.AreEqual(45, player.EnemyWeaknessPercent);
            Assert.AreEqual(6, player.WeaknessDuration);
        }

        [Test]
        public void ApplySkillCostIncrease_WhenWeakerReapplies_PreservesStrongerBonusAndLongerDuration()
        {
            var player = CreatePlayerEntity();

            player.ApplySkillCostIncrease(3, 5);
            player.ApplySkillCostIncrease(1, 2);

            Assert.AreEqual(3, player.SkillCostBonus);
            Assert.AreEqual(5, player.SkillCostBonusDuration);
        }

        private CombatManager CreateCombatManager(EnemyActionData action)
        {
            var host = new GameObject("CombatPlayerDebuffEventHost");
            _createdObjects.Add(host);

            var player = host.AddComponent<PlayerEntity>();
            var enemy = host.AddComponent<EnemyEntity>();
            var combat = host.AddComponent<CombatManager>();

            var enemyData = ScriptableObject.CreateInstance<EnemyData>();
            enemyData.EnemyName = "Player Debuffer";
            enemyData.BaseHp = 30;
            enemyData.ActionSequence = new[] { action };
            _createdObjects.Add(enemyData);

            enemy.Initialize(enemyData);
            player.InitFromRun(80, 80);

            SetPrivateField(combat, "_player", player);
            SetPrivateField(combat, "_enemy", enemy);
            SetPrivateField(combat, "_skills", new List<SkillInstance>());
            return combat;
        }

        private PlayerEntity CreatePlayerEntity()
        {
            var host = new GameObject("CombatPlayerDebuffPlayerHost");
            _createdObjects.Add(host);
            return host.AddComponent<PlayerEntity>();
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
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            field.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string name)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method, $"Missing private method {name}");
            method.Invoke(target, null);
        }

        private sealed class EventProbe
        {
            public bool StatusChangedReceived;
            public PlayerStatusChangedEvent StatusChanged;
            public bool EffectReceived;
            public StatusEffectEvent Effect;

            public void Subscribe()
            {
                EventBus.Subscribe<PlayerStatusChangedEvent>(OnStatusChanged);
                EventBus.Subscribe<StatusEffectEvent>(OnStatusEffect);
            }

            public void Unsubscribe()
            {
                EventBus.Unsubscribe<PlayerStatusChangedEvent>(OnStatusChanged);
                EventBus.Unsubscribe<StatusEffectEvent>(OnStatusEffect);
            }

            private void OnStatusChanged(PlayerStatusChangedEvent evt)
            {
                StatusChanged = evt;
                StatusChangedReceived = true;
            }

            private void OnStatusEffect(StatusEffectEvent evt)
            {
                Effect = evt;
                EffectReceived = true;
            }
        }
    }
}
