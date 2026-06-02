using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class LocalizationManagerRuntimeSmokeTests
    {
        [TearDown]
        public void TearDown()
        {
            LocalizationManager.SetLanguage("en");
        }

        [Test]
        public void MissingLanguageFallsBackToEnglishTable()
        {
            LocalizationManager.SetLanguage("zz_missing_language");

            Assert.AreEqual("Unknown Enemy", LocalizationManager.Get("enemy.name.unknown"));
        }

        [Test]
        public void MissingKeyReturnsKey()
        {
            LocalizationManager.SetLanguage("en");

            Assert.AreEqual("missing.runtime.key", LocalizationManager.Get("missing.runtime.key"));
        }

        [Test]
        public void FormattedKeysSubstituteRuntimeArguments()
        {
            LocalizationManager.SetLanguage("en");

            Assert.AreEqual("HP 7 / 80", LocalizationManager.Get("map.hp", 7, 80));
        }

        [TestCase("en")]
        [TestCase("ko")]
        public void EnemyActionIntentKeysAreLocalized(string language)
        {
            LocalizationManager.SetLanguage(language);

            AssertLocalized("enemy.action.short.attack");
            AssertLocalized("enemy.action.short.defense");
            AssertLocalized("enemy.action.short.buff");
            AssertLocalized("enemy.action.short.debuff");
            AssertLocalized("enemy.action.short.heal");
            AssertLocalized("enemy.action.short.poison");
            AssertLocalized("enemy.action.short.weaken");
            AssertLocalized("enemy.action.short.cost");
            AssertLocalized("enemy.action.short.shield");
            AssertLocalized("enemy.action.short.seal");
            AssertLocalized("enemy.action.short.spawn");
            AssertLocalized("enemy.action.short.flood");
            AssertLocalized("enemy.action.short.weaken_attack");
            AssertLocalized("enemy.action.short.mirror");
            AssertLocalized("enemy.action.short.combo");
            AssertLocalized("enemy.action.short.default");

            AssertLocalized("enemy.action.attack.title");
            AssertLocalized("enemy.action.attack.body", 5);
            AssertLocalized("enemy.action.defense.title");
            AssertLocalized("enemy.action.defense.body", 5);
            AssertLocalized("enemy.action.buff.title");
            AssertLocalized("enemy.action.buff.body", 50);
            AssertLocalized("enemy.action.debuff.title");
            AssertLocalized("enemy.action.debuff.body");
            AssertLocalized("enemy.action.heal.title");
            AssertLocalized("enemy.action.heal.body", 5);
            AssertLocalized("enemy.action.poison.title");
            AssertLocalized("enemy.action.poison.body", 5, 2);
            AssertLocalized("enemy.action.weaken.title");
            AssertLocalized("enemy.action.weaken.body", 20, 2);
            AssertLocalized("enemy.action.cost.title");
            AssertLocalized("enemy.action.cost.body", 1, 2);
            AssertLocalized("enemy.action.shield.title");
            AssertLocalized("enemy.action.shield.body", 7);
            AssertLocalized("enemy.action.seal.title");
            AssertLocalized("enemy.action.seal.body");
            AssertLocalized("enemy.action.spawn.title");
            AssertLocalized("enemy.action.spawn.body");
            AssertLocalized("enemy.action.flood.title");
            AssertLocalized("enemy.action.flood.body", 3);
            AssertLocalized("enemy.action.weaken_attack.title");
            AssertLocalized("enemy.action.weaken_attack.body", 6, 20);
            AssertLocalized("enemy.action.mirror.title");
            AssertLocalized("enemy.action.mirror.body");
            AssertLocalized("enemy.action.combo.title");
            AssertLocalized("enemy.action.combo.body", 6, 8);
            AssertLocalized("enemy.action.special.title");
            AssertLocalized("enemy.action.special.body");
        }

        [TestCase("en")]
        [TestCase("ko")]
        public void CombatStatusKeysAreLocalized(string language)
        {
            LocalizationManager.SetLanguage(language);

            AssertLocalized("status.poison.title");
            AssertLocalized("status.poison.body", 2, 1);
            AssertLocalized("status.bleed.title");
            AssertLocalized("status.bleed.body", 2, 1);
            AssertLocalized("status.burn.title");
            AssertLocalized("status.burn.body", 2);
            AssertLocalized("status.weakness.title");
            AssertLocalized("status.weakness.body", 20, 2);
            AssertLocalized("status.color_seal.title");
            AssertLocalized("status.color_seal.body");
            AssertLocalized("status.color_flood.title");
            AssertLocalized("status.color_flood.body");
            AssertLocalized("status.skill_cost_up.title");
            AssertLocalized("status.skill_cost_up.body", 1, 2);
            AssertLocalized("status.short.poison");
            AssertLocalized("status.short.bleed");
            AssertLocalized("status.short.burn");
            AssertLocalized("status.short.weakness");
            AssertLocalized("status.short.color_seal");
            AssertLocalized("status.short.color_flood");
            AssertLocalized("status.short.skill_cost_up");
            AssertLocalized("status.short.unknown");
            AssertLocalized("status.unknown.title");
            AssertLocalized("status.unknown.body");
        }

        [TestCase("en")]
        [TestCase("ko")]
        public void GeneratedBattleUiKeysAreLocalized(string language)
        {
            LocalizationManager.SetLanguage(language);

            AssertLocalized("combat.victory");
            AssertLocalized("combat.defeat");
            AssertLocalized("combat.gold_earned", 12);
            AssertLocalized("gameover.title");
            AssertLocalized("gameover.gold", 12);
            AssertLocalized("gameover.restart");
            AssertLocalized("gameover.quit");
            AssertLocalized("tutorial.first.title");
            AssertLocalized("tutorial.first.match");
            AssertLocalized("tutorial.first.skill");
            AssertLocalized("tutorial.first.intent");
            AssertLocalized("tutorial.first.reward");
            AssertLocalized("tutorial.first.close");
            AssertLocalized("tutorial.first.step", 2);
            AssertLocalized("modifier_reward.choose_skill");
            AssertLocalized("modifier_reward.upgrade_skill", "Strike");
            AssertLocalized("modifier_reward.unlock_skill", "Guard");
            AssertLocalized("modifier_reward.rare_label", "Bonus");
            AssertLocalized("relic_reward.title");
            AssertLocalized("relic_reward.gold", 12);
            AssertLocalized("relic_reward.take");
            AssertLocalized("relic_reward.no_reward");
            AssertLocalized("relic_reward.rarity_label", "Rare", "Mirror Shard");
            AssertLocalized("node.shop.item_price", "Blink", 70);
            AssertLocalized("rarity.common");
            AssertLocalized("rarity.rare");
            AssertLocalized("rarity.cursed");
            AssertLocalized("skill.cost_item", "Red", 2);
            AssertLocalized("skill.attack_bonus", 3);
            AssertLocalized("skill.dmg_multi", 5, 2);
            AssertLocalized("skill.dmg_single", 5);
            AssertLocalized("skill.shield", 4);
            AssertLocalized("skill.heal", 6);
            AssertLocalized("skill.burn", 2);
            AssertLocalized("skill.weakness", 20, 2);
            AssertLocalized("skill.modifier_bonus", "Bonus");
            AssertLocalized("swap.count", 3, 4);
        }

        private static void AssertLocalized(string key, params object[] args)
        {
            string value = LocalizationManager.Get(key, args);
            Assert.AreNotEqual(key, value, $"Missing localization key: {key}");
            Assert.IsFalse(string.IsNullOrWhiteSpace(value), $"Empty localization value: {key}");
        }
    }
}
