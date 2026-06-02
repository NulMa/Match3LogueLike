using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Match3.Core.Remote;
using Match3.Data;
using NUnit.Framework;
using UnityEngine;

namespace Match3.Tests
{
    public class RemoteDataServiceTests
    {
        [Test]
        public async Task FetchAsync_UsesRemoteJsonAndWritesCache()
        {
            var cache = new MemoryRemoteDataCache();
            var service = new RemoteDataService(
                (_, _) => Task.FromResult("{\"version\":\"1.0.0\",\"enemies\":[{\"id\":\"Enemy_Wolf\",\"baseHp\":80,\"goldDrop\":12}]}"),
                cache);

            var result = await service.FetchAsync<EnemyBalanceOverrideDocument>(
                "https://example.test/enemy_data.json",
                "enemy_data",
                new EnemyBalanceOverrideDocument());

            Assert.AreEqual(RemoteDataSource.Remote, result.Source);
            Assert.AreEqual("1.0.0", result.Value.Version);
            Assert.AreEqual("Enemy_Wolf", result.Value.Enemies[0].Id);
            Assert.IsTrue(cache.TryGetJson("enemy_data", out var cachedJson));
            Assert.IsTrue(cachedJson.Contains("Enemy_Wolf"));
        }

        [Test]
        public async Task FetchAsync_CanSkipRemoteCacheWrite()
        {
            var cache = new MemoryRemoteDataCache();
            var service = new RemoteDataService(
                (_, _) => Task.FromResult("{\"version\":\"1.0.0\",\"enemies\":[{\"id\":\"Enemy_Wolf\",\"baseHp\":80}]}"),
                cache);

            var result = await service.FetchAsync<EnemyBalanceOverrideDocument>(
                "https://example.test/enemy_data.json",
                "enemy_data",
                new EnemyBalanceOverrideDocument(),
                cacheRemoteResult: false);

            Assert.AreEqual(RemoteDataSource.Remote, result.Source);
            Assert.AreEqual("1.0.0", result.Value.Version);
            Assert.IsFalse(cache.TryGetJson("enemy_data", out _));
        }

        [Test]
        public async Task FetchAsync_FallsBackToCacheWhenRemoteFails()
        {
            var cache = new MemoryRemoteDataCache();
            cache.SetJson("enemy_data", "{\"version\":\"cached\",\"enemies\":[{\"id\":\"Enemy_Bat\",\"baseHp\":40}]}");
            var service = new RemoteDataService(
                (_, _) => throw new System.InvalidOperationException("network failed"),
                cache);

            var result = await service.FetchAsync<EnemyBalanceOverrideDocument>(
                "https://example.test/enemy_data.json",
                "enemy_data",
                new EnemyBalanceOverrideDocument());

            Assert.AreEqual(RemoteDataSource.Cache, result.Source);
            Assert.AreEqual("cached", result.Value.Version);
            Assert.AreEqual("Enemy_Bat", result.Value.Enemies[0].Id);
            Assert.IsTrue(result.Error.Contains("network failed"));
        }

        [Test]
        public async Task FetchAsync_FallsBackToCacheWhenRemoteFailsValidation()
        {
            var cache = new MemoryRemoteDataCache();
            cache.SetJson("enemy_data", "{\"version\":\"cached\",\"enemies\":[{\"id\":\"Enemy_Bat\",\"baseHp\":40}]}");
            var service = new RemoteDataService(
                (_, _) => Task.FromResult("{\"version\":\"remote\"}"),
                cache);

            var result = await service.FetchAsync(
                "https://example.test/enemy_data.json",
                "enemy_data",
                new EnemyBalanceOverrideDocument(),
                validate: SOOverrideSystem.IsValidEnemyOverrideDocument);

            Assert.AreEqual(RemoteDataSource.Cache, result.Source);
            Assert.AreEqual("cached", result.Value.Version);
            Assert.AreEqual("Enemy_Bat", result.Value.Enemies[0].Id);
            Assert.IsTrue(result.Error.Contains("failed validation"));
            Assert.IsTrue(cache.TryGetJson("enemy_data", out var cachedJson));
            Assert.IsTrue(cachedJson.Contains("Enemy_Bat"));
        }

        [Test]
        public async Task FetchAsync_ReturnsDefaultWhenRemoteAndCacheAreInvalid()
        {
            var fallback = new EnemyBalanceOverrideDocument { Version = "default" };
            var cache = new MemoryRemoteDataCache();
            cache.SetJson("enemy_data", "{invalid");
            var service = new RemoteDataService((_, _) => Task.FromResult(""), cache);

            var result = await service.FetchAsync(
                "https://example.test/enemy_data.json",
                "enemy_data",
                fallback);

            Assert.AreEqual(RemoteDataSource.DefaultValue, result.Source);
            Assert.AreSame(fallback, result.Value);
            Assert.IsFalse(string.IsNullOrWhiteSpace(result.Error));
        }

