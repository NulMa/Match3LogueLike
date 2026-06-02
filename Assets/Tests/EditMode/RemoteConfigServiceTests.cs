using Match3.Core.Remote;
using NUnit.Framework;

namespace Match3.Tests
{
    public class RemoteConfigServiceTests
    {
        [Test]
        public void ApplyJson_StoresTypedValues()
        {
            var service = new RemoteConfigService();

            int applied = service.ApplyJson("{\"version\":\"1.0.0\",\"flags\":[{\"key\":\"ads.interstitial.enabled\",\"value\":true}],\"ints\":[{\"key\":\"ads.interstitial.every_n_battles\",\"value\":3}],\"floats\":[{\"key\":\"economy.gold_multiplier\",\"value\":1.25}],\"strings\":[{\"key\":\"content.remote_group\",\"value\":\"Balance-Remote\"}]}");

            Assert.AreEqual(4, applied);
            Assert.AreEqual("1.0.0", service.Version);
            Assert.IsTrue(service.GetBool("ads.interstitial.enabled"));
            Assert.AreEqual(3, service.GetInt("ads.interstitial.every_n_battles"));
            Assert.AreEqual(1.25f, service.GetFloat("economy.gold_multiplier"));
            Assert.AreEqual("Balance-Remote", service.GetString("content.remote_group"));
        }

        [Test]
        public void Getters_ReturnDefaultsForMissingKeys()
        {
            var service = new RemoteConfigService();

            Assert.IsTrue(service.GetBool("missing.bool", true));
            Assert.AreEqual(7, service.GetInt("missing.int", 7));
            Assert.AreEqual(0.75f, service.GetFloat("missing.float", 0.75f));
            Assert.AreEqual("fallback", service.GetString("missing.string", "fallback"));
        }

        [Test]
        public void ApplyJson_IgnoresInvalidJsonAndKeepsExistingValues()
        {
            var service = new RemoteConfigService();
            service.ApplyJson("{\"version\":\"1.0.0\",\"flags\":[{\"key\":\"feature.remote_balance\",\"value\":true}]}");

            int applied = service.ApplyJson("{invalid");

            Assert.AreEqual(0, applied);
            Assert.IsTrue(service.GetBool("feature.remote_balance"));
        }

        [Test]
        public void ApplyJson_WithCompatibilityRejectsIncompatibleDocumentsAndKeepsExistingValues()
        {
            var service = new RemoteConfigService();
            service.ApplyJson("{\"version\":\"1.0.0\",\"flags\":[{\"key\":\"feature.remote_balance\",\"value\":true}]}");

            int schemaApplied = service.ApplyJson(
                "{\"version\":\"2.0.0\",\"schemaVersion\":2,\"flags\":[{\"key\":\"feature.remote_balance\",\"value\":false}]}",
                new RemoteContentCompatibilityPolicy { SchemaVersion = 1 });

            Assert.AreEqual(0, schemaApplied);
            Assert.AreEqual("1.0.0", service.Version);
            Assert.IsTrue(service.GetBool("feature.remote_balance"));

            int appVersionApplied = service.ApplyJson(
                "{\"version\":\"2.0.0\",\"schemaVersion\":1,\"minAppVersion\":\"9.0.0\",\"flags\":[{\"key\":\"feature.remote_balance\",\"value\":false}]}",
                new RemoteContentCompatibilityPolicy
                {
                    SchemaVersion = 1,
                    CurrentAppVersion = "1.2.0",
                });

            Assert.AreEqual(0, appVersionApplied);
            Assert.AreEqual("1.0.0", service.Version);
            Assert.IsTrue(service.GetBool("feature.remote_balance"));
        }

        [Test]
        public void Apply_OverridesExistingValuesAndSkipsBlankKeys()
        {
            var service = new RemoteConfigService();
            service.ApplyJson("{\"version\":\"1.0.0\",\"ints\":[{\"key\":\"ads.interstitial.every_n_battles\",\"value\":4}]}");

            int applied = service.Apply(new RemoteConfigDocument
            {
                Version = "1.0.1",
                Ints = new[]
                {
                    new RemoteConfigIntValue { Key = "ads.interstitial.every_n_battles", Value = 6 },
                    new RemoteConfigIntValue { Key = "", Value = 99 },
                },
            });

            Assert.AreEqual(1, applied);
            Assert.AreEqual(6, service.GetInt("ads.interstitial.every_n_battles"));
        }

        [Test]
        public void Apply_RejectsDocumentsWithoutVersionAndKeepsExistingValues()
        {
            var service = new RemoteConfigService();
            service.ApplyJson("{\"version\":\"1.0.0\",\"flags\":[{\"key\":\"feature.remote_balance\",\"value\":true}]}");

            int applied = service.Apply(new RemoteConfigDocument
            {
                Flags = new[]
                {
                    new RemoteConfigBoolValue { Key = "feature.remote_balance", Value = false },
                },
            });

            Assert.AreEqual(0, applied);
            Assert.AreEqual("1.0.0", service.Version);
            Assert.IsTrue(service.GetBool("feature.remote_balance"));
        }

        [Test]
        public void Apply_ReplacesPreviousKeySet()
        {
            var service = new RemoteConfigService();
            service.ApplyJson("{\"version\":\"1.0.0\",\"flags\":[{\"key\":\"feature.remote_balance\",\"value\":true}],\"ints\":[{\"key\":\"ads.every_n_battles\",\"value\":4}]}");

            int applied = service.ApplyJson("{\"version\":\"1.0.1\",\"strings\":[{\"key\":\"content.group\",\"value\":\"live\"}]}");

            Assert.AreEqual(1, applied);
            Assert.AreEqual("1.0.1", service.Version);
            Assert.IsFalse(service.GetBool("feature.remote_balance"));
            Assert.AreEqual(99, service.GetInt("ads.every_n_battles", 99));
            Assert.AreEqual("live", service.GetString("content.group"));
        }
    }
}
