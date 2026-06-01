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

        private PlayerEntity CreatePlayer(int currentHp, int maxHp)
        {
            var go = new GameObject("SkillExecutorTestPlayer");
            _createdObjects.Add(go);
            var player = go.AddComponent<PlayerEntity>();
            player.InitFromRun(maxHp, currentHp);
            return player;
        }

        private EnemyEntity CreateEnemy(int maxHp)
        {
            var data = ScriptableObject.CreateInstance<EnemyData>();
            data.BaseHp = maxHp;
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