        [Test]
        public void ApplyEnemyJson_OverridesMatchedEnemiesOnly()
        {
            var wolf = ScriptableObject.CreateInstance<EnemyData>();
            wolf.name = "Enemy_Wolf";
            wolf.EnemyName = "Wolf";
            wolf.BaseHp = 50;
            wolf.GoldDrop = 5;
            var bat = ScriptableObject.CreateInstance<EnemyData>();
            bat.name = "Enemy_Bat";
            bat.EnemyName = "Bat";
            bat.BaseHp = 25;
            bat.GoldDrop = 2;

            try
            {
                string json = "{\"version\":\"1.0.0\",\"enemies\":[{\"id\":\"Enemy_Wolf\",\"baseHp\":80,\"goldDrop\":12},{\"id\":\"Missing\",\"baseHp\":200}]}";
                var system = new SOOverrideSystem();

                int applied = system.ApplyEnemyJson(json, new[] { wolf, bat });

                Assert.AreEqual(2, applied);
                Assert.AreEqual(80, wolf.BaseHp);
                Assert.AreEqual(12, wolf.GoldDrop);
                Assert.AreEqual(25, bat.BaseHp);
                Assert.AreEqual(2, bat.GoldDrop);
            }
            finally
            {
                Object.DestroyImmediate(wolf);
                Object.DestroyImmediate(bat);
            }
        }

