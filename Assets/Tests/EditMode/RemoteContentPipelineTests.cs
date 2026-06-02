using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Match3.Core.Remote;
using Match3.Data;
using NUnit.Framework;
using UnityEngine;

namespace Match3.Tests
{
    public class RemoteContentPipelineTests
    {
        [Test]
        public async Task ApplyEnemyBalanceAsync_FetchesRemoteJsonAndAppliesOverrides()
        {
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            enemy.name = "Enemy_Wolf";
            enemy.BaseHp = 30;
            enemy.GoldDrop = 3;

            try
            {
                var pipeline = CreatePipeline(new Dictionary<string, string>
                {
                    ["https://remote/enemy_data.json"] = "{\"version\":\"1.0.0\",\"enemies\":[{\"id\":\"Enemy_Wolf\",\"baseHp\":80,\"goldDrop\":12}]}",
                });

                RemoteApplyResult result = await pipeline.ApplyEnemyBalanceAsync(
                    "https://remote/enemy_data.json",
                    "enemy_data",
                    new[] { enemy });

                Assert.AreEqual(RemoteDataSource.Remote, result.Source);
                Assert.AreEqual(2, result.AppliedCount);
                Assert.IsTrue(result.Applied);
                Assert.AreEqual(80, enemy.BaseHp);
                Assert.AreEqual(12, enemy.GoldDrop);
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public async Task ApplySkillBalanceAsync_FallsBackToCacheWhenRemoteSchemaIsInvalid()
        {
            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.name = "Skill_Strike";
            skill.BaseDamage = 8;
            var cache = new MemoryRemoteDataCache();
            cache.SetJson("skill_data", "{\"version\":\"cached\",\"skills\":[{\"id\":\"Skill_Strike\",\"baseDamage\":14}]}");

            try
            {
                var pipeline = CreatePipeline(
                    new Dictionary<string, string>
                    {
                        ["https://remote/skill_data.json"] = "{\"version\":\"remote\"}",
                    },
                    cache);

                RemoteApplyResult result = await pipeline.ApplySkillBalanceAsync(
                    "https://remote/skill_data.json",
                    "skill_data",
                    new[] { skill });

                Assert.AreEqual(RemoteDataSource.Cache, result.Source);
                Assert.AreEqual(1, result.AppliedCount);
                Assert.AreEqual(14, skill.BaseDamage);
                Assert.IsTrue(result.Error.Contains("failed validation"));
            }
            finally
            {
                Object.DestroyImmediate(skill);
            }
        }

        [Test]
        public async Task ApplyRelicBalanceAsync_ReturnsDefaultSourceWhenNoValidPayloadExists()
        {
            var relic = ScriptableObject.CreateInstance<RelicData>();
            relic.name = "Relic_Common_StartShield";
            relic.EffectType = RelicEffectType.StartShield;
            relic.Value = 2f;
            var cache = new MemoryRemoteDataCache();
            cache.SetJson("relic_data", "{invalid");

            try
            {
                var pipeline = CreatePipeline(
                    new Dictionary<string, string>
                    {
                        ["https://remote/relic_data.json"] = "",
                    },
                    cache);

                RemoteApplyResult result = await pipeline.ApplyRelicBalanceAsync(
                    "https://remote/relic_data.json",
                    "relic_data",
                    new[] { relic });

                Assert.AreEqual(RemoteDataSource.DefaultValue, result.Source);
                Assert.AreEqual(0, result.AppliedCount);
                Assert.IsFalse(result.Applied);
                Assert.AreEqual(2f, relic.Value);
                Assert.IsFalse(string.IsNullOrWhiteSpace(result.Error));
            }
            finally
            {
                Object.DestroyImmediate(relic);
            }
        }

        [Test]
        public async Task ApplyEnemyBalanceAsync_DoesNotReplaceCacheWhenRemoteAppliesNoOverrides()
        {
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            enemy.name = "Enemy_Wolf";
            enemy.BaseHp = 30;
            var cache = new MemoryRemoteDataCache();
            cache.SetJson("enemy_data", "{\"version\":\"cached\",\"enemies\":[{\"id\":\"Enemy_Wolf\",\"baseHp\":55}]}");

            try
            {
                var pipeline = CreatePipeline(
                    new Dictionary<string, string>
                    {
                        ["https://remote/enemy_data.json"] = "{\"version\":\"remote\",\"enemies\":[{\"id\":\"Enemy_Missing\",\"baseHp\":80}]}",
                    },
                    cache);

                RemoteApplyResult remoteResult = await pipeline.ApplyEnemyBalanceAsync(
                    "https://remote/enemy_data.json",
                    "enemy_data",
                    new[] { enemy });

                Assert.AreEqual(RemoteDataSource.Remote, remoteResult.Source);
                Assert.AreEqual(0, remoteResult.AppliedCount);
                Assert.AreEqual(30, enemy.BaseHp);

                var fallbackPipeline = CreatePipeline(
                    new Dictionary<string, string>
                    {
                        ["https://remote/enemy_data.json"] = "{invalid",
                    },
                    cache);

                RemoteApplyResult cacheResult = await fallbackPipeline.ApplyEnemyBalanceAsync(
                    "https://remote/enemy_data.json",
                    "enemy_data",
                    new[] { enemy });

                Assert.AreEqual(RemoteDataSource.Cache, cacheResult.Source);
                Assert.AreEqual(1, cacheResult.AppliedCount);
                Assert.AreEqual(55, enemy.BaseHp);
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public async Task ApplyEnemyBalanceAsync_FallsBackToCacheWhenSchemaVersionIsIncompatible()
        {
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            enemy.name = "Enemy_Wolf";
            enemy.BaseHp = 30;
            var cache = new MemoryRemoteDataCache();
            cache.SetJson("enemy_data", "{\"version\":\"cached\",\"schemaVersion\":1,\"enemies\":[{\"id\":\"Enemy_Wolf\",\"baseHp\":55}]}");

            try
            {
                var pipeline = CreatePipeline(
                    new Dictionary<string, string>
                    {
                        ["https://remote/enemy_data.json"] = "{\"version\":\"remote\",\"schemaVersion\":2,\"enemies\":[{\"id\":\"Enemy_Wolf\",\"baseHp\":80}]}",
                    },
                    cache,
                    compatibility: new RemoteContentCompatibilityPolicy { SchemaVersion = 1 });

                RemoteApplyResult result = await pipeline.ApplyEnemyBalanceAsync(
                    "https://remote/enemy_data.json",
                    "enemy_data",
                    new[] { enemy });

                Assert.AreEqual(RemoteDataSource.Cache, result.Source);
                Assert.AreEqual(1, result.AppliedCount);
                Assert.AreEqual(55, enemy.BaseHp);
                Assert.IsTrue(result.Error.Contains("failed validation"));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public async Task ApplyRemoteConfigAsync_FallsBackToCacheWhenMinimumAppVersionIsTooHigh()
        {
            var config = new RemoteConfigService();
            var cache = new MemoryRemoteDataCache();
            cache.SetJson("remote_config", "{\"version\":\"cached\",\"schemaVersion\":1,\"flags\":[{\"key\":\"feature.remote_balance\",\"value\":true}]}");
            var pipeline = CreatePipeline(
                new Dictionary<string, string>
                {
                    ["https://remote/remote_config.json"] = "{\"version\":\"remote\",\"schemaVersion\":1,\"minAppVersion\":\"9.0.0\",\"flags\":[{\"key\":\"feature.remote_balance\",\"value\":false}]}",
                },
                cache,
                remoteConfig: config,
                compatibility: new RemoteContentCompatibilityPolicy
                {
                    SchemaVersion = 1,
                    CurrentAppVersion = "1.2.0",
                });

            RemoteApplyResult result = await pipeline.ApplyRemoteConfigAsync(
                "https://remote/remote_config.json",
                "remote_config");

            Assert.AreEqual(RemoteDataSource.Cache, result.Source);
            Assert.AreEqual(1, result.AppliedCount);
            Assert.IsTrue(config.GetBool("feature.remote_balance"));
            Assert.IsTrue(result.Error.Contains("failed validation"));
        }

        [Test]
        public async Task ApplyRemoteConfigAsync_UpdatesTypedConfigValues()
        {
            var config = new RemoteConfigService();
            var pipeline = CreatePipeline(
                new Dictionary<string, string>
                {
                    ["https://remote/remote_config.json"] = "{\"version\":\"1.0.0\",\"flags\":[{\"key\":\"feature.remote_balance\",\"value\":true}],\"ints\":[{\"key\":\"ads.every_n_battles\",\"value\":4}]}",
                },
                remoteConfig: config);

            RemoteApplyResult result = await pipeline.ApplyRemoteConfigAsync(
                "https://remote/remote_config.json",
                "remote_config");

            Assert.AreEqual(RemoteDataSource.Remote, result.Source);
            Assert.AreEqual(2, result.AppliedCount);
            Assert.IsTrue(config.GetBool("feature.remote_balance"));
            Assert.AreEqual(4, config.GetInt("ads.every_n_battles"));
        }

        [Test]
        public async Task ApplyRemoteConfigAsync_CachesValidEmptyConfigDocument()
        {
            var config = new RemoteConfigService();
            var cache = new MemoryRemoteDataCache();
            cache.SetJson(
                "remote_config",
                "{\"version\":\"cached\",\"flags\":[{\"key\":\"feature.remote_balance\",\"value\":true}]}");
            var pipeline = CreatePipeline(
                new Dictionary<string, string>
                {
                    ["https://remote/remote_config.json"] = "{\"version\":\"remote-empty\"}",
                },
                cache,
                remoteConfig: config);

            RemoteApplyResult result = await pipeline.ApplyRemoteConfigAsync(
                "https://remote/remote_config.json",
                "remote_config");

            Assert.AreEqual(RemoteDataSource.Remote, result.Source);
            Assert.AreEqual(0, result.AppliedCount);
            Assert.AreEqual("remote-empty", config.Version);
            Assert.IsFalse(config.GetBool("feature.remote_balance"));
            Assert.IsTrue(cache.TryGetJson("remote_config", out string cachedJson));
            Assert.IsTrue(cachedJson.Contains("remote-empty"));
            Assert.IsFalse(cachedJson.Contains("feature.remote_balance"));

            var fallbackConfig = new RemoteConfigService();
            var fallbackPipeline = CreatePipeline(
                new Dictionary<string, string>
                {
                    ["https://remote/remote_config.json"] = "{invalid",
                },
                cache,
                remoteConfig: fallbackConfig);

            RemoteApplyResult fallback = await fallbackPipeline.ApplyRemoteConfigAsync(
                "https://remote/remote_config.json",
                "remote_config");

            Assert.AreEqual(RemoteDataSource.Cache, fallback.Source);
            Assert.AreEqual(0, fallback.AppliedCount);
            Assert.AreEqual("remote-empty", fallbackConfig.Version);
            Assert.IsFalse(fallbackConfig.GetBool("feature.remote_balance"));
        }

        [Test]
        public async Task ApplyAllAsync_WhenContextOmitsRemoteConfig_UpdatesPipelineRemoteConfig()
        {
            var pipeline = CreatePipeline(new Dictionary<string, string>
            {
                ["https://remote/remote_config.json"] = "{\"version\":\"1.0.0\",\"flags\":[{\"key\":\"feature.remote_balance\",\"value\":true}],\"ints\":[{\"key\":\"ads.every_n_battles\",\"value\":4}]}",
            });
            var manifest = new RemoteContentManifest
            {
                RemoteConfig = Endpoint("https://remote/remote_config.json", "remote_config"),
            };

            RemoteContentBootstrapResult result = await pipeline.ApplyAllAsync(
                manifest,
                new RemoteContentRuntimeContext());

            Assert.AreEqual(RemoteDataSource.Remote, result.RemoteConfig.Source);
            Assert.AreEqual(2, result.RemoteConfig.AppliedCount);
            Assert.IsTrue(pipeline.RemoteConfig.GetBool("feature.remote_balance"));
            Assert.AreEqual(4, pipeline.RemoteConfig.GetInt("ads.every_n_battles"));
        }

        [Test]
        public async Task Constructor_WithDefaultDependencies_AllowsEmptyApply()
        {
            var pipeline = new RemoteContentPipeline();

            RemoteContentBootstrapResult result = await pipeline.ApplyAllAsync(
                new RemoteContentManifest(),
                new RemoteContentRuntimeContext());

            Assert.NotNull(pipeline.RemoteConfig);
            Assert.AreEqual(RemoteDataSource.None, result.RemoteConfig.Source);
            Assert.AreEqual(RemoteDataSource.None, result.EnemyBalance.Source);
            Assert.AreEqual(RemoteDataSource.None, result.SkillBalance.Source);
            Assert.AreEqual(RemoteDataSource.None, result.RelicBalance.Source);
            Assert.AreEqual(RemoteDataSource.None, result.ShopConfig.Source);
            Assert.AreEqual(RemoteDataSource.None, result.DropConfig.Source);
            Assert.AreEqual(0, result.TotalAppliedCount);
            Assert.IsFalse(result.HasErrors);
        }

        [Test]
        public async Task ApplyShopAndDropConfigAsync_AppliesRuntimeConfigs()
        {
            var shop = ScriptableObject.CreateInstance<ShopConfig>();
            var modifierDrop = ScriptableObject.CreateInstance<ModifierDropConfig>();
            var relicDrop = ScriptableObject.CreateInstance<RelicDropConfig>();

            try
            {
                var pipeline = CreatePipeline(new Dictionary<string, string>
                {
                    ["https://remote/shop_config.json"] = "{\"version\":\"1.0.0\",\"skillPrice\":90,\"relicCount\":2}",
                    ["https://remote/drop_config.json"] = "{\"version\":\"1.0.0\",\"modifier\":{\"modifierChoiceCount\":4},\"relic\":{\"rewardChoiceCount\":2}}",
                });

                RemoteApplyResult shopResult = await pipeline.ApplyShopConfigAsync(
                    "https://remote/shop_config.json",
                    "shop_config",
                    shop);
                RemoteApplyResult dropResult = await pipeline.ApplyDropConfigAsync(
                    "https://remote/drop_config.json",
                    "drop_config",
                    modifierDrop,
                    relicDrop);

                Assert.AreEqual(2, shopResult.AppliedCount);
                Assert.AreEqual(2, dropResult.AppliedCount);
                Assert.AreEqual(90, shop.SkillPrice);
                Assert.AreEqual(2, shop.RelicCount);
                Assert.AreEqual(4, modifierDrop.ModifierChoiceCount);
                Assert.AreEqual(2, relicDrop.RewardChoiceCount);
            }
            finally
            {
                Object.DestroyImmediate(shop);
                Object.DestroyImmediate(modifierDrop);
                Object.DestroyImmediate(relicDrop);
            }
        }

        [Test]
        public async Task ApplyAllAsync_AppliesEnabledDocumentsInDeterministicOrderAndAggregates()
        {
            var fetchOrder = new List<string>();
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            enemy.name = "Enemy_Wolf";
            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.name = "Skill_Strike";
            var relic = ScriptableObject.CreateInstance<RelicData>();
            relic.name = "Relic_StartShield";
            relic.EffectType = RelicEffectType.StartShield;
            var shop = ScriptableObject.CreateInstance<ShopConfig>();
            var modifierDrop = ScriptableObject.CreateInstance<ModifierDropConfig>();
            var relicDrop = ScriptableObject.CreateInstance<RelicDropConfig>();
            var remoteConfig = new RemoteConfigService();

            try
            {
                var pipeline = CreatePipeline(
                    new Dictionary<string, string>
                    {
                        ["remote_config"] = "{\"version\":\"1.0.0\",\"flags\":[{\"key\":\"feature.remote_balance\",\"value\":true}]}",
                        ["enemy"] = "{\"version\":\"1.0.0\",\"enemies\":[{\"id\":\"Enemy_Wolf\",\"baseHp\":80}]}",
                        ["skill"] = "{\"version\":\"1.0.0\",\"skills\":[{\"id\":\"Skill_Strike\",\"baseDamage\":12}]}",
                        ["relic"] = "{\"version\":\"1.0.0\",\"relics\":[{\"id\":\"Relic_StartShield\",\"value\":5}]}",
                        ["shop"] = "{\"version\":\"1.0.0\",\"skillPrice\":90}",
                        ["drop"] = "{\"version\":\"1.0.0\",\"modifier\":{\"modifierChoiceCount\":4}}",
                    },
                    fetchOrder: fetchOrder);
                var manifest = new RemoteContentManifest
                {
                    RemoteConfig = Endpoint("remote_config", "remote_config"),
                    EnemyBalance = Endpoint("enemy", "enemy"),
                    SkillBalance = Endpoint("skill", "skill"),
                    RelicBalance = Endpoint("relic", "relic"),
                    ShopConfig = Endpoint("shop", "shop"),
                    DropConfig = Endpoint("drop", "drop"),
                };
                var context = new RemoteContentRuntimeContext
                {
                    RemoteConfig = remoteConfig,
                    Enemies = new[] { enemy },
                    Skills = new[] { skill },
                    Relics = new[] { relic },
                    ShopConfig = shop,
                    ModifierDropConfig = modifierDrop,
                    RelicDropConfig = relicDrop,
                };

                RemoteContentBootstrapResult result = await pipeline.ApplyAllAsync(manifest, context);

                CollectionAssert.AreEqual(
                    new[] { "remote_config", "enemy", "skill", "relic", "shop", "drop" },
                    fetchOrder);
                Assert.AreEqual(6, result.TotalAppliedCount);
                Assert.IsFalse(result.HasErrors);
                Assert.IsTrue(remoteConfig.GetBool("feature.remote_balance"));
                Assert.AreEqual(80, enemy.BaseHp);
                Assert.AreEqual(12, skill.BaseDamage);
                Assert.AreEqual(5f, relic.Value);
                Assert.AreEqual(90, shop.SkillPrice);
                Assert.AreEqual(4, modifierDrop.ModifierChoiceCount);
            }
            finally
            {
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(skill);
                Object.DestroyImmediate(relic);
                Object.DestroyImmediate(shop);
                Object.DestroyImmediate(modifierDrop);
                Object.DestroyImmediate(relicDrop);
            }
        }

        [Test]
        public async Task ApplyAllAsync_PartialFailureDoesNotStopRemainingDocuments()
        {
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            enemy.name = "Enemy_Wolf";
            enemy.BaseHp = 30;
            var skill = ScriptableObject.CreateInstance<SkillData>();
            skill.name = "Skill_Strike";
            skill.BaseDamage = 8;

            try
            {
                var pipeline = CreatePipeline(new Dictionary<string, string>
                {
                    ["enemy"] = "{invalid",
                    ["skill"] = "{\"version\":\"1.0.0\",\"skills\":[{\"id\":\"Skill_Strike\",\"baseDamage\":15}]}",
                });
                var manifest = new RemoteContentManifest
                {
                    EnemyBalance = Endpoint("enemy", "enemy"),
                    SkillBalance = Endpoint("skill", "skill"),
                };
                var context = new RemoteContentRuntimeContext
                {
                    Enemies = new[] { enemy },
                    Skills = new[] { skill },
                };

                RemoteContentBootstrapResult result = await pipeline.ApplyAllAsync(manifest, context);

                Assert.AreEqual(RemoteDataSource.DefaultValue, result.EnemyBalance.Source);
                Assert.AreEqual(0, result.EnemyBalance.AppliedCount);
                Assert.AreEqual(RemoteDataSource.Remote, result.SkillBalance.Source);
                Assert.AreEqual(1, result.SkillBalance.AppliedCount);
                Assert.AreEqual(30, enemy.BaseHp);
                Assert.AreEqual(15, skill.BaseDamage);
                Assert.IsTrue(result.HasErrors);
            }
            finally
            {
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(skill);
            }
        }

        [Test]
        public async Task ApplyAllAsync_DisabledEndpointSkipsFetchAndNullTargetsNoOp()
        {
            var fetchOrder = new List<string>();
            var pipeline = CreatePipeline(
                new Dictionary<string, string>
                {
                    ["enemy"] = "{\"version\":\"1.0.0\",\"enemies\":[{\"id\":\"Enemy_Wolf\",\"baseHp\":80}]}",
                    ["shop"] = "{\"version\":\"1.0.0\",\"skillPrice\":90}",
                },
                fetchOrder: fetchOrder);
            var manifest = new RemoteContentManifest
            {
                EnemyBalance = new RemoteContentEndpoint { Enabled = false, RemoteUrl = "enemy", CacheKey = "enemy" },
                ShopConfig = Endpoint("shop", "shop"),
            };

            RemoteContentBootstrapResult result = await pipeline.ApplyAllAsync(
                manifest,
                new RemoteContentRuntimeContext());

            CollectionAssert.AreEqual(new[] { "shop" }, fetchOrder);
            Assert.AreEqual(RemoteDataSource.None, result.EnemyBalance.Source);
            Assert.AreEqual(0, result.EnemyBalance.AppliedCount);
            Assert.AreEqual(RemoteDataSource.Remote, result.ShopConfig.Source);
            Assert.AreEqual(0, result.ShopConfig.AppliedCount);
            Assert.AreEqual(0, result.TotalAppliedCount);
        }

        [Test]
        public void ApplyAllAsync_CancellationPropagates()
        {
            var pipeline = new RemoteContentPipeline(
                new RemoteDataService(
                    (_, cancellationToken) =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        return Task.FromResult("{}");
                    },
                    new MemoryRemoteDataCache()),
                new SOOverrideSystem());
            var manifest = new RemoteContentManifest
            {
                EnemyBalance = Endpoint("enemy", "enemy"),
            };
            using (var cts = new CancellationTokenSource())
            {
                cts.Cancel();

                Assert.ThrowsAsync<System.OperationCanceledException>(
                    async () => await pipeline.ApplyAllAsync(manifest, new RemoteContentRuntimeContext(), cts.Token));
            }
        }

        [Test]
        public async Task ApplyAllAsync_FetchesManifestThenAppliesEnabledDocuments()
        {
            var fetchOrder = new List<string>();
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            enemy.name = "Enemy_Wolf";

            try
            {
                var pipeline = CreatePipeline(
                    new Dictionary<string, string>
                    {
                        ["manifest"] = "{\"version\":\"live-001\",\"enemyBalance\":{\"remoteUrl\":\"enemy\",\"cacheKey\":\"enemy\"}}",
                        ["enemy"] = "{\"version\":\"1.0.0\",\"enemies\":[{\"id\":\"Enemy_Wolf\",\"baseHp\":80}]}",
                    },
                    fetchOrder: fetchOrder);

                RemoteContentManifestBootstrapResult result = await pipeline.ApplyAllAsync(
                    "manifest",
                    "manifest_cache",
                    new RemoteContentRuntimeContext { Enemies = new[] { enemy } });

                CollectionAssert.AreEqual(new[] { "manifest", "enemy" }, fetchOrder);
                Assert.AreEqual(RemoteDataSource.Remote, result.ManifestSource);
                Assert.AreEqual("live-001", result.Manifest.Version);
                Assert.AreEqual(1, result.TotalAppliedCount);
                Assert.AreEqual(80, enemy.BaseHp);
                Assert.IsFalse(result.HasErrors);
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public async Task ApplyAllAsync_FallsBackToCachedManifestWhenRemoteManifestIsInvalid()
        {
            var fetchOrder = new List<string>();
            var cache = new MemoryRemoteDataCache();
            cache.SetJson(
                "manifest_cache",
                "{\"version\":\"cached-001\",\"enemyBalance\":{\"remoteUrl\":\"enemy\",\"cacheKey\":\"enemy\"}}");
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            enemy.name = "Enemy_Wolf";

            try
            {
                var pipeline = CreatePipeline(
                    new Dictionary<string, string>
                    {
                        ["manifest"] = "{invalid",
                        ["enemy"] = "{\"version\":\"1.0.0\",\"enemies\":[{\"id\":\"Enemy_Wolf\",\"baseHp\":70}]}",
                    },
                    cache,
                    fetchOrder: fetchOrder);

                RemoteContentManifestBootstrapResult result = await pipeline.ApplyAllAsync(
                    "manifest",
                    "manifest_cache",
                    new RemoteContentRuntimeContext { Enemies = new[] { enemy } });

                CollectionAssert.AreEqual(new[] { "manifest", "enemy" }, fetchOrder);
                Assert.AreEqual(RemoteDataSource.Cache, result.ManifestSource);
                Assert.AreEqual("cached-001", result.Manifest.Version);
                Assert.AreEqual(1, result.TotalAppliedCount);
                Assert.AreEqual(70, enemy.BaseHp);
                Assert.IsTrue(result.HasErrors);
                Assert.IsTrue(result.ManifestError.Contains("Invalid"));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public async Task ApplyAllAsync_InvalidManifestWithoutFallbackDoesNotApplyDocuments()
        {
            var fetchOrder = new List<string>();
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            enemy.name = "Enemy_Wolf";
            enemy.BaseHp = 30;

            try
            {
                var pipeline = CreatePipeline(
                    new Dictionary<string, string>
                    {
                        ["manifest"] = "{\"enemyBalance\":{\"remoteUrl\":\"enemy\",\"cacheKey\":\"enemy\"}}",
                        ["enemy"] = "{\"version\":\"1.0.0\",\"enemies\":[{\"id\":\"Enemy_Wolf\",\"baseHp\":80}]}",
                    },
                    fetchOrder: fetchOrder);

                RemoteContentManifestBootstrapResult result = await pipeline.ApplyAllAsync(
                    "manifest",
                    "manifest_cache",
                    new RemoteContentRuntimeContext { Enemies = new[] { enemy } });

                CollectionAssert.AreEqual(new[] { "manifest" }, fetchOrder);
                Assert.AreEqual(RemoteDataSource.DefaultValue, result.ManifestSource);
                Assert.IsNull(result.Manifest);
                Assert.AreEqual(0, result.TotalAppliedCount);
                Assert.AreEqual(30, enemy.BaseHp);
                Assert.IsTrue(result.HasErrors);
                Assert.IsTrue(result.ManifestError.Contains("version"));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public async Task ApplyAllAsync_CachesRemoteManifestOnlyAfterCleanContentApply()
        {
            var cache = new MemoryRemoteDataCache();
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            enemy.name = "Enemy_Wolf";

            try
            {
                var pipeline = CreatePipeline(
                    new Dictionary<string, string>
                    {
                        ["manifest"] = "{\"version\":\"live-001\",\"enemyBalance\":{\"remoteUrl\":\"enemy\",\"cacheKey\":\"enemy\"}}",
                        ["enemy"] = "{\"version\":\"1.0.0\",\"enemies\":[{\"id\":\"Enemy_Wolf\",\"baseHp\":80}]}",
                    },
                    cache);

                RemoteContentManifestBootstrapResult result = await pipeline.ApplyAllAsync(
                    "manifest",
                    "manifest_cache",
                    new RemoteContentRuntimeContext { Enemies = new[] { enemy } });

                Assert.IsFalse(result.HasErrors);
                Assert.IsTrue(cache.TryGetJson("manifest_cache", out string cachedJson));
                Assert.IsTrue(cachedJson.Contains("live-001"));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public async Task ApplyAllAsync_DoesNotReplaceCachedManifestWhenContentApplyHasErrors()
        {
            var cache = new MemoryRemoteDataCache();
            cache.SetJson(
                "manifest_cache",
                "{\"version\":\"cached-001\",\"enemyBalance\":{\"remoteUrl\":\"cached_enemy\",\"cacheKey\":\"cached_enemy\"}}");
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            enemy.name = "Enemy_Wolf";

            try
            {
                var pipeline = CreatePipeline(
                    new Dictionary<string, string>
                    {
                        ["manifest"] = "{\"version\":\"live-001\",\"enemyBalance\":{\"remoteUrl\":\"enemy\",\"cacheKey\":\"enemy\"}}",
                        ["enemy"] = "{invalid",
                    },
                    cache);

                RemoteContentManifestBootstrapResult result = await pipeline.ApplyAllAsync(
                    "manifest",
                    "manifest_cache",
                    new RemoteContentRuntimeContext { Enemies = new[] { enemy } });

                Assert.IsTrue(result.HasErrors);
                Assert.IsTrue(cache.TryGetJson("manifest_cache", out string cachedJson));
                Assert.IsTrue(cachedJson.Contains("cached-001"));
                Assert.IsFalse(cachedJson.Contains("live-001"));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
            }
        }

        [Test]
        public async Task ApplyAllAsync_DoesNotCacheRemoteManifestWhenEnabledEndpointAppliesNoContent()
        {
            var cache = new MemoryRemoteDataCache();
            var pipeline = CreatePipeline(
                new Dictionary<string, string>
                {
                    ["manifest"] = "{\"version\":\"live-001\",\"enemyBalance\":{\"remoteUrl\":\"enemy\",\"cacheKey\":\"enemy\"}}",
                    ["enemy"] = "{\"version\":\"1.0.0\",\"enemies\":[{\"id\":\"Enemy_Missing\",\"baseHp\":80}]}",
                },
                cache);

            RemoteContentManifestBootstrapResult result = await pipeline.ApplyAllAsync(
                "manifest",
                "manifest_cache",
                new RemoteContentRuntimeContext { Enemies = new EnemyData[0] });

            Assert.IsFalse(result.HasErrors);
            Assert.AreEqual(RemoteDataSource.Remote, result.Content.EnemyBalance.Source);
            Assert.AreEqual(0, result.Content.EnemyBalance.AppliedCount);
            Assert.IsFalse(cache.TryGetJson("manifest_cache", out _));
            Assert.IsFalse(cache.TryGetJson("enemy", out _));
        }

        [Test]
        public async Task ApplyAllAsync_CachesRemoteManifestWhenRemoteConfigAppliesNoValues()
        {
            var cache = new MemoryRemoteDataCache();
            cache.SetJson(
                "remote_config",
                "{\"version\":\"cached\",\"flags\":[{\"key\":\"feature.remote_balance\",\"value\":true}]}");
            var config = new RemoteConfigService();
            var pipeline = CreatePipeline(
                new Dictionary<string, string>
                {
                    ["manifest"] = "{\"version\":\"live-001\",\"remoteConfig\":{\"remoteUrl\":\"remote_config\",\"cacheKey\":\"remote_config\"}}",
                    ["remote_config"] = "{\"version\":\"remote-empty\"}",
                },
                cache,
                remoteConfig: config);

            RemoteContentManifestBootstrapResult result = await pipeline.ApplyAllAsync(
                "manifest",
                "manifest_cache",
                new RemoteContentRuntimeContext { RemoteConfig = config });

            Assert.IsFalse(result.HasErrors);
            Assert.AreEqual(RemoteDataSource.Remote, result.Content.RemoteConfig.Source);
            Assert.AreEqual(0, result.Content.RemoteConfig.AppliedCount);
            Assert.AreEqual("remote-empty", config.Version);
            Assert.IsTrue(cache.TryGetJson("manifest_cache", out string cachedManifest));
            Assert.IsTrue(cachedManifest.Contains("live-001"));
            Assert.IsTrue(cache.TryGetJson("remote_config", out string cachedConfig));
            Assert.IsTrue(cachedConfig.Contains("remote-empty"));
            Assert.IsFalse(cachedConfig.Contains("feature.remote_balance"));
        }

        [Test]
        public void ApplyAllAsync_ManifestFetchCancellationPropagates()
        {
            var pipeline = new RemoteContentPipeline(
                new RemoteDataService(
                    (_, cancellationToken) =>
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        return Task.FromResult("{}");
                    },
                    new MemoryRemoteDataCache()),
                new SOOverrideSystem());

            using (var cts = new CancellationTokenSource())
            {
                cts.Cancel();

                Assert.ThrowsAsync<System.OperationCanceledException>(
                    async () => await pipeline.ApplyAllAsync(
                        "manifest",
                        "manifest_cache",
                        new RemoteContentRuntimeContext(),
                        cancellationToken: cts.Token));
            }
        }

        [Test]
        public void ManifestService_ParsesVersionedCompatibleEndpointManifest()
        {
            var service = new RemoteContentManifestService(new RemoteContentCompatibilityPolicy
            {
                SchemaVersion = 1,
                CurrentAppVersion = "1.2.0",
            });

            bool parsed = service.TryParseJson(
                "{\"version\":\"live-001\",\"schemaVersion\":1,\"minAppVersion\":\"1.0.0\",\"remoteConfig\":{\"remoteUrl\":\"https://cdn/remote_config.json\",\"cacheKey\":\"remote_config\"},\"enemyBalance\":{\"remoteUrl\":\"https://cdn/enemy.json\",\"cacheKey\":\"enemy_balance\"},\"dropConfig\":{\"enabled\":false}}",
                out var manifest,
                out string error);

            Assert.IsTrue(parsed, error);
            Assert.AreEqual("live-001", manifest.Version);
            Assert.AreEqual("https://cdn/remote_config.json", manifest.RemoteConfig.RemoteUrl);
            Assert.AreEqual("remote_config", manifest.RemoteConfig.CacheKey);
            Assert.IsFalse(manifest.DropConfig.Enabled);
        }

        [Test]
        public void ManifestService_RejectsManifestWithoutVersion()
        {
            var service = new RemoteContentManifestService();

            bool parsed = service.TryParseJson(
                "{\"remoteConfig\":{\"remoteUrl\":\"https://cdn/remote_config.json\",\"cacheKey\":\"remote_config\"}}",
                out _,
                out string error);

            Assert.IsFalse(parsed);
            Assert.IsTrue(error.Contains("version"));
        }

        [Test]
        public void ManifestService_RejectsIncompatibleSchemaAndMinimumApp()
        {
            var service = new RemoteContentManifestService(new RemoteContentCompatibilityPolicy
            {
                SchemaVersion = 1,
                CurrentAppVersion = "1.2.0",
            });

            bool schemaParsed = service.TryParseJson(
                "{\"version\":\"live-001\",\"schemaVersion\":2,\"remoteConfig\":{\"remoteUrl\":\"https://cdn/remote_config.json\",\"cacheKey\":\"remote_config\"}}",
                out _,
                out string schemaError);
            bool appParsed = service.TryParseJson(
                "{\"version\":\"live-001\",\"schemaVersion\":1,\"minAppVersion\":\"9.0.0\",\"remoteConfig\":{\"remoteUrl\":\"https://cdn/remote_config.json\",\"cacheKey\":\"remote_config\"}}",
                out _,
                out string appError);

            Assert.IsFalse(schemaParsed);
            Assert.IsTrue(schemaError.Contains("compatibility"));
            Assert.IsFalse(appParsed);
            Assert.IsTrue(appError.Contains("compatibility"));
        }

        [Test]
        public void ManifestService_RejectsEnabledEndpointWithoutUrlOrCacheKey()
        {
            var service = new RemoteContentManifestService();

            bool missingUrl = service.TryParseJson(
                "{\"version\":\"live-001\",\"remoteConfig\":{\"cacheKey\":\"remote_config\"}}",
                out _,
                out string urlError);
            bool missingCache = service.TryParseJson(
                "{\"version\":\"live-001\",\"remoteConfig\":{\"remoteUrl\":\"https://cdn/remote_config.json\"}}",
                out _,
                out string cacheError);

            Assert.IsFalse(missingUrl);
            Assert.IsTrue(urlError.Contains("remoteUrl"));
            Assert.IsFalse(missingCache);
            Assert.IsTrue(cacheError.Contains("cacheKey"));
        }

        [Test]
        public void ManifestService_RejectsDuplicateEnabledCacheKeys()
        {
            var service = new RemoteContentManifestService();

            bool parsed = service.TryParseJson(
                "{\"version\":\"live-001\",\"remoteConfig\":{\"remoteUrl\":\"https://cdn/remote_config.json\",\"cacheKey\":\"shared\"},\"enemyBalance\":{\"remoteUrl\":\"https://cdn/enemy.json\",\"cacheKey\":\"shared\"}}",
                out _,
                out string error);

            Assert.IsFalse(parsed);
            Assert.IsTrue(error.Contains("duplicated"));
        }

        [Test]
        public void ManifestService_TrimsEnabledEndpointUrlAndCacheKey()
        {
            var service = new RemoteContentManifestService();

            bool parsed = service.TryParseJson(
                "{\"version\":\"live-001\",\"remoteConfig\":{\"remoteUrl\":\"  https://cdn/remote_config.json  \",\"cacheKey\":\"  remote_config  \"}}",
                out var manifest,
                out string error);

            Assert.IsTrue(parsed, error);
            Assert.AreEqual("https://cdn/remote_config.json", manifest.RemoteConfig.RemoteUrl);
            Assert.AreEqual("remote_config", manifest.RemoteConfig.CacheKey);
        }

        [Test]
        public void ManifestService_RejectsDuplicateEnabledCacheKeysAfterTrim()
        {
            var service = new RemoteContentManifestService();

            bool parsed = service.TryParseJson(
                "{\"version\":\"live-001\",\"remoteConfig\":{\"remoteUrl\":\"https://cdn/remote_config.json\",\"cacheKey\":\"shared\"},\"enemyBalance\":{\"remoteUrl\":\"https://cdn/enemy.json\",\"cacheKey\":\" shared \"}}",
                out _,
                out string error);

            Assert.IsFalse(parsed);
            Assert.IsTrue(error.Contains("duplicated"));
        }

        private static RemoteContentPipeline CreatePipeline(
            Dictionary<string, string> jsonByUrl,
            MemoryRemoteDataCache cache = null,
            RemoteConfigService remoteConfig = null,
            List<string> fetchOrder = null,
            RemoteContentCompatibilityPolicy compatibility = null)
        {
            var remoteData = new RemoteDataService(
                (url, _) =>
                {
                    fetchOrder?.Add(url);
                    return Task.FromResult(jsonByUrl.TryGetValue(url, out var json) ? json : string.Empty);
                },
                cache ?? new MemoryRemoteDataCache());
            return new RemoteContentPipeline(remoteData, new SOOverrideSystem(), remoteConfig, compatibility);
        }

        private static RemoteContentEndpoint Endpoint(string remoteUrl, string cacheKey)
        {
            return new RemoteContentEndpoint
            {
                RemoteUrl = remoteUrl,
                CacheKey = cacheKey,
            };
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
