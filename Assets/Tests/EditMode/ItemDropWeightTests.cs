using Match3.Combat;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;
using NUnit.Framework;
using UnityEngine;

namespace Match3.Tests
{
    public class ItemDropWeightTests
    {
        private SkillData _skill;
        private SkillModifierData _ownedModifier;
        private SkillModifierData _candidateModifier;
        private ModifierDropConfig _config;

        [SetUp]
        public void SetUp()
        {
            EventBus.Clear();
            RunState.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            RunState.Clear();

            Destroy(_skill);
            Destroy(_ownedModifier);
            Destroy(_candidateModifier);
            Destroy(_config);
        }

        [Test]
        public void GetModifierWeight_UsesRarityBaseWeight()
        {
            _config = CreateConfig(commonWeight: 80f, rareWeight: 15f, tagBonus: 3f);
            var common = CreateModifier("Common", ModifierRarity.Common, BuildTag.None);
            var rare = CreateModifier("Rare", ModifierRarity.Rare, BuildTag.None);

            Assert.AreEqual(80f, ItemDropSystem.GetModifierWeight(common, _config));
            Assert.AreEqual(15f, ItemDropSystem.GetModifierWeight(rare, _config));

            Destroy(common);
            Destroy(rare);
        }

        [Test]
        public void GetModifierWeight_AddsOwnedTagBonusDeterministically()
        {
            _skill = CreateSkill("Tagged Skill");
            _ownedModifier = CreateModifier("Owned Flame", ModifierRarity.Common, BuildTag.Flame);
            _candidateModifier = CreateModifier("Candidate Flame", ModifierRarity.Common, BuildTag.Flame);
            _config = CreateConfig(commonWeight: 80f, rareWeight: 15f, tagBonus: 2.5f);

            RunState.UnlockSkill(_skill);
            RunState.AddModifier(_skill, _ownedModifier);

            Assert.AreEqual(82.5f, ItemDropSystem.GetModifierWeight(_candidateModifier, _config));
        }

        [Test]
        public void GetModifierWeight_ClampsNegativeConfigWeight()
        {
            _candidateModifier = CreateModifier("Negative", ModifierRarity.Common, BuildTag.None);
            _config = CreateConfig(commonWeight: -10f, rareWeight: -5f, tagBonus: 0f);

            Assert.AreEqual(0f, ItemDropSystem.GetModifierWeight(_candidateModifier, _config));
        }

        private static SkillData CreateSkill(string name)
        {
            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.name = name;
            skill.SkillName = name;
            skill.Category = SkillCategory.Attack;
            return skill;
        }

        private static SkillModifierData CreateModifier(string name, ModifierRarity rarity, BuildTag tag)
        {
            var modifier = ScriptableObject.CreateInstance<Mod_DamageFlat>();
            modifier.name = name;
            modifier.Rarity = rarity;
            modifier.ApplicableTo = SkillCategoryFlags.Attack;
            modifier.Tag = tag;
            return modifier;
        }

        private static ModifierDropConfig CreateConfig(float commonWeight, float rareWeight, float tagBonus)
        {
            var config = ScriptableObject.CreateInstance<ModifierDropConfig>();
            config.CommonWeight = commonWeight;
            config.RareWeight = rareWeight;
            config.TagBonusPerStack = tagBonus;
            return config;
        }

        private static void Destroy(Object obj)
        {
            if (obj != null)
                Object.DestroyImmediate(obj);
        }
    }
}
