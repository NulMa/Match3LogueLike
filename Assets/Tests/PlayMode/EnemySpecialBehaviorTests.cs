using System.Collections.Generic;
using System.Reflection;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Match3.Tests
{
    public class EnemySpecialBehaviorTests
    {
        private readonly List<Object> _createdObjects = new();

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            RunState.Clear();
            ResetCombatSetup();

            foreach (var createdObject in _createdObjects)
            {
                if (createdObject != null)
                    Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void ReviveOncePreventsFirstLethalDamageAndMarksExplosionPending()
        {
            var enemy = CreateEnemyEntity(
                EnemySpecialBehavior.ReviveOnce,
                baseHp: 100,
                reviveHpPercent: 0.3f);

            enemy.TakeDamage(120);

            Assert.IsTrue(enemy.IsAlive);
            Assert.AreEqual(30, enemy.CurrentHp);
            Assert.IsTrue(enemy.ReviveExplodePending);

            enemy.TakeDamage(40);

            Assert.IsFalse(enemy.IsAlive);
        }

        [Test]
        public void HealHalfDamageTakenRestoresHalfOfAppliedHpDamage()
        {
            var enemy = CreateEnemyEntity(
                EnemySpecialBehavior.HealHalfDamageTaken,
                baseHp: 100);

            enemy.TakeDamage(30);

            Assert.AreEqual(85, enemy.CurrentHp);
        }

        [Test]
        public void ShieldAbsorbStealsConfiguredPlayerShieldBeforeAction()
        {
            var combat = CreateCombatManager(
                CreateAction(EnemyActionType.Defense, 0, 0),
                EnemySpecialBehavior.ShieldAbsorb,
                shieldAbsorbPercent: 50);
            var player = GetPrivateField<PlayerEntity>(combat, "_player");
            var enemy = GetPrivateField<EnemyEntity>(combat, "_enemy");
            player.AddShield(10);

            InvokePrivate(combat, "EnterEnemyTurn");

            Assert.AreEqual(5, player.Shield);
            Assert.AreEqual(5, enemy.Shield);
        }

        [Test]
        public void FleeAtThresholdConsumesSwapAndEmitsFleeWhenCountdownExpires()
        {
            var combat = CreateCombatManager(
                CreateAction(EnemyActionType.Attack, 10, 0),
                EnemySpecialBehavior.FleeAtThreshold,
                fleeHpThreshold: 0.5f,
                fleeCountdownTurns: 1);
            var player = GetPrivateField<PlayerEntity>(combat, "_player");
            var enemy = GetPrivateField<EnemyEntity>(combat, "_enemy");
            player.ResetSwaps();
            enemy.TakeDamage(21);

            bool fled = false;
            SwapUsedEvent swapEvent = default;
            bool swapEventReceived = false;
            void OnFlee(EnemyFleeEvent _) => fled = true;
            void OnSwap(SwapUsedEvent evt)
            {
                swapEvent = evt;
                swapEventReceived = true;
            }

            EventBus.Subscribe<EnemyFleeEvent>(OnFlee);
            EventBus.Subscribe<SwapUsedEvent>(OnSwap);
            InvokePrivate(combat, "EnterEnemyTurn");
            EventBus.Unsubscribe<SwapUsedEvent>(OnSwap);
            EventBus.Unsubscribe<EnemyFleeEvent>(OnFlee);

            Assert.IsTrue(fled);
            Assert.IsTrue(swapEventReceived);
            Assert.AreEqual(3, player.SwapsRemaining);
            Assert.AreEqual(3, swapEvent.SwapsRemaining);
        }

        [Test]
        public void PierceShieldAttackDamagesHpWithoutReducingShield()
        {
            var combat = CreateCombatManager(
                CreateAction(EnemyActionType.Attack, 6, 0),
                EnemySpecialBehavior.PierceShield);
            var player = GetPrivateField<PlayerEntity>(combat, "_player");
            player.AddShield(10);

            InvokePrivate(combat, "ExecuteEnemyAction");

            Assert.AreEqual(94, player.CurrentHp);
            Assert.AreEqual(10, player.Shield);
        }

        [Test]
        public void EscalatingAttacksAddsOneHitAfterEachAttackAction()
        {
            var combat = CreateCombatManager(
                CreateAction(EnemyActionType.Attack, 5, 0),
                EnemySpecialBehavior.EscalatingAttacks);
            var player = GetPrivateField<PlayerEntity>(combat, "_player");
            var enemy = GetPrivateField<EnemyEntity>(combat, "_enemy");

            InvokePrivate(combat, "ExecuteEnemyAction");
            InvokePrivate(combat, "ExecuteEnemyAction");

            Assert.AreEqual(85, player.CurrentHp);
            Assert.AreEqual(3, enemy.CurrentAttackCount);
        }

        [Test]
        public void ReduceSkillGaugeOnAttackSubtractsConfiguredAmountFromAllResources()
        {
            var combat = CreateCombatManager(
                CreateAction(EnemyActionType.Attack, 0, 0),
                EnemySpecialBehavior.ReduceSkillGaugeOnAttack,
                skillGaugeReduceAmount: 2);
            var player = GetPrivateField<PlayerEntity>(combat, "_player");
            player.AddResource(GemColor.Red, 5);
            player.AddResource(GemColor.Blue, 1);
            int resourceChangedCount = 0;
            ResourceChangedEvent received = default;
            void OnResourceChanged(ResourceChangedEvent evt)
            {
                resourceChangedCount++;
                received = evt;
            }

            EventBus.Subscribe<ResourceChangedEvent>(OnResourceChanged);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<ResourceChangedEvent>(OnResourceChanged);

            Assert.AreEqual(3, player.GetResource(GemColor.Red));
            Assert.AreEqual(0, player.GetResource(GemColor.Blue));
            Assert.AreEqual(1, resourceChangedCount);
            Assert.AreEqual(3, received.Resources[GemColor.Red]);
            Assert.AreEqual(0, received.Resources[GemColor.Blue]);
        }

        [Test]
        public void PoisonAttackGaugeDrainEmitsResourceChangedSnapshot()
        {
            var combat = CreateCombatManager(
                CreateAction(EnemyActionType.PoisonAttack, 0, 1),
                EnemySpecialBehavior.ReduceSkillGaugeOnAttack,
                skillGaugeReduceAmount: 3);
            var player = GetPrivateField<PlayerEntity>(combat, "_player");
            player.AddResource(GemColor.Red, 5);
            player.AddResource(GemColor.Blue, 2);
            int resourceChangedCount = 0;
            ResourceChangedEvent received = default;
            void OnResourceChanged(ResourceChangedEvent evt)
            {
                resourceChangedCount++;
                received = evt;
            }

            EventBus.Subscribe<ResourceChangedEvent>(OnResourceChanged);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<ResourceChangedEvent>(OnResourceChanged);

            Assert.AreEqual(2, player.GetResource(GemColor.Red));
            Assert.AreEqual(0, player.GetResource(GemColor.Blue));
            Assert.AreEqual(1, resourceChangedCount);
            Assert.AreEqual(2, received.Resources[GemColor.Red]);
            Assert.AreEqual(0, received.Resources[GemColor.Blue]);
        }

        [Test]
        public void IceOuterOnEnterEmitsOuterIceSpawnAtCombatStart()
        {
            ResetCombatSetup();
            CombatSetup.PlayerMaxHp = 100;
            CombatSetup.PlayerCurrentHp = 100;
            var combat = CreateCombatManager(
                CreateAction(EnemyActionType.Defense, 0, 0),
                EnemySpecialBehavior.IceOuterOnEnter);

            SpawnBoardTileEvent received = default;
            bool wasReceived = false;
            void OnSpawn(SpawnBoardTileEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<SpawnBoardTileEvent>(OnSpawn);
            InvokePrivate(combat, "Start");
            EventBus.Unsubscribe<SpawnBoardTileEvent>(OnSpawn);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(BoardTileType.Ice, received.TileType);
            Assert.AreEqual(14, received.Count);
        }

        [Test]
        public void SelfHealUnblockedDmgRestoresOnlyHpDamageThatBypassesShield()
        {
            var combat = CreateCombatManager(
                CreateAction(EnemyActionType.Attack, 10, 0),
                EnemySpecialBehavior.SelfHealUnblockedDmg);
            var player = GetPrivateField<PlayerEntity>(combat, "_player");
            var enemy = GetPrivateField<EnemyEntity>(combat, "_enemy");
            enemy.TakeDamage(10);
            player.AddShield(4);

            EnemyHpChangedEvent received = default;
            bool wasReceived = false;
            void OnEnemyHpChanged(EnemyHpChangedEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<EnemyHpChangedEvent>(OnEnemyHpChanged);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<EnemyHpChangedEvent>(OnEnemyHpChanged);

            Assert.AreEqual(94, player.CurrentHp);
            Assert.AreEqual(0, player.Shield);
            Assert.AreEqual(36, enemy.CurrentHp);
            Assert.IsTrue(wasReceived);
            Assert.AreEqual(36, received.CurrentHp);
            Assert.AreEqual(40, received.MaxHp);
        }

        [Test]
        public void HealWithPlayerHealMirrorsPlayerHealedEventAmount()
        {
            var combat = CreateCombatManager(
                CreateAction(EnemyActionType.Defense, 0, 0),
                EnemySpecialBehavior.HealWithPlayerHeal);
            var enemy = GetPrivateField<EnemyEntity>(combat, "_enemy");
            enemy.TakeDamage(15);

            EnemyHpChangedEvent received = default;
            bool wasReceived = false;
            void OnEnemyHpChanged(EnemyHpChangedEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<EnemyHpChangedEvent>(OnEnemyHpChanged);
            EventBus.Emit(new PlayerHealedEvent { Amount = 7 });
            EventBus.Unsubscribe<EnemyHpChangedEvent>(OnEnemyHpChanged);

            Assert.AreEqual(32, enemy.CurrentHp);
            Assert.IsTrue(wasReceived);
            Assert.AreEqual(32, received.CurrentHp);
            Assert.AreEqual(40, received.MaxHp);
        }

        [Test]
        public void BonusDmgVsShieldAppliesConfiguredMultiplierBeforeShieldAbsorption()
        {
            var combat = CreateCombatManager(
                CreateAction(EnemyActionType.Attack, 10, 0),
                EnemySpecialBehavior.BonusDmgVsShield,
                bonusDmgMultiplier: 2f);
            var player = GetPrivateField<PlayerEntity>(combat, "_player");
            player.AddShield(3);

            DamageEvent received = default;
            bool wasReceived = false;
            void OnDamage(DamageEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<DamageEvent>(OnDamage);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<DamageEvent>(OnDamage);

            Assert.AreEqual(83, player.CurrentHp);
            Assert.AreEqual(0, player.Shield);
            Assert.IsTrue(wasReceived);
            Assert.AreEqual(20, received.Amount);
            Assert.IsTrue(received.IsToPlayer);
        }

        [Test]
        public void PoisonReflectOnHitAppliesPoisonToPlayerWhenEnemyTakesDamageEvent()
        {
            var combat = CreateCombatManager(
                CreateAction(EnemyActionType.Defense, 0, 0),
                EnemySpecialBehavior.PoisonReflectOnHit);
            var player = GetPrivateField<PlayerEntity>(combat, "_player");
            var enemy = GetPrivateField<EnemyEntity>(combat, "_enemy");

            StatusEffectEvent status = default;
            PlayerStatusChangedEvent playerStatus = default;
            bool statusReceived = false;
            bool playerStatusReceived = false;
            void OnStatus(StatusEffectEvent evt)
            {
                status = evt;
                statusReceived = true;
            }

            void OnPlayerStatus(PlayerStatusChangedEvent evt)
            {
                playerStatus = evt;
                playerStatusReceived = true;
            }

            EventBus.Subscribe<StatusEffectEvent>(OnStatus);
            EventBus.Subscribe<PlayerStatusChangedEvent>(OnPlayerStatus);
            enemy.TakeDamage(5);
            EventBus.Emit(new DamageEvent { Amount = 5, IsToPlayer = false });
            EventBus.Unsubscribe<PlayerStatusChangedEvent>(OnPlayerStatus);
            EventBus.Unsubscribe<StatusEffectEvent>(OnStatus);

            Assert.AreEqual(1, player.PoisonStacks);
            Assert.AreEqual(1, player.PoisonDmgPerStack);
            Assert.IsTrue(statusReceived);
            Assert.AreEqual(StatusEffectType.Poison, status.Type);
            Assert.AreEqual(1, status.Stacks);
            Assert.IsTrue(status.IsToPlayer);
            Assert.IsTrue(playerStatusReceived);
            Assert.AreEqual(1, playerStatus.PoisonStacks);
            Assert.AreEqual(1, playerStatus.PoisonDmgPerStack);
        }

        private EnemyEntity CreateEnemyEntity(
            EnemySpecialBehavior specialBehavior,
            int baseHp = 30,
            float reviveHpPercent = 0.3f)
        {
            var host = new GameObject("EnemySpecialBehaviorEntityHost");
            _createdObjects.Add(host);

            var enemy = host.AddComponent<EnemyEntity>();
            var enemyData = CreateEnemyData(
                new[] { CreateAction(EnemyActionType.Defense, 0, 0) },
                specialBehavior,
                baseHp: baseHp,
                reviveHpPercent: reviveHpPercent);
            enemy.Initialize(enemyData);
            return enemy;
        }

        private CombatManager CreateCombatManager(
            EnemyActionData action,
            EnemySpecialBehavior specialBehavior,
            int shieldAbsorbPercent = 50,
            float fleeHpThreshold = 0.5f,
            int fleeCountdownTurns = 3,
            int skillGaugeReduceAmount = 2,
            float bonusDmgMultiplier = 1.5f)
        {
            var host = new GameObject("EnemySpecialBehaviorCombatHost");
            _createdObjects.Add(host);

            var player = host.AddComponent<PlayerEntity>();
            var enemy = host.AddComponent<EnemyEntity>();
            var combat = host.AddComponent<CombatManager>();

            var enemyData = CreateEnemyData(
                new[] { action },
                specialBehavior,
                shieldAbsorbPercent: shieldAbsorbPercent,
                fleeHpThreshold: fleeHpThreshold,
                fleeCountdownTurns: fleeCountdownTurns,
                skillGaugeReduceAmount: skillGaugeReduceAmount,
                bonusDmgMultiplier: bonusDmgMultiplier);

            enemy.Initialize(enemyData);
            player.InitFromRun(100, 100);

            SetPrivateField(combat, "_player", player);
            SetPrivateField(combat, "_enemy", enemy);
            SetPrivateField(combat, "_enemyData", enemyData);
            SetPrivateField(combat, "_startingSkills", System.Array.Empty<SkillData>());
            SetPrivateField(combat, "_skills", new List<SkillInstance>());
            return combat;
        }

        private EnemyData CreateEnemyData(
            EnemyActionData[] actions,
            EnemySpecialBehavior specialBehavior,
            int baseHp = 40,
            int shieldAbsorbPercent = 50,
            float fleeHpThreshold = 0.5f,
            int fleeCountdownTurns = 3,
            float reviveHpPercent = 0.3f,
            int skillGaugeReduceAmount = 2,
            float bonusDmgMultiplier = 1.5f)
        {
            var enemyData = ScriptableObject.CreateInstance<EnemyData>();
            enemyData.EnemyName = "Special Behavior Enemy";
            enemyData.BaseHp = baseHp;
            enemyData.ActionSequence = actions;
            enemyData.SpecialBehavior = specialBehavior;
            enemyData.ShieldAbsorbPercent = shieldAbsorbPercent;
            enemyData.FleeHpThreshold = fleeHpThreshold;
            enemyData.FleeCountdownTurns = fleeCountdownTurns;
            enemyData.ReviveHpPercent = reviveHpPercent;
            enemyData.SkillGaugeReduceAmount = skillGaugeReduceAmount;
            enemyData.BonusDmgMultiplier = bonusDmgMultiplier;
            _createdObjects.Add(enemyData);
            return enemyData;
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

        private static T GetPrivateField<T>(object target, string name)
        {
            var field = PrivateField(target, name);
            return (T)field.GetValue(target);
        }

        private static void InvokePrivate(object target, string name)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(method, $"Missing private method {name}");
            method.Invoke(target, null);
        }

        private static FieldInfo PrivateField(object target, string name)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            return field;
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
