using System.Collections.Generic;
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

        [Test]
        public void PickRelicsSeeded_ExcludesCursedAndOwnedRelicsByDefault()
        {
            var common = CreateRelic("Common Relic", RelicRarity.Common);
            var rare = CreateRelic("Rare Relic", RelicRarity.Rare);
            var cursed = CreateRelic("Cursed Relic", RelicRarity.Cursed);
            RelicManager.AddRelic(common);

            var picked = RelicDropSystem.PickRelicsSeeded(
                new[] { common, rare, cursed },
                3,
                1234);

            Assert.AreEqual(1, picked.Length);
            Assert.AreSame(rare, picked[0]);

            RelicManager.Clear();
            Destroy(common);
            Destroy(rare);
            Destroy(cursed);
        }

        [Test]
        public void PickRelicsSeeded_ExcludesDuplicateRelicReferences()
        {
            var first = CreateRelic("First Relic", RelicRarity.Common);
            var second = CreateRelic("Second Relic", RelicRarity.Common);

            var picked = RelicDropSystem.PickRelicsSeeded(
                new[] { first, first, second, second },
                4,
                4321);

            Assert.AreEqual(2, picked.Length);
            Assert.AreEqual(2, new HashSet<RelicData>(picked).Count);
            Assert.That(picked, Has.Some.SameAs(first));
            Assert.That(picked, Has.Some.SameAs(second));

            Destroy(first);
            Destroy(second);
        }

        [Test]
        public void ResolveRelicPool_UsesInjectedRelicLibraryWhenAvailable()
        {
            var first = CreateRelic("Library First", RelicRarity.Common);
            var second = CreateRelic("Library Second", RelicRarity.Rare);
            var library = ScriptableObject.CreateInstance<RelicLibrary>();
            library.Relics = new[] { first, null, second };

            var pool = RelicDropSystem.ResolveRelicPool(library);

            Assert.AreEqual(3, pool.Length);
            Assert.AreSame(first, pool[0]);
            Assert.IsNull(pool[1]);
            Assert.AreSame(second, pool[2]);

            Destroy(library);
            Destroy(first);
            Destroy(second);
        }

        [Test]
        public void GetRelicWeight_UsesRarityConfigAndClampsNegativeWeights()
        {
            var common = CreateRelic("Common Relic", RelicRarity.Common);
            var rare = CreateRelic("Rare Relic", RelicRarity.Rare);
            var cursed = CreateRelic("Cursed Relic", RelicRarity.Cursed);
            var config = ScriptableObject.CreateInstance<RelicDropConfig>();
            config.CommonWeight = 70f;
            config.RareWeight = 25f;
            config.CursedWeight = -10f;

            Assert.AreEqual(70f, RelicDropSystem.GetRelicWeight(common, config));
            Assert.AreEqual(25f, RelicDropSystem.GetRelicWeight(rare, config));
            Assert.AreEqual(0f, RelicDropSystem.GetRelicWeight(cursed, config));

            Destroy(common);
            Destroy(rare);
            Destroy(cursed);
            Destroy(config);
        }

        [Test]
        public void PickUnlockCandidatesSeeded_ExcludesOwnedUnlockedNullAndDuplicates()
        {
            var owned = CreateSkill("Owned");
            var unlocked = CreateSkill("Unlocked");
            var first = CreateSkill("First Candidate");
            var second = CreateSkill("Second Candidate");

            var picked = SkillRewardSystem.PickUnlockCandidatesSeeded(
                new[] { owned, null, first, unlocked, first, second },
                new[] { owned },
                new[] { unlocked },
                3,
                2468);

            Assert.AreEqual(2, picked.Length);
            Assert.That(picked, Has.Some.SameAs(first));
            Assert.That(picked, Has.Some.SameAs(second));
            Assert.That(picked, Has.None.SameAs(owned));
            Assert.That(picked, Has.None.SameAs(unlocked));

            Destroy(owned);
            Destroy(unlocked);
            Destroy(first);
            Destroy(second);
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

        private static RelicData CreateRelic(string name, RelicRarity rarity)
        {
            var relic = ScriptableObject.CreateInstance<RelicData>();
            relic.name = name;
            relic.RelicName = name;
            relic.Rarity = rarity;
            return relic;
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
