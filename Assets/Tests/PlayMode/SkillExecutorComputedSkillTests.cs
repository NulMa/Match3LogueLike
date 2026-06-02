using System;
using System.Collections.Generic;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using NUnit.Framework;
using UnityEngine;

namespace Match3.Tests
{
    public class SkillExecutorComputedSkillTests
    {
        private readonly List<UnityEngine.Object> _createdObjects = new();

        [SetUp]
        public void SetUp()
        {
            EventBus.Clear();
            _createdObjects.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();

            foreach (var obj in _createdObjects)
            {
                if (obj != null)
                    UnityEngine.Object.DestroyImmediate(obj);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void Execute_WithResourceOnUseModifier_AddsPrimarySkillResourceAfterCost()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20);
            var skill = CreateSkill(SkillCategory.Buff, GemColor.Purple, cost: 1);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_ResourceOnUse>(modifier => modifier.Amount = 3));
            player.AddResource(GemColor.Purple, 1);

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(3, player.GetResource(GemColor.Purple));
        }

        [Test]
        public void Execute_WithLifestealModifier_HealsOncePerAttackHit()
        {
            var player = CreatePlayer(currentHp: 20, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20);
            var skill = CreateSkill(SkillCategory.Attack, GemColor.Red, baseDamage: 2, baseHits: 2);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_Lifesteal>(modifier => modifier.Amount = 3));

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(16, enemy.CurrentHp);
            Assert.AreEqual(26, player.CurrentHp);
        }

        [Test]
        public void Execute_AttackAgainstBossShield_AbsorbsDamageBeforeHp()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20, EnemySpecialBehavior.BossShieldPhase);
            enemy.InitBossShield(12);
            var skill = CreateSkill(SkillCategory.Attack, GemColor.Red, baseDamage: 5, baseHits: 1);
            var instance = new SkillInstance(skill);

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(7, enemy.BossShieldHp);
            Assert.AreEqual(20, enemy.CurrentHp);
            Assert.IsFalse(enemy.IsBossCharging);
        }

        [Test]
        public void Execute_AttackBreaksBossShield_StartsConfiguredChargeAndAppliesOverflow()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20, EnemySpecialBehavior.BossShieldPhase, bossChargeTurns: 3);
            enemy.InitBossShield(7);
            var skill = CreateSkill(SkillCategory.Attack, GemColor.Red, baseDamage: 10, baseHits: 1);
            var instance = new SkillInstance(skill);

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(0, enemy.BossShieldHp);
            Assert.AreEqual(17, enemy.CurrentHp);
            Assert.IsTrue(enemy.IsBossCharging);
            Assert.IsFalse(enemy.BossChargeReady);
        }

        [Test]
        public void Execute_HealAttackAgainstBossShield_RoutesThroughShield()
        {
            var player = CreatePlayer(currentHp: 20, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20, EnemySpecialBehavior.BossShieldPhase);
            enemy.InitBossShield(5);
            var skill = CreateSkill(SkillCategory.Heal, GemColor.Green, baseHeal: 4);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_HealAttack>(modifier => modifier.Amount = 3));

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(2, enemy.BossShieldHp);
            Assert.AreEqual(20, enemy.CurrentHp);
            Assert.AreEqual(24, player.CurrentHp);
        }

        [Test]
        public void EnemyTakeDamageAgainstBossShield_AbsorbsDamageBeforeHp()
        {
            var enemy = CreateEnemy(maxHp: 20, EnemySpecialBehavior.BossShieldPhase);
            enemy.InitBossShield(6);

            enemy.TakeDamage(4);

            Assert.AreEqual(2, enemy.BossShieldHp);
            Assert.AreEqual(20, enemy.CurrentHp);
            Assert.IsFalse(enemy.IsBossCharging);
        }

        [Test]
        public void EnemyTakeDamageBreaksBossShield_StartsConfiguredChargeAndAppliesOverflow()
        {
            var enemy = CreateEnemy(maxHp: 20, EnemySpecialBehavior.BossShieldPhase, bossChargeTurns: 3);
            enemy.InitBossShield(6);

            enemy.TakeDamage(9);

            Assert.AreEqual(0, enemy.BossShieldHp);
            Assert.AreEqual(17, enemy.CurrentHp);
            Assert.IsTrue(enemy.IsBossCharging);
        }

        [Test]
        public void ProcessDotTickAgainstBossShield_RoutesDotDamageThroughShield()
        {
            var enemy = CreateEnemy(maxHp: 20, EnemySpecialBehavior.BossShieldPhase);
            enemy.InitBossShield(8);
            enemy.ApplyPoison(stacks: 1, damagePerStack: 5);

            var (poisonDmg, bleedDmg) = enemy.ProcessDotTick();

            Assert.AreEqual(5, poisonDmg);
            Assert.AreEqual(0, bleedDmg);
            Assert.AreEqual(3, enemy.BossShieldHp);
            Assert.AreEqual(20, enemy.CurrentHp);
        }

        [Test]
        public void Execute_MultiHitAttackAfterPhaseTransition_RoutesLaterHitsIntoBossShield()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 40, EnemySpecialBehavior.BossShieldPhase, bossChargeTurns: 2);
            var skill = CreateSkill(SkillCategory.Attack, GemColor.Red, baseDamage: 15, baseHits: 2);
            var instance = new SkillInstance(skill);
            bool phaseShieldInitialized = false;
            var executor = new SkillExecutor(
                player,
                enemy,
                afterEnemyHpDamage: () =>
                {
                    if (!phaseShieldInitialized && enemy.CurrentHp <= 25)
                    {
                        phaseShieldInitialized = true;
                        enemy.InitBossShield(10);
                    }
                });

            executor.Execute(instance);

            Assert.AreEqual(0, enemy.BossShieldHp);
            Assert.AreEqual(20, enemy.CurrentHp);
            Assert.IsTrue(enemy.IsBossCharging);
        }

        [Test]
        public void Execute_LethalAttack_DoesNotInvokePhaseTransitionCallback()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 10, EnemySpecialBehavior.BossShieldPhase);
            var skill = CreateSkill(SkillCategory.Attack, GemColor.Red, baseDamage: 20, baseHits: 1);
            var instance = new SkillInstance(skill);
            bool callbackInvoked = false;
            var executor = new SkillExecutor(
                player,
                enemy,
                afterEnemyHpDamage: () => callbackInvoked = true);

            executor.Execute(instance);

            Assert.IsFalse(enemy.IsAlive);
            Assert.IsFalse(callbackInvoked);
        }

        [Test]
        public void Execute_WithResourceOnHitModifier_AddsPrimarySkillResourcePerHit()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 30);
            var skill = CreateSkill(SkillCategory.Attack, GemColor.Red, baseDamage: 1, baseHits: 3);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_ResourceOnHit>(modifier => modifier.Amount = 2));

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(27, enemy.CurrentHp);
            Assert.AreEqual(6, player.GetResource(GemColor.Red));
        }

        [Test]
        public void Execute_WithConditionalAttackModifiers_CombinesExecuteCurseAndVenomDamage()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 40);
            enemy.TakeDamage(30);
            enemy.ApplyPoison(stacks: 1, damagePerStack: 1);

            var skill = CreateSkill(SkillCategory.Attack, GemColor.Red, baseDamage: 2, baseHits: 1);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_Execute>(modifier => modifier.Multiplier = 2f));
            instance.AddModifier(CreateModifier<Mod_CurseAmplify>(modifier => modifier.Percent = 0.5f));
            instance.AddModifier(CreateModifier<Mod_VenomStrike>(modifier => modifier.Amount = 3));

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(1, enemy.CurrentHp);
        }

        [Test]
        public void Execute_WithHealOnShieldModifier_HealsWhenDefenseAddsShield()
        {
            var player = CreatePlayer(currentHp: 18, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20);
            var skill = CreateSkill(SkillCategory.Defense, GemColor.Blue, baseShield: 7);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_HealOnShield>(modifier => modifier.Amount = 4));

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(7, player.Shield);
            Assert.AreEqual(22, player.CurrentHp);
        }

        [Test]
        public void Execute_WithResourceOnShieldModifier_AddsPrimarySkillResourceWhenShielded()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20);
            var skill = CreateSkill(SkillCategory.Defense, GemColor.Blue, baseShield: 5);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_ResourceOnShield>(modifier => modifier.Amount = 2));

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(5, player.Shield);
            Assert.AreEqual(2, player.GetResource(GemColor.Blue));
        }

        [Test]
        public void Execute_WithPoisonCleanseModifier_CleansesOnePlayerPoisonStackOnHealSkill()
        {
            var player = CreatePlayer(currentHp: 18, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20);
            var skill = CreateSkill(SkillCategory.Heal, GemColor.Green, baseHeal: 5);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_PoisonCleanse>());
            player.ApplyPoison(stacks: 3, dmgPerStack: 2);

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(23, player.CurrentHp);
            Assert.AreEqual(2, player.PoisonStacks);
            Assert.AreEqual(2, player.PoisonDmgPerStack);
        }

        [Test]
        public void Execute_WithHealUtilityModifiers_AddsShieldResourceAndDamagesEnemy()
        {
            var player = CreatePlayer(currentHp: 18, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20);
            var skill = CreateSkill(SkillCategory.Heal, GemColor.Green, baseHeal: 5);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_HealShield>(modifier => modifier.Amount = 4));
            instance.AddModifier(CreateModifier<Mod_ResourceOnHeal>(modifier => modifier.Amount = 2));
            instance.AddModifier(CreateModifier<Mod_HealAttack>(modifier => modifier.Amount = 3));

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(23, player.CurrentHp);
            Assert.AreEqual(4, player.Shield);
            Assert.AreEqual(2, player.GetResource(GemColor.Green));
            Assert.AreEqual(17, enemy.CurrentHp);
        }

        [Test]
        public void Execute_WithShieldOnBuffModifier_AddsShieldForBuffSkill()
        {
            var player = CreatePlayer(currentHp: 25, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20);
            var skill = CreateSkill(SkillCategory.Buff, GemColor.Yellow, baseAttackBonus: 2);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_ShieldOnBuff>(modifier => modifier.Amount = 6));

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(6, player.Shield);
            Assert.AreEqual(2, player.TurnAttackBonus);
        }

        [Test]
        public void Execute_WithCommonUseModifiers_ReturnsResourceAddsSwapAndTracksGold()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20);
            var skill = CreateSkill(SkillCategory.Buff, GemColor.Yellow, cost: 1, baseAttackBonus: 1);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_ResourceReturn>(modifier => modifier.Amount = 2));
            instance.AddModifier(CreateModifier<Mod_SwapOnUse>(modifier => modifier.Amount = 1));
            instance.AddModifier(CreateModifier<Mod_GoldOnUse>(modifier => modifier.Amount = 9));
            player.AddResource(GemColor.Yellow, 1);
            player.ResetSwaps();

            var executor = new SkillExecutor(player, enemy);
            executor.Execute(instance);

            Assert.AreEqual(2, player.GetResource(GemColor.Yellow));
            Assert.AreEqual(PlayerEntity.DEFAULT_SWAPS_PER_TURN + 1, player.SwapsRemaining);
            Assert.AreEqual(9, executor.ConsumePendingGold());
            Assert.AreEqual(0, executor.ConsumePendingGold());
        }

        [Test]
        public void Execute_WithReactiveDefenseModifiers_StoresEnemyTurnEffects()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20);
            var skill = CreateSkill(SkillCategory.Defense, GemColor.Blue, baseShield: 5);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_Thorns>(modifier => modifier.Amount = 3));
            instance.AddModifier(CreateModifier<Mod_CounterAttack>(modifier => modifier.Amount = 4));
            instance.AddModifier(CreateModifier<Mod_ShieldPersist>());

            var executor = new SkillExecutor(player, enemy);
            executor.Execute(instance);

            Assert.AreEqual(5, player.Shield);
            Assert.AreEqual(3, executor.ActiveThorns);
            Assert.AreEqual(4, executor.ActiveCounterAttack);
            Assert.IsTrue(executor.HasShieldPersist);
        }

        [Test]
        public void Execute_WithWeaknessStrikeModifier_AddsWeaknessDurationDamage()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20);
            enemy.ApplyWeakness(percent: 20, duration: 3);
            var skill = CreateSkill(SkillCategory.Attack, GemColor.Red, baseDamage: 2, baseHits: 1);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_WeaknessStrike>());

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(15, enemy.CurrentHp);
        }

        [Test]
        public void EnemyWeakness_ReapplyStrongerPercentUpgradesAndExtendsDuration()
        {
            var enemy = CreateEnemy(maxHp: 20);

            enemy.ApplyWeakness(percent: 20, duration: 2);
            enemy.ApplyWeakness(percent: 50, duration: 3);

            Assert.AreEqual(50, enemy.WeaknessPercent);
            Assert.AreEqual(5, enemy.StatusEffects[0].Duration);

            enemy.AdvanceAction();

            Assert.AreEqual(50, enemy.WeaknessPercent);
            Assert.AreEqual(4, enemy.StatusEffects[0].Duration);
        }

        [Test]
        public void Execute_WithBleedRawModifier_AppliesDiminishingBleedTick()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 30);
            var skill = CreateSkill(SkillCategory.Debuff, GemColor.Purple);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_Bleed>(modifier => modifier.RawAmount = 50));

            new SkillExecutor(player, enemy).Execute(instance);
            var (poisonDmg, bleedDmg) = enemy.ProcessDotTick();

            Assert.AreEqual(0, poisonDmg);
            Assert.AreEqual(10, bleedDmg);
            Assert.AreEqual(20, enemy.CurrentHp);
        }

        [Test]
        public void EnemyPoison_ReapplyStrongerDamageKeepsCombinedStacks()
        {
            var enemy = CreateEnemy(maxHp: 30);

            enemy.ApplyPoison(stacks: 1, damagePerStack: 2);
            enemy.ApplyPoison(stacks: 2, damagePerStack: 5);

            var (poisonDmg, bleedDmg) = enemy.ProcessDotTick();

            Assert.AreEqual(15, poisonDmg);
            Assert.AreEqual(0, bleedDmg);
            Assert.AreEqual(15, enemy.CurrentHp);
            Assert.AreEqual(2, enemy.StatusEffects[0].Stacks);
        }

        [Test]
        public void EnemyBleed_ReapplyStrongerDamageKeepsCombinedStacks()
        {
            var enemy = CreateEnemy(maxHp: 30);

            enemy.ApplyBleed(stacks: 1, damagePerStack: 2);
            enemy.ApplyBleed(stacks: 2, damagePerStack: 5);

            var (poisonDmg, bleedDmg) = enemy.ProcessDotTick();

            Assert.AreEqual(0, poisonDmg);
            Assert.AreEqual(15, bleedDmg);
            Assert.AreEqual(15, enemy.CurrentHp);
            Assert.AreEqual(2, enemy.StatusEffects[0].Stacks);
        }

        [Test]
        public void Execute_WithGuaranteedDoubleHealAndMultiplier_HealsScaledAmount()
        {
            var player = CreatePlayer(currentHp: 10, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20);
            var skill = CreateSkill(SkillCategory.Heal, GemColor.Green, baseHeal: 4);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_HealMultiplier>(modifier => modifier.Multiplier = 1.5f));
            instance.AddModifier(CreateModifier<Mod_DoubleHeal>(modifier => modifier.Chance = 1f));

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(22, player.CurrentHp);
        }

        [Test]
        public void Execute_WithBuffUtilityModifiers_HealsAddsSwapAndScalesAttackBonus()
        {
            var player = CreatePlayer(currentHp: 20, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20);
            var skill = CreateSkill(SkillCategory.Buff, GemColor.Yellow, baseAttackBonus: 2);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_AttackBonusMult>(modifier => modifier.Multiplier = 1.5f));
            instance.AddModifier(CreateModifier<Mod_HealOnBuff>(modifier => modifier.Amount = 4));
            instance.AddModifier(CreateModifier<Mod_SwapOnBuff>(modifier => modifier.Amount = 2));
            player.ResetSwaps();

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(24, player.CurrentHp);
            Assert.AreEqual(3, player.TurnAttackBonus);
            Assert.AreEqual(PlayerEntity.DEFAULT_SWAPS_PER_TURN + 2, player.SwapsRemaining);
        }

        [Test]
        public void Execute_WithBuffDurationModifier_CarriesAttackBonusIntoNextTurn()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20);
            var skill = CreateSkill(SkillCategory.Buff, GemColor.Yellow, baseAttackBonus: 2);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_BuffDuration>(modifier => modifier.Amount = 1));

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(2, player.TurnAttackBonus);

            player.ResetTurnAttackBonus();

            Assert.AreEqual(2, player.TurnAttackBonus);

            player.ResetTurnAttackBonus();

            Assert.AreEqual(0, player.TurnAttackBonus);
        }

        [Test]
        public void Execute_WithComboBonusActive_ScalesAttackDamage()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 20);
            var skill = CreateSkill(SkillCategory.Attack, GemColor.Red, baseDamage: 4, baseHits: 1);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_ComboBonus>(modifier => modifier.Percent = 0.5f));
            var executor = new SkillExecutor(player, enemy);
            executor.SetComboActive(true);

            executor.Execute(instance);

            Assert.AreEqual(14, enemy.CurrentHp);
        }

        [Test]
        public void Execute_WithBurnPerDamage_EmitsBurnStacksFromTotalDamage()
        {
            var player = CreatePlayer(currentHp: 30, maxHp: 30);
            var enemy = CreateEnemy(maxHp: 30);
            var skill = CreateSkill(SkillCategory.Attack, GemColor.Red, baseDamage: 4, baseHits: 3);
            var instance = new SkillInstance(skill);
            instance.AddModifier(CreateModifier<Mod_BurnPerDamage>(modifier => modifier.DamagePerStack = 5));
            int burnStacks = 0;
            EventBus.Subscribe<StatusEffectEvent>(evt =>
            {
                if (!evt.IsToPlayer && evt.Type == StatusEffectType.Burn)
                    burnStacks += evt.Stacks;
            });

            new SkillExecutor(player, enemy).Execute(instance);

            Assert.AreEqual(18, enemy.CurrentHp);
            Assert.AreEqual(2, burnStacks);
        }

        private PlayerEntity CreatePlayer(int currentHp, int maxHp)
        {
            var go = new GameObject("SkillExecutorTestPlayer");
            _createdObjects.Add(go);
            var player = go.AddComponent<PlayerEntity>();
            player.InitFromRun(maxHp, currentHp);
            return player;
        }

        private EnemyEntity CreateEnemy(
            int maxHp,
            EnemySpecialBehavior specialBehavior = EnemySpecialBehavior.None,
            int bossChargeTurns = 5)
        {
            var data = ScriptableObject.CreateInstance<EnemyData>();
            data.BaseHp = maxHp;
            data.SpecialBehavior = specialBehavior;
            data.BossChargeturns = bossChargeTurns;
            _createdObjects.Add(data);

            var go = new GameObject("SkillExecutorTestEnemy");
            _createdObjects.Add(go);
            var enemy = go.AddComponent<EnemyEntity>();
            enemy.Initialize(data);
            return enemy;
        }

        private SkillData CreateSkill(
            SkillCategory category,
            GemColor color,
            int cost = 0,
            int baseDamage = 0,
            int baseHits = 0,
            int baseShield = 0,
            int baseHeal = 0,
            int baseAttackBonus = 0)
        {
            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.Category = category;
            skill.Costs = new[]
            {
                new ResourceCost
                {
                    Color = color,
                    Amount = cost,
                },
            };
            skill.BaseDamage = baseDamage;
            skill.BaseHits = baseHits;
            skill.BaseShield = baseShield;
            skill.BaseHeal = baseHeal;
            skill.BaseAttackBonus = baseAttackBonus;
            _createdObjects.Add(skill);
            return skill;
        }

        private T CreateModifier<T>(Action<T> configure = null) where T : SkillModifierData
        {
            var modifier = ScriptableObject.CreateInstance<T>();
            configure?.Invoke(modifier);
            _createdObjects.Add(modifier);
            return modifier;
        }
    }
}
