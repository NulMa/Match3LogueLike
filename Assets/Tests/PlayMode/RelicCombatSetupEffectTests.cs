using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Match3.Tests
{
    public class RelicCombatSetupEffectTests
    {
        private readonly List<UnityEngine.Object> _createdObjects = new();

        [SetUp]
        public void SetUp()
        {
            EventBus.Clear();
            RelicManager.Clear();
            ResetCombatSetup();
            _createdObjects.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            RelicManager.Clear();
            ResetCombatSetup();

            foreach (var createdObject in _createdObjects)
            {
                if (createdObject != null)
                    UnityEngine.Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void RelicManagerAggregatesPhase2CombatSetupEffects()
        {
            RelicManager.AddRelic(CreateRelic(RelicEffectType.WeaknessImmunity, 0));
            RelicManager.AddRelic(CreateRelic(RelicEffectType.FirstTurnCostDown, 1));
            RelicManager.AddRelic(CreateRelic(RelicEffectType.FirstTurnCostDown, 2));
            RelicManager.AddRelic(CreateRelic(RelicEffectType.LowHpDmgReduction, 3));
            RelicManager.AddRelic(CreateRelic(RelicEffectType.SkillResourceBonus, 4));
            RelicManager.AddRelic(CreateRelic(RelicEffectType.HealOnUnblockedDmg, 50));
            RelicManager.AddRelic(CreateRelic(RelicEffectType.BonusSwapInterval, 2));
            RelicManager.AddRelic(CreateRelic(RelicEffectType.GoldPerUnusedGem, 5));
            RelicManager.AddRelic(CreateRelic(RelicEffectType.StartResourceBonus, 6));
            RelicManager.AddRelic(CreateRelic(RelicEffectType.DotDoubleTick, 0));
            RelicManager.AddRelic(CreateRelic(RelicEffectType.ColorCarryover, 0));

            Assert.IsTrue(RelicManager.HasWeaknessImmunity());
            Assert.AreEqual(3, RelicManager.GetFirstTurnCostDown());
            Assert.AreEqual(3, RelicManager.GetLowHpDmgReduction());
            Assert.AreEqual(4, RelicManager.GetSkillResourceBonus());
            Assert.AreEqual(50f, RelicManager.GetHealOnUnblockedDmgPct());
            Assert.AreEqual(2, RelicManager.GetBonusSwapInterval());
            Assert.AreEqual(5, RelicManager.GetGoldPerUnusedGem());
            Assert.AreEqual(6, RelicManager.GetStartResourceBonus());
            Assert.IsTrue(RelicManager.HasDotDoubleTick());
            Assert.IsTrue(RelicManager.HasColorCarryover());
        }

        [UnityTest]
        public IEnumerator CombatSetupWeaknessImmunitySuppressesIncomingWeakness()
        {
            CombatSetup.PlayerMaxHp = 30;
            CombatSetup.PlayerCurrentHp = 30;
            CombatSetup.WeaknessImmunity = true;

            var weakenAction = CreateAction(EnemyActionType.WeakenPlayer, 30, 2);
            var combat = CreateCombatHarness(weakenAction, null, out var player);
            yield return null;

            InvokePrivate(combat, "ExecuteEnemyAction");

            Assert.IsTrue(player.WeaknessImmunity);
            Assert.AreEqual(0, player.EnemyWeaknessPercent);
            Assert.AreEqual(2, player.WeaknessDuration);
        }

        [UnityTest]
        public IEnumerator CombatSetupFirstTurnCostDownFeedsExecutorAndClearsAfterFirstTurn()
        {
            CombatSetup.PlayerMaxHp = 30;
            CombatSetup.PlayerCurrentHp = 30;
            CombatSetup.FirstTurnCostDown = 2;

            SkillsReadyEvent ready = default;
            bool wasReady = false;
            void OnSkillsReady(SkillsReadyEvent evt)
            {
                ready = evt;
                wasReady = true;
            }

            EventBus.Subscribe<SkillsReadyEvent>(OnSkillsReady);
            var startingSkill = CreateSkill(GemColor.Red, 3);
            var combat = CreateCombatHarness(CreateAction(EnemyActionType.Defense, 0, 0), startingSkill, out _);
            yield return null;
            EventBus.Unsubscribe<SkillsReadyEvent>(OnSkillsReady);

            Assert.IsTrue(wasReady);
            Assert.NotNull(ready.Executor);
            Assert.AreEqual(-2, ready.Executor.PlayerRelicCostDelta);

            InvokePrivate(combat, "EnterPlayerInput");
            InvokePrivate(combat, "EnterPlayerInput");

            Assert.AreEqual(0, ready.Executor.PlayerRelicCostDelta);
        }

        [UnityTest]
        public IEnumerator CombatSetupLowHpDamageReductionReducesIncomingAttack()
        {
            CombatSetup.PlayerMaxHp = 20;
            CombatSetup.PlayerCurrentHp = 4;
            CombatSetup.LowHpDmgReduction = 3;

            DamageEvent received = default;
            bool wasReceived = false;
            void OnDamage(DamageEvent evt)
            {
                if (!evt.IsToPlayer) return;
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<DamageEvent>(OnDamage);
            var combat = CreateCombatHarness(CreateAction(EnemyActionType.Attack, 7, 0), null, out var player);
            yield return null;

            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<DamageEvent>(OnDamage);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(4, received.Amount);
            Assert.AreEqual(0, player.CurrentHp);
        }

        [UnityTest]
        public IEnumerator CombatSetupSkillResourceBonusAddsRedResourceOnSkillUse()
        {
            CombatSetup.PlayerMaxHp = 30;
            CombatSetup.PlayerCurrentHp = 30;
            CombatSetup.SkillResourceBonus = 4;

            SkillsReadyEvent ready = default;
            void OnSkillsReady(SkillsReadyEvent evt) => ready = evt;

            EventBus.Subscribe<SkillsReadyEvent>(OnSkillsReady);
            var startingSkill = CreateSkill(GemColor.Blue, 1);
            CreateCombatHarness(CreateAction(EnemyActionType.Defense, 0, 0), startingSkill, out var player);
            player.AddResource(GemColor.Blue, 1);
            yield return null;
            EventBus.Unsubscribe<SkillsReadyEvent>(OnSkillsReady);

            ready.Executor.Execute(ready.Skills[0]);

            Assert.AreEqual(4, player.GetResource(GemColor.Red));
        }

        [UnityTest]
        public IEnumerator CombatSetupStartResourceBonusAddsConfiguredAmountToOneColor()
        {
            CombatSetup.PlayerMaxHp = 30;
            CombatSetup.PlayerCurrentHp = 30;
            CombatSetup.StartResourceBonus = 5;
            int resourceChangedCount = 0;
            ResourceChangedEvent received = default;
            void OnResourceChanged(ResourceChangedEvent evt)
            {
                resourceChangedCount++;
                received = evt;
            }

            EventBus.Subscribe<ResourceChangedEvent>(OnResourceChanged);
            CreateCombatHarness(CreateAction(EnemyActionType.Defense, 0, 0), null, out var player);
            yield return null;
            EventBus.Unsubscribe<ResourceChangedEvent>(OnResourceChanged);

            int total = 0;
            foreach (var amount in player.Resources.Values)
                total += amount;

            Assert.AreEqual(5, total);
            Assert.GreaterOrEqual(resourceChangedCount, 1);
            int eventTotal = 0;
            foreach (var amount in received.Resources.Values)
                eventTotal += amount;
            Assert.AreEqual(5, eventTotal);
        }

        [UnityTest]
        public IEnumerator CombatSetupHealOnUnblockedDamageHealsAfterEnemyAttack()
        {
            CombatSetup.PlayerMaxHp = 30;
            CombatSetup.PlayerCurrentHp = 20;
            CombatSetup.HealOnUnblockedDmgPct = 50f;

            var combat = CreateCombatHarness(CreateAction(EnemyActionType.Attack, 10, 0), null, out var player);
            yield return null;

            InvokePrivate(combat, "ExecuteEnemyAction");

            Assert.AreEqual(15, player.CurrentHp);
        }

        [UnityTest]
        public IEnumerator CombatSetupBonusSwapIntervalAddsSwapOnConfiguredTurn()
        {
            CombatSetup.PlayerMaxHp = 30;
            CombatSetup.PlayerCurrentHp = 30;
            CombatSetup.BonusSwapInterval = 1;

            var combat = CreateCombatHarness(CreateAction(EnemyActionType.Defense, 0, 0), null, out var player);
            yield return null;

            InvokePrivate(combat, "EnterPlayerInput");

            Assert.AreEqual(PlayerEntity.DEFAULT_SWAPS_PER_TURN + 1, player.SwapsRemaining);
        }

        [UnityTest]
        public IEnumerator CombatSetupGoldPerUnusedGemAddsGoldOnVictory()
        {
            CombatSetup.PlayerMaxHp = 30;
            CombatSetup.PlayerCurrentHp = 30;
            CombatSetup.GoldPerUnusedGem = 2;

            var combat = CreateCombatHarness(CreateAction(EnemyActionType.Defense, 0, 0), null, out var player);
            var enemy = GetPrivateField<EnemyEntity>(combat, "_enemy");
            enemy.Data.GoldDrop = 5;
            yield return null;

            player.AddResource(GemColor.Red, 3);
            combat.OnEndTurnPressed();
            enemy.TakeDamage(enemy.CurrentHp);

            RunEndEvent received = default;
            void OnRunEnd(RunEndEvent evt) => received = evt;

            EventBus.Subscribe<RunEndEvent>(OnRunEnd);
            InvokePrivate(combat, "EnterCombatResult");
            EventBus.Unsubscribe<RunEndEvent>(OnRunEnd);

            Assert.IsTrue(received.IsVictory);
            Assert.AreEqual(11, received.GoldEarned);
        }

        [UnityTest]
        public IEnumerator CombatSetupDotDoubleTickDoublesEnemyDotTick()
        {
            CombatSetup.PlayerMaxHp = 30;
            CombatSetup.PlayerCurrentHp = 30;
            CombatSetup.DotDoubleTick = true;

            var combat = CreateCombatHarness(CreateAction(EnemyActionType.Defense, 0, 0), null, out _);
            var enemy = GetPrivateField<EnemyEntity>(combat, "_enemy");
            enemy.ApplyPoison(stacks: 2, damagePerStack: 3);
            yield return null;

            DamageEvent received = default;
            void OnDamage(DamageEvent evt)
            {
                if (!evt.IsToPlayer)
                    received = evt;
            }

            EventBus.Subscribe<DamageEvent>(OnDamage);
            InvokePrivate(combat, "EnterPoisonTick");
            EventBus.Unsubscribe<DamageEvent>(OnDamage);

            Assert.AreEqual(6, received.Amount);
            Assert.AreEqual(24, enemy.CurrentHp);
        }

        [UnityTest]
        public IEnumerator CombatSetupColorCarryoverRequestsPreviousMatchedColorConversion()
        {
            CombatSetup.PlayerMaxHp = 30;
            CombatSetup.PlayerCurrentHp = 30;
            CombatSetup.ColorCarryover = true;

            var combat = CreateCombatHarness(CreateAction(EnemyActionType.Defense, 0, 0), null, out _);
            yield return null;

            EventBus.Emit(new GemMatchedEvent { Color = GemColor.Red, Count = 3, ChainIndex = 0 });
            combat.OnEndTurnPressed();

            GemConvertRequestEvent received = default;
            bool wasReceived = false;
            void OnConvert(GemConvertRequestEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<GemConvertRequestEvent>(OnConvert);
            EventBus.Emit(new GemMatchedEvent { Color = GemColor.Blue, Count = 3, ChainIndex = 0 });
            EventBus.Unsubscribe<GemConvertRequestEvent>(OnConvert);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(GemColor.Red, received.TargetColor);
        }

        private CombatManager CreateCombatHarness(
            EnemyActionData action,
            SkillData startingSkill,
            out PlayerEntity player)
        {
            var host = new GameObject("RelicCombatSetupEffectTestHost");
            _createdObjects.Add(host);

            player = host.AddComponent<PlayerEntity>();
            var enemy = host.AddComponent<EnemyEntity>();
            var combat = host.AddComponent<CombatManager>();

            var enemyData = ScriptableObject.CreateInstance<EnemyData>();
            enemyData.EnemyName = "Setup Effect Enemy";
            enemyData.BaseHp = 30;
            enemyData.ActionSequence = new[] { action };
            _createdObjects.Add(enemyData);

            SetPrivateField(combat, "_player", player);
            SetPrivateField(combat, "_enemy", enemy);
            SetPrivateField(combat, "_enemyData", enemyData);
            SetPrivateField(combat, "_startingSkills",
                startingSkill != null ? new[] { startingSkill } : System.Array.Empty<SkillData>());

            return combat;
        }

        private RelicData CreateRelic(RelicEffectType effectType, float value)
        {
            var relic = ScriptableObject.CreateInstance<RelicData>();
            relic.RelicName = effectType.ToString();
            relic.Rarity = RelicRarity.Common;
            relic.EffectType = effectType;
            relic.Value = value;
            _createdObjects.Add(relic);
            return relic;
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

        private SkillData CreateSkill(GemColor color, int cost)
        {
            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.SkillName = "Setup Effect Skill";
            skill.Category = SkillCategory.Attack;
            skill.Costs = new[]
            {
                new ResourceCost
                {
                    Color = color,
                    Amount = cost,
                },
            };
            skill.BaseDamage = 1;
            skill.BaseHits = 1;
            _createdObjects.Add(skill);
            return skill;
        }

        private static void SetPrivateField<T>(object target, string name, T value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            field.SetValue(target, value);
        }

        private static T GetPrivateField<T>(object target, string name)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            return (T)field.GetValue(target);
        }

        private static void InvokePrivate(object target, string name)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method, $"Missing private method {name}");
            method.Invoke(target, null);
        }

        private static void ResetCombatSetup()
        {
            CombatSetup.PendingEnemy = null;
            CombatSetup.PendingNodeType = NodeType.Combat;
            CombatSetup.StartShieldBonus = 0;
            CombatSetup.SwapBonus = 0;
            CombatSetup.PoisonOnHitBonus = 0;
            CombatSetup.GemWeights = null;
            CombatSetup.SwapCarryover = false;
            CombatSetup.SwapCarryoverMax = 0;
            CombatSetup.PlayerMaxHp = 0;
            CombatSetup.PlayerCurrentHp = 0;
            CombatSetup.HealAtCombatStart = 0;
            CombatSetup.EnterWeakenTurns = 0;
            CombatSetup.StartResourceBonus = 0;
            CombatSetup.FirstTurnCostDown = 0;
            CombatSetup.AttackBonusPct = 0f;
            CombatSetup.AttackBonusPerHit = 0;
            CombatSetup.HealSkillBonus = 0;
            CombatSetup.PoisonSkillBonus = 0;
            CombatSetup.ShieldFlatBonus = 0;
            CombatSetup.SkillResourceBonus = 0;
            CombatSetup.SkillHpCost = 0;
            CombatSetup.SkillHpCostMult = 1f;
            CombatSetup.CostReductionAll = 0;
            CombatSetup.LowHpDmgReduction = 0;
            CombatSetup.HealOnUnblockedDmgPct = 0f;
            CombatSetup.BonusSwapInterval = 0;
            CombatSetup.GoldPerUnusedGem = 0;
            CombatSetup.WeaknessImmunity = false;
            CombatSetup.DotDoubleTick = false;
            CombatSetup.ColorCarryover = false;
        }
    }
}