        [Test]
        public void ApplyEnemyOverrides_LeavesOmittedFieldsUnchangedAndClampsInvalidValues()
        {
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            enemy.name = "Enemy_Slime";
            enemy.BaseHp = 30;
            enemy.GoldDrop = 3;

            try
            {
                var document = new EnemyBalanceOverrideDocument
                {
                    Version = "1.0.0",
                    Enemies = new[]
                    {
                        new EnemyBalanceOverride { Id = "Enemy_Slime", BaseHp = -5 },
                    },
                };
                var system = new SOOverrideSystem();

                int applied = system.ApplyEnemyOverrides(document, new[] { enemy });

                Assert.AreEqual(1, applied);
                Assert.AreEqual(1, enemy.BaseHp);
                Assert.AreEqual(3, enemy.GoldDrop);
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void ApplyEnemyOverrides_IgnoresDocumentsWithoutRequiredSchemaFields()
        {
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            enemy.name = "Enemy_Slime";
            enemy.BaseHp = 30;
            enemy.GoldDrop = 3;

            try
            {
                var document = new EnemyBalanceOverrideDocument
                {
                    Enemies = new[]
                    {
                        new EnemyBalanceOverride { Id = "Enemy_Slime", BaseHp = 80 },
                    },
                };
                var system = new SOOverrideSystem();

                int applied = system.ApplyEnemyOverrides(document, new[] { enemy });

                Assert.AreEqual(0, applied);
                Assert.AreEqual(30, enemy.BaseHp);
                Assert.AreEqual(3, enemy.GoldDrop);
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public void ApplyShopConfigJson_OverridesRuntimeConfigAndClampsInvalidValues()
        {
            var config = ScriptableObject.CreateInstance<ShopConfig>();

            try
            {
                string json = "{\"version\":\"1.0.0\",\"skillPrice\":90,\"rareSkillPrice\":180,\"relicPrice\":160,\"rareRelicPrice\":320,\"potionPrice\":-5,\"potionHealPercent\":150,\"skillCount\":-2,\"relicCount\":2}";
                var system = new SOOverrideSystem();

                int applied = system.ApplyShopConfigJson(json, config);

                Assert.AreEqual(8, applied);
                Assert.AreEqual(90, config.SkillPrice);
                Assert.AreEqual(180, config.RareSkillPrice);
                Assert.AreEqual(160, config.RelicPrice);
                Assert.AreEqual(320, config.RareRelicPrice);
                Assert.AreEqual(1, config.PotionPrice);
                Assert.AreEqual(100, config.PotionHealPercent);
                Assert.AreEqual(0, config.SkillCount);
                Assert.AreEqual(2, config.RelicCount);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void ApplyShopConfigOverride_LeavesOmittedFieldsUnchanged()
        {
            var config = ScriptableObject.CreateInstance<ShopConfig>();
            config.SkillPrice = 75;
            config.PotionHealPercent = 30;

            try
            {
                var document = new ShopConfigOverrideDocument
                {
                    Version = "1.0.0",
                    SkillPrice = 120,
                };
                var system = new SOOverrideSystem();

                int applied = system.ApplyShopConfigOverride(document, config);

                Assert.AreEqual(1, applied);
                Assert.AreEqual(120, config.SkillPrice);
                Assert.AreEqual(30, config.PotionHealPercent);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void ApplyDropConfigJson_OverridesModifierAndRelicRuntimeConfigs()
        {
            var modifierConfig = ScriptableObject.CreateInstance<ModifierDropConfig>();
            var relicConfig = ScriptableObject.CreateInstance<RelicDropConfig>();

            try
            {
                string json = "{\"version\":\"1.0.0\",\"modifier\":{\"modifierChoiceCount\":4,\"unlockSkillChoiceCount\":2,\"commonWeight\":75.5,\"rareWeight\":25.25,\"tagBonusPerStack\":1.5},\"relic\":{\"rewardChoiceCount\":2,\"commonWeight\":60,\"rareWeight\":30,\"cursedWeight\":10}}";
                var system = new SOOverrideSystem();

                int applied = system.ApplyDropConfigJson(json, modifierConfig, relicConfig);

                Assert.AreEqual(9, applied);
                Assert.AreEqual(4, modifierConfig.ModifierChoiceCount);
                Assert.AreEqual(2, modifierConfig.UnlockSkillChoiceCount);
                Assert.AreEqual(75.5f, modifierConfig.CommonWeight);
                Assert.AreEqual(25.25f, modifierConfig.RareWeight);
                Assert.AreEqual(1.5f, modifierConfig.TagBonusPerStack);
                Assert.AreEqual(2, relicConfig.RewardChoiceCount);
                Assert.AreEqual(60f, relicConfig.CommonWeight);
                Assert.AreEqual(30f, relicConfig.RareWeight);
                Assert.AreEqual(10f, relicConfig.CursedWeight);
            }
            finally
            {
                Object.DestroyImmediate(modifierConfig);
                Object.DestroyImmediate(relicConfig);
            }
        }

        [Test]
        public void ApplyDropConfigOverride_ClampsNegativeRuntimeConfigValues()
        {
            var modifierConfig = ScriptableObject.CreateInstance<ModifierDropConfig>();
            var relicConfig = ScriptableObject.CreateInstance<RelicDropConfig>();

            try
            {
                var document = new DropConfigOverrideDocument
                {
                    Version = "1.0.0",
                    Modifier = new ModifierDropConfigOverride
                    {
                        ModifierChoiceCount = -3,
                        CommonWeight = -10f,
                        TagBonusPerStack = -1f,
                    },
                    Relic = new RelicDropConfigOverride
                    {
                        RewardChoiceCount = -2,
                        CursedWeight = -5f,
                    },
                };
                var system = new SOOverrideSystem();

                int applied = system.ApplyDropConfigOverride(document, modifierConfig, relicConfig);

                Assert.AreEqual(5, applied);
                Assert.AreEqual(0, modifierConfig.ModifierChoiceCount);
                Assert.AreEqual(0f, modifierConfig.CommonWeight);
                Assert.AreEqual(0f, modifierConfig.TagBonusPerStack);
                Assert.AreEqual(0, relicConfig.RewardChoiceCount);
                Assert.AreEqual(0f, relicConfig.CursedWeight);
            }
            finally
            {
                Object.DestroyImmediate(modifierConfig);
                Object.DestroyImmediate(relicConfig);
            }
        }

        [Test]
        public void ApplyConfigOverrides_IgnoreDocumentsWithoutVersion()
        {
            var shopConfig = ScriptableObject.CreateInstance<ShopConfig>();
            var modifierConfig = ScriptableObject.CreateInstance<ModifierDropConfig>();
            var relicConfig = ScriptableObject.CreateInstance<RelicDropConfig>();
            shopConfig.SkillPrice = 75;
            modifierConfig.ModifierChoiceCount = 3;
            relicConfig.RewardChoiceCount = 3;

            try
            {
                var system = new SOOverrideSystem();

                int shopApplied = system.ApplyShopConfigOverride(
                    new ShopConfigOverrideDocument { SkillPrice = 99 },
                    shopConfig);
                int dropApplied = system.ApplyDropConfigOverride(
                    new DropConfigOverrideDocument
                    {
                        Modifier = new ModifierDropConfigOverride { ModifierChoiceCount = 1 },
                        Relic = new RelicDropConfigOverride { RewardChoiceCount = 1 },
                    },
                    modifierConfig,
                    relicConfig);

                Assert.AreEqual(0, shopApplied);
                Assert.AreEqual(0, dropApplied);
                Assert.AreEqual(75, shopConfig.SkillPrice);
                Assert.AreEqual(3, modifierConfig.ModifierChoiceCount);
                Assert.AreEqual(3, relicConfig.RewardChoiceCount);
            }
            finally
            {
                Object.DestroyImmediate(shopConfig);
                Object.DestroyImmediate(modifierConfig);
                Object.DestroyImmediate(relicConfig);
            }
        }

        [Test]
        public void ApplyConfigOverrides_NoOpWhenTargetConfigIsNull()
        {
            var system = new SOOverrideSystem();

            int shopApplied = system.ApplyShopConfigOverride(
                new ShopConfigOverrideDocument { Version = "1.0.0", SkillPrice = 99 },
                null);
            int dropApplied = system.ApplyDropConfigOverride(
                new DropConfigOverrideDocument
                {
                    Version = "1.0.0",
                    Modifier = new ModifierDropConfigOverride { ModifierChoiceCount = 1 },
                    Relic = new RelicDropConfigOverride { RewardChoiceCount = 1 },
                },
                null,
                null);

            Assert.AreEqual(0, shopApplied);
            Assert.AreEqual(0, dropApplied);
        }

        [Test]
        public void ApplySkillJson_OverridesMatchedSkillsOnlyAndClampsInvalidValues()
        {
            var strike = ScriptableObject.CreateInstance<SkillData>();
            strike.name = "Skill_Strike";
            strike.SkillName = "Strike";
            strike.BaseDamage = 8;
            strike.BaseHits = 1;
            strike.BaseWeaknessPercent = 20;
            strike.WeightBonusColor = GemColor.Red;
            strike.WeightBonusAmount = 0f;
            var guard = ScriptableObject.CreateInstance<SkillData>();
            guard.name = "Skill_Guard";
            guard.SkillName = "Guard";
            guard.BaseShield = 5;

            try
            {
                string json = "{\"version\":\"1.0.0\",\"skills\":[{\"id\":\"Skill_Strike\",\"baseAttackBonus\":2,\"baseDamage\":12,\"baseHits\":-1,\"baseShield\":4,\"baseHeal\":3,\"basePoisonStacks\":2,\"basePoisonDamage\":-5,\"baseBleedStacks\":1,\"baseBleedDamage\":2,\"baseWeaknessPercent\":150,\"baseWeaknessDuration\":3,\"weightBonusAmount\":1.25,\"weightBonusColor\":\"Blue\"},{\"id\":\"Missing\",\"baseDamage\":99}]}";
                var system = new SOOverrideSystem();

                int applied = system.ApplySkillJson(json, new[] { strike, guard });

                Assert.AreEqual(13, applied);
                Assert.AreEqual(2, strike.BaseAttackBonus);
                Assert.AreEqual(12, strike.BaseDamage);
                Assert.AreEqual(1, strike.BaseHits);
                Assert.AreEqual(4, strike.BaseShield);
                Assert.AreEqual(3, strike.BaseHeal);
                Assert.AreEqual(2, strike.BasePoisonStacks);
                Assert.AreEqual(1, strike.BasePoisonDamage);
                Assert.AreEqual(1, strike.BaseBleedStacks);
                Assert.AreEqual(2, strike.BaseBleedDamage);
                Assert.AreEqual(100, strike.BaseWeaknessPercent);
                Assert.AreEqual(3, strike.BaseWeaknessDuration);
                Assert.AreEqual(1.25f, strike.WeightBonusAmount);
                Assert.AreEqual(GemColor.Blue, strike.WeightBonusColor);
                Assert.AreEqual(5, guard.BaseShield);
            }
            finally
            {
                Object.DestroyImmediate(strike);
                Object.DestroyImmediate(guard);
            }
        }

        [Test]
        public void ApplySkillOverrides_IgnoresDocumentsWithoutRequiredSchemaFields()
        {
            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.name = "Skill_Strike";
            skill.BaseDamage = 8;

            try
            {
                var system = new SOOverrideSystem();
                var document = new SkillBalanceOverrideDocument
                {
                    Skills = new[] { new SkillBalanceOverride { Id = "Skill_Strike", BaseDamage = 20 } },
                };

                int applied = system.ApplySkillOverrides(document, new[] { skill });

                Assert.AreEqual(0, applied);
                Assert.AreEqual(8, skill.BaseDamage);
            }
            finally
            {
                Object.DestroyImmediate(skill);
            }
        }

        [Test]
        public void ApplyRelicJson_OverridesMatchedRelicsOnlyAndClampsInvalidValues()
        {
            var relic = ScriptableObject.CreateInstance<RelicData>();
            relic.name = "Relic_Cursed_BloodSkill";
            relic.RelicName = "Blood Skill";
            relic.EffectType = RelicEffectType.SkillHpCost;
            relic.Value = 1f;
            relic.SecondaryValue = 2f;
            relic.TargetColor = GemColor.Red;
            var other = ScriptableObject.CreateInstance<RelicData>();
            other.name = "Relic_Common_MirrorShard";
            other.RelicName = "Mirror Shard";
            other.Value = 4f;

            try
            {
                string json = "{\"version\":\"1.0.0\",\"relics\":[{\"id\":\"Blood Skill\",\"value\":-3,\"secondaryValue\":5.5,\"targetColor\":\"Green\"},{\"id\":\"Missing\",\"value\":99}]}";
                var system = new SOOverrideSystem();

                int applied = system.ApplyRelicJson(json, new[] { relic, other });

                Assert.AreEqual(2, applied);
                Assert.AreEqual(0f, relic.Value);
                Assert.AreEqual(5.5f, relic.SecondaryValue);
                Assert.AreEqual(GemColor.Red, relic.TargetColor);
                Assert.AreEqual(4f, other.Value);
            }
            finally
            {
                Object.DestroyImmediate(relic);
                Object.DestroyImmediate(other);
            }
        }

        [Test]
        public void ApplyRelicOverrides_AppliesTargetColorOnlyForGemColorWeight()
        {
            var colorWeight = ScriptableObject.CreateInstance<RelicData>();
            colorWeight.name = "Relic_Common_ColorWeight";
            colorWeight.EffectType = RelicEffectType.GemColorWeight;
            colorWeight.TargetColor = GemColor.Red;
            var startShield = ScriptableObject.CreateInstance<RelicData>();
            startShield.name = "Relic_Common_StartShield";
            startShield.EffectType = RelicEffectType.StartShield;
            startShield.TargetColor = GemColor.Blue;

            try
            {
                var system = new SOOverrideSystem();
                var document = new RelicBalanceOverrideDocument
                {
                    Version = "1.0.0",
                    Relics = new[]
                    {
                        new RelicBalanceOverride { Id = "Relic_Common_ColorWeight", TargetColor = "Green" },
                        new RelicBalanceOverride { Id = "Relic_Common_StartShield", TargetColor = "Purple" },
                    },
                };

                int applied = system.ApplyRelicOverrides(document, new[] { colorWeight, startShield });

                Assert.AreEqual(1, applied);
                Assert.AreEqual(GemColor.Green, colorWeight.TargetColor);
                Assert.AreEqual(GemColor.Blue, startShield.TargetColor);
            }
            finally
            {
                Object.DestroyImmediate(colorWeight);
                Object.DestroyImmediate(startShield);
            }
        }

        [Test]
        public void ApplyRelicOverrides_IgnoresInvalidGemColorAndMissingVersion()
        {
            var relic = ScriptableObject.CreateInstance<RelicData>();
            relic.name = "Relic_Common_FlameRing";
            relic.EffectType = RelicEffectType.GemColorWeight;
            relic.TargetColor = GemColor.Red;
            relic.Value = 1f;

            try
            {
                var system = new SOOverrideSystem();
                var missingVersion = new RelicBalanceOverrideDocument
                {
                    Relics = new[] { new RelicBalanceOverride { Id = "Relic_Common_FlameRing", Value = 3f } },
                };
                var invalidColor = new RelicBalanceOverrideDocument
                {
                    Version = "1.0.0",
                    Relics = new[] { new RelicBalanceOverride { Id = "Relic_Common_FlameRing", TargetColor = "Invisible" } },
                };

                int missingVersionApplied = system.ApplyRelicOverrides(missingVersion, new[] { relic });
                int invalidColorApplied = system.ApplyRelicOverrides(invalidColor, new[] { relic });

                Assert.AreEqual(0, missingVersionApplied);
                Assert.AreEqual(0, invalidColorApplied);
                Assert.AreEqual(1f, relic.Value);
                Assert.AreEqual(GemColor.Red, relic.TargetColor);
            }
            finally
            {
                Object.DestroyImmediate(relic);
            }
        }

        private sealed class MemoryRemoteDataCache : IRemoteDataCache
        {
            private readonly Dictionary<string, string> _jsonByKey = new Dictionary<string, string>();

            public bool TryGetJson(string cacheKey, out string json)
            {
                return _jsonByKey.TryGetValue(cacheKey, out json);
            }

            public void SetJson(string cacheKey, string json)
            {
                _jsonByKey[cacheKey] = json;
            }
        }
    }
}
