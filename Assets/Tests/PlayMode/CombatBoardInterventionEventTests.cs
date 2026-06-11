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

        [Test]
        public void SealGemColorEnemyActionDefaultsInvalidGemColorToRed()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.SealGemColor, -999, 4));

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
            Assert.AreEqual(GemColor.Red, received.Color);
            Assert.AreEqual(4, received.Duration);
        }

        [Test]
        public void SealGemColorEnemyActionEmitsPlayerColorSealStatusProjection()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.SealGemColor, (int)GemColor.Purple, 4));

            StatusEffectEvent received = default;
            bool wasReceived = false;
            void OnStatus(StatusEffectEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<StatusEffectEvent>(OnStatus);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<StatusEffectEvent>(OnStatus);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(StatusEffectType.ColorSeal, received.Type);
            Assert.AreEqual(4, received.Stacks);
            Assert.IsTrue(received.IsToPlayer);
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
        public void SpawnDecayTileEnemyActionEmitsConfiguredInitialCounter()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.SpawnDecayTile, 3, 4));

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
            Assert.AreEqual(BoardTileType.Decay, received.TileType);
            Assert.AreEqual(3, received.Count);
            Assert.AreEqual(4, received.InitialCounter);
        }

        [Test]
        public void FloodGemColorEnemyActionEmitsGemConvertRequestWithConfiguredCount()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.FloodGemColor, (int)GemColor.Green, 4));

            GemConvertRequestEvent received = default;
            bool wasReceived = false;
            void OnConvert(GemConvertRequestEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<GemConvertRequestEvent>(OnConvert);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<GemConvertRequestEvent>(OnConvert);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(GemColor.Green, received.TargetColor);
            Assert.AreEqual(4, received.Count);
        }

        [Test]
        public void FloodGemColorEnemyActionEmitsPlayerColorFloodStatusProjection()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.FloodGemColor, (int)GemColor.Green, 4));

            StatusEffectEvent received = default;
            bool wasReceived = false;
            void OnStatus(StatusEffectEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<StatusEffectEvent>(OnStatus);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<StatusEffectEvent>(OnStatus);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(StatusEffectType.ColorFlood, received.Type);
            Assert.AreEqual(4, received.Stacks);
            Assert.IsTrue(received.IsToPlayer);
        }

        [Test]
        public void FloodGemColorEnemyActionDefaultsToOneConversion()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.FloodGemColor, (int)GemColor.Blue, 0));

            GemConvertRequestEvent received = default;
            bool wasReceived = false;
            void OnConvert(GemConvertRequestEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<GemConvertRequestEvent>(OnConvert);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<GemConvertRequestEvent>(OnConvert);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(GemColor.Blue, received.TargetColor);
            Assert.AreEqual(1, received.Count);
        }

        [Test]
        public void FloodGemColorEnemyActionDefaultsInvalidGemColorToRed()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.FloodGemColor, 999, 3));

            GemConvertRequestEvent received = default;
            bool wasReceived = false;
            void OnConvert(GemConvertRequestEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<GemConvertRequestEvent>(OnConvert);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<GemConvertRequestEvent>(OnConvert);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(GemColor.Red, received.TargetColor);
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
        public void EnemyTurnWithHalfHpTileSpawnerEmitsOnlyOnceBelowThreshold()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(
                CreateAction(EnemyActionType.Defense, 0, 0),
                EnemySpecialBehavior.SpawnTilesAtHalfHp,
                BoardTileType.Rock,
                3);
            var enemy = GetPrivateField<EnemyEntity>(combat, "_enemy");
            enemy.TakeDamage(20);
            int spawnCount = 0;
            void OnSpawn(SpawnBoardTileEvent _) => spawnCount++;

            EventBus.Subscribe<SpawnBoardTileEvent>(OnSpawn);
            InvokePrivate(combat, "EnterEnemyTurn");
            InvokePrivate(combat, "EnterEnemyTurn");
            EventBus.Unsubscribe<SpawnBoardTileEvent>(OnSpawn);

            Assert.AreEqual(1, spawnCount);
        }

        [Test]
        public void DemonKingComboThirdPatternEmitsCursedTileBoardEventWhenActionExecutes()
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
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<SpawnBoardTileEvent>(OnSpawn);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(BoardTileType.Cursed, received.TileType);
            Assert.AreEqual(2, received.Count);
        }

        [Test]
        public void EnemyTurnRequestsAttackAnimationBeforeDelayedAction()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.DemonKingCombo, 6, 8));

            EnemyAnimationRequestedEvent received = default;
            bool wasReceived = false;
            void OnAnimation(EnemyAnimationRequestedEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<EnemyAnimationRequestedEvent>(OnAnimation);
            InvokePrivate(combat, "EnterEnemyTurn");
            EventBus.Unsubscribe<EnemyAnimationRequestedEvent>(OnAnimation);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(EnemyAnimationState.Attack, received.State);
            Assert.AreEqual("Board Intervener", received.EnemyName);
            Assert.IsFalse(received.HoldLastFrame);
        }

        [Test]
        public void MirrorAttackUsesPlayerAttackSkillDamage()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.MirrorAttack, 0, 0));
            var player = GetPrivateField<PlayerEntity>(combat, "_player");
            var attackSkill = new SkillInstance(CreateSkill(SkillCategory.Attack, baseDamage: 10));
            attackSkill.AddModifier(CreateModifier<Mod_DamageFlat>(modifier => modifier.Amount = 7));
            SetPrivateField(combat, "_skills", new List<SkillInstance>
            {
                new SkillInstance(CreateSkill(SkillCategory.Defense, baseShield: 12)),
                attackSkill,
            });

            DamageEvent damage = default;
            PlayerHpChangedEvent hp = default;
            bool damageReceived = false;
            bool hpReceived = false;
            void OnDamage(DamageEvent evt)
            {
                damage = evt;
                damageReceived = true;
            }

            void OnHp(PlayerHpChangedEvent evt)
            {
                hp = evt;
                hpReceived = true;
            }

            EventBus.Subscribe<DamageEvent>(OnDamage);
            EventBus.Subscribe<PlayerHpChangedEvent>(OnHp);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<DamageEvent>(OnDamage);
            EventBus.Unsubscribe<PlayerHpChangedEvent>(OnHp);

            Assert.AreEqual(63, player.CurrentHp);
            Assert.IsTrue(damageReceived);
            Assert.AreEqual(17, damage.Amount);
            Assert.IsTrue(damage.IsToPlayer);
            Assert.IsTrue(hpReceived);
            Assert.AreEqual(63, hp.CurrentHp);
        }

        [Test]
        public void MirrorAttackFallsBackToDefaultDamageWhenNoAttackSkillExists()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.MirrorAttack, 0, 0));
            var player = GetPrivateField<PlayerEntity>(combat, "_player");
            SetPrivateField(combat, "_skills", new List<SkillInstance>
            {
                new SkillInstance(CreateSkill(SkillCategory.Defense, baseShield: 12)),
            });

            InvokePrivate(combat, "ExecuteEnemyAction");

            Assert.AreEqual(70, player.CurrentHp);
        }

        [Test]
        public void MirrorDefenseUsesPlayerDefenseSkillShield()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.MirrorDefense, 0, 0));
            var enemy = GetPrivateField<EnemyEntity>(combat, "_enemy");
            var defenseSkill = new SkillInstance(CreateSkill(SkillCategory.Defense, baseShield: 10));
            defenseSkill.AddModifier(CreateModifier<Mod_ShieldFlat>(modifier => modifier.Amount = 4));
            SetPrivateField(combat, "_skills", new List<SkillInstance>
            {
                new SkillInstance(CreateSkill(SkillCategory.Attack, baseDamage: 17)),
                defenseSkill,
            });

            EnemyHpChangedEvent hp = default;
            bool hpReceived = false;
            void OnHp(EnemyHpChangedEvent evt)
            {
                hp = evt;
                hpReceived = true;
            }

            EventBus.Subscribe<EnemyHpChangedEvent>(OnHp);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<EnemyHpChangedEvent>(OnHp);

            Assert.AreEqual(14, enemy.Shield);
            Assert.IsTrue(hpReceived);
            Assert.AreEqual(enemy.CurrentHp, hp.CurrentHp);
        }

        [Test]
        public void MirrorDefenseFallsBackToDefaultShieldWhenNoDefenseSkillExists()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.MirrorDefense, 0, 0));
            var enemy = GetPrivateField<EnemyEntity>(combat, "_enemy");
            SetPrivateField(combat, "_skills", new List<SkillInstance>
            {
                new SkillInstance(CreateSkill(SkillCategory.Attack, baseDamage: 17)),
            });

            InvokePrivate(combat, "ExecuteEnemyAction");

            Assert.AreEqual(10, enemy.Shield);
        }

        [Test]
        public void DemonKingComboFirstPatternAttacksAndAddsShield()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.DemonKingCombo, 6, 8));
            var player = GetPrivateField<PlayerEntity>(combat, "_player");
            var enemy = GetPrivateField<EnemyEntity>(combat, "_enemy");

            DamageEvent damage = default;
            bool damageReceived = false;
            void OnDamage(DamageEvent evt)
            {
                damage = evt;
                damageReceived = true;
            }

            EventBus.Subscribe<DamageEvent>(OnDamage);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<DamageEvent>(OnDamage);

            Assert.AreEqual(74, player.CurrentHp);
            Assert.AreEqual(8, enemy.Shield);
            Assert.IsTrue(damageReceived);
            Assert.AreEqual(6, damage.Amount);
            Assert.IsTrue(damage.IsToPlayer);
            Assert.AreEqual(1, GetPrivateField<int>(combat, "_demonKingComboIndex"));
        }

        [Test]
        public void DemonKingComboSecondPatternChargesAndWeakensPlayer()
        {
            EventBus.Clear();
            var combat = CreateCombatManager(CreateAction(EnemyActionType.DemonKingCombo, 6, 8));
            var player = GetPrivateField<PlayerEntity>(combat, "_player");
            SetPrivateField(combat, "_demonKingComboIndex", 1);

            StatusEffectEvent received = default;
            PlayerStatusChangedEvent status = default;
            bool boardEventReceived = false;
            bool wasReceived = false;
            void OnStatus(StatusEffectEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            void OnStatusChanged(PlayerStatusChangedEvent evt)
            {
                status = evt;
            }

            void OnSpawn(SpawnBoardTileEvent _)
            {
                boardEventReceived = true;
            }

            EventBus.Subscribe<StatusEffectEvent>(OnStatus);
            EventBus.Subscribe<PlayerStatusChangedEvent>(OnStatusChanged);
            EventBus.Subscribe<SpawnBoardTileEvent>(OnSpawn);
            InvokePrivate(combat, "ExecuteEnemyAction");
            EventBus.Unsubscribe<StatusEffectEvent>(OnStatus);
            EventBus.Unsubscribe<PlayerStatusChangedEvent>(OnStatusChanged);
            EventBus.Unsubscribe<SpawnBoardTileEvent>(OnSpawn);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(StatusEffectType.Weakness, received.Type);
            Assert.IsTrue(received.IsToPlayer);
            Assert.AreEqual(20, player.EnemyWeaknessPercent);
            Assert.AreEqual(2, player.WeaknessDuration);
            Assert.AreEqual(20, status.WeaknessPercent);
            Assert.AreEqual(2, status.WeaknessDuration);
            Assert.AreEqual(2f, GetPrivateField<float>(combat, "_enemyChargeMult"));
            Assert.IsFalse(boardEventReceived);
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

        [Test]
        public void EnemyNextActionDisplaysBuffedSubActionAttackValue()
        {
            EventBus.Clear();
            var primary = CreateAction(EnemyActionType.Buff, 0, 50);
            var followUp = CreateAction(EnemyActionType.Attack, 10, 0);
            primary.SubAction = followUp;
            var combat = CreateCombatManager(primary);

            EnemyCountdownChangedEvent received = default;
            bool wasReceived = false;
            void OnCountdown(EnemyCountdownChangedEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<EnemyCountdownChangedEvent>(OnCountdown);
            InvokePrivate(combat, "EmitEnemyNextAction");
            EventBus.Unsubscribe<EnemyCountdownChangedEvent>(OnCountdown);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(2, received.Actions.Length);
            Assert.AreSame(primary, received.Actions[0]);
            Assert.AreSame(followUp, received.Actions[1]);
            Assert.AreEqual(15, received.DisplayAttackValue);
        }

        [Test]
        public void EnemyNextActionDisplaysDefaultBuffedSubActionAttackValue()
        {
            EventBus.Clear();
            var primary = CreateAction(EnemyActionType.Buff, 0, 0);
            var followUp = CreateAction(EnemyActionType.Attack, 10, 0);
            primary.SubAction = followUp;
            var combat = CreateCombatManager(primary);

            EnemyCountdownChangedEvent received = default;
            bool wasReceived = false;
            void OnCountdown(EnemyCountdownChangedEvent evt)
            {
                received = evt;
                wasReceived = true;
            }

            EventBus.Subscribe<EnemyCountdownChangedEvent>(OnCountdown);
            InvokePrivate(combat, "EmitEnemyNextAction");
            EventBus.Unsubscribe<EnemyCountdownChangedEvent>(OnCountdown);

            Assert.IsTrue(wasReceived);
            Assert.AreEqual(20, received.DisplayAttackValue);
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

        private SkillData CreateSkill(
            SkillCategory category,
            int baseDamage = 0,
            int baseShield = 0)
        {
            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.Category = category;
            skill.BaseDamage = baseDamage;
            skill.BaseShield = baseShield;
            _createdObjects.Add(skill);
            return skill;
        }

        private T CreateModifier<T>(System.Action<T> configure = null) where T : SkillModifierData
        {
            var modifier = ScriptableObject.CreateInstance<T>();
            configure?.Invoke(modifier);
            _createdObjects.Add(modifier);
            return modifier;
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
