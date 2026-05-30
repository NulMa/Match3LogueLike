using System.Collections.Generic;
using System.Reflection;
using Match3.Combat;
using Match3.Core;
using Match3.Data;
using Match3.Roguelike;
using NUnit.Framework;
using UnityEngine;

namespace Match3.Tests
{
    public class ItemDropSystemTests
    {
        private readonly List<Object> _createdObjects = new();

        [SetUp]
        public void SetUp()
        {
            RunState.Clear();
            EventBus.Clear();
            _createdObjects.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            RunState.Clear();
            EventBus.Clear();

            foreach (var obj in _createdObjects)
            {
                if (obj != null)
                    Object.DestroyImmediate(obj);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void PickModifiers_FiltersByApplicableCategory()
        {
            var skill = CreateSkill("Attack Skill", SkillCategory.Attack);
            var attackModifier = CreateModifier("Attack Modifier", SkillCategoryFlags.Attack);
            var healModifier = CreateModifier("Heal Modifier", SkillCategoryFlags.Heal);
            var anyModifier = CreateModifier("Any Modifier", SkillCategoryFlags.Any);
            var noneModifier = CreateModifier("None Modifier", SkillCategoryFlags.None);
            var library = CreateLibrary(attackModifier, healModifier, anyModifier, noneModifier);

            var picked = ItemDropSystem.PickModifiersSeeded(skill, library, 10, 1234);

            Assert.AreEqual(2, picked.Count);
            CollectionAssert.Contains(picked, attackModifier);
            CollectionAssert.Contains(picked, anyModifier);
            CollectionAssert.DoesNotContain(picked, healModifier);
            CollectionAssert.DoesNotContain(picked, noneModifier);
        }

        [Test]
        public void PickModifiers_WhenCountExceedsPool_ReturnsOnlyAvailableModifiersWithoutDuplicates()
        {
            var skill = CreateSkill("Defense Skill", SkillCategory.Defense);
            var first = CreateModifier("First Defense Modifier", SkillCategoryFlags.Defense);
            var second = CreateModifier("Second Defense Modifier", SkillCategoryFlags.Defense);
            var library = CreateLibrary(first, second);

            var picked = ItemDropSystem.PickModifiers(skill, library, null, 5);

            Assert.AreEqual(2, picked.Count);
            CollectionAssert.Contains(picked, first);
            CollectionAssert.Contains(picked, second);
            Assert.AreEqual(picked.Count, new HashSet<SkillModifierData>(picked).Count);
        }

        [Test]
        public void PickModifiersSeeded_WithSameSeed_ReturnsSameOrder()
        {
            var skill = CreateSkill("Buff Skill", SkillCategory.Buff);
            var first = CreateModifier("First Buff Modifier", SkillCategoryFlags.Buff);
            var second = CreateModifier("Second Buff Modifier", SkillCategoryFlags.Buff);
            var third = CreateModifier("Third Buff Modifier", SkillCategoryFlags.Buff);
            var fourth = CreateModifier("Fourth Buff Modifier", SkillCategoryFlags.Buff);
            var library = CreateLibrary(first, second, third, fourth);

            var firstPick = ItemDropSystem.PickModifiersSeeded(skill, library, 4, 9876);
            var secondPick = ItemDropSystem.PickModifiersSeeded(skill, library, 4, 9876);

            CollectionAssert.AreEqual(firstPick, secondPick);
        }

        private SkillData CreateSkill(string name, SkillCategory category)
        {
            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.SkillName = name;
            skill.Category = category;
            _createdObjects.Add(skill);
            return skill;
        }

        private SkillModifierData CreateModifier(string name, SkillCategoryFlags applicableTo)
        {
            var modifier = ScriptableObject.CreateInstance<Mod_DamageFlat>();
            modifier.name = name;
            modifier.ApplicableTo = applicableTo;
            modifier.Rarity = ModifierRarity.Common;
            modifier.Tag = BuildTag.None;
            _createdObjects.Add(modifier);
            return modifier;
        }

        private ModifierLibrary CreateLibrary(params SkillModifierData[] modifiers)
        {
            var library = ScriptableObject.CreateInstance<ModifierLibrary>();
            SetPrivateField(library, "_cache", modifiers);
            _createdObjects.Add(library);
            return library;
        }

        private static void SetPrivateField<T>(object target, string name, T value)
        {
            var field = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(field, $"Missing private field {name}");
            field.SetValue(target, value);
        }
    }
}
