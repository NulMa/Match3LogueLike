using System.Collections;
using Match3.Ads;
using Match3.Core;
using Match3.Core.Remote;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Match3.Tests
{
    public class AdManagerTests
    {
        [TearDown]
        public void TearDown()
        {
            EventBus.Clear();
            UiSmokeTestDriver.DestroyByName("AdManagerTestHost");
        }

        [UnityTest]
        public IEnumerator BattleReturnInterstitialWaitsForBattleReturnEventAndResetsCounterWhenShown()
        {
            var gateway = new FakeInterstitialGateway();
            var clock = new FakeAdClock { Now = 100f };
            var manager = CreateManager(CreatePolicy(everyNBattles: 2, minIntervalSeconds: 0f), gateway, clock: clock);

            EventBus.Emit(new RunEndEvent { IsVictory = true });
            yield return null;

            Assert.AreEqual(0, gateway.ShowCount);

            EventBus.Emit(new BattleReturnedToMapEvent());
            yield return null;

            Assert.AreEqual(0, gateway.ShowCount);
            Assert.AreEqual(1, manager.BattlesSinceLastInterstitial);

            EventBus.Emit(new RunEndEvent { IsVictory = true });
            EventBus.Emit(new BattleReturnedToMapEvent());
            yield return null;

            Assert.AreEqual(1, gateway.ShowCount);
            Assert.AreEqual(0, manager.BattlesSinceLastInterstitial);
        }

        [UnityTest]
        public IEnumerator BattleReturnInterstitialDoesNotCountNonBattleNodeCompletion()
        {
            var gateway = new FakeInterstitialGateway();
            var manager = CreateManager(CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f), gateway);

            EventBus.Emit(new NodeCompletedEvent());
            yield return null;

            Assert.AreEqual(0, gateway.ShowCount);
            Assert.AreEqual(0, manager.BattlesSinceLastInterstitial);
        }

        [UnityTest]
        public IEnumerator RunEndInterstitialUsesDefeatEventAndAdRemovalState()
        {
            var gateway = new FakeInterstitialGateway();
            var entitlement = new FakeEntitlementProvider { Removed = true };
            CreateManager(CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f), gateway, entitlement);

            EventBus.Emit(new RunEndEvent { IsVictory = false });
            yield return null;

            Assert.AreEqual(0, gateway.ShowCount);

            entitlement.Removed = false;
            EventBus.Emit(new RunEndEvent { IsVictory = false });
            yield return null;

            Assert.AreEqual(1, gateway.ShowCount);
        }

        [UnityTest]
        public IEnumerator RunCompletedVictoryRequestsRunEndedInterstitial()
        {
            var gateway = new FakeInterstitialGateway();
            CreateManager(CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f), gateway);

            EventBus.Emit(new RunCompletedEvent { IsVictory = true, GoldEarned = 99 });
            yield return null;

            Assert.AreEqual(1, gateway.ShowCount);
        }

        [UnityTest]
        public IEnumerator RunCompletedVictorySuppressesSameFlowBattleReturnInterstitial()
        {
            var gateway = new FakeInterstitialGateway();
            var manager = CreateManager(CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f), gateway);

            EventBus.Emit(new RunCompletedEvent { IsVictory = true, GoldEarned = 99 });
            yield return null;
            EventBus.Emit(new BattleReturnedToMapEvent());
            yield return null;

            Assert.AreEqual(1, gateway.ShowCount);
            Assert.AreEqual(0, manager.BattlesSinceLastInterstitial);
        }

        [UnityTest]
        public IEnumerator RunStartedResetsRunCompletedBattleReturnSuppression()
        {
            var gateway = new FakeInterstitialGateway();
            CreateManager(CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f), gateway);

            EventBus.Emit(new RunCompletedEvent { IsVictory = true, GoldEarned = 99 });
            yield return null;
            EventBus.Emit(new RunStartedEvent { Seed = 1, MaxHp = 80 });
            EventBus.Emit(new BattleReturnedToMapEvent());
            yield return null;

            Assert.AreEqual(2, gateway.ShowCount);
        }

        [UnityTest]
        public IEnumerator RunStartedShowsMapBannerWhenAllowed()
        {
            var bannerGateway = new FakeBannerAdGateway();
            var manager = CreateManager(
                CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f),
                new FakeInterstitialGateway(),
                bannerGateway: bannerGateway);

            EventBus.Emit(new RunStartedEvent { Seed = 1, MaxHp = 80 });
            yield return null;

            Assert.IsTrue(manager.IsBannerVisible);
            Assert.AreEqual(1, bannerGateway.ShowCount);
            Assert.AreEqual(BannerAdPlacement.Map, bannerGateway.LastPlacement);
        }

        [UnityTest]
        public IEnumerator BattleNodeSelectedHidesBanner()
        {
            var bannerGateway = new FakeBannerAdGateway();
            CreateManager(
                CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f),
                new FakeInterstitialGateway(),
                bannerGateway: bannerGateway);

            EventBus.Emit(new RunStartedEvent { Seed = 1, MaxHp = 80 });
            yield return null;
            EventBus.Emit(new NodeSelectedEvent { StartsBattle = true });
            yield return null;

            Assert.IsFalse(bannerGateway.IsVisible);
            Assert.AreEqual(1, bannerGateway.HideCount);
        }

        [UnityTest]
        public IEnumerator NonBattleNodeSelectedKeepsMapBannerVisible()
        {
            var bannerGateway = new FakeBannerAdGateway();
            CreateManager(
                CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f),
                new FakeInterstitialGateway(),
                bannerGateway: bannerGateway);

            EventBus.Emit(new RunStartedEvent { Seed = 1, MaxHp = 80 });
            yield return null;
            EventBus.Emit(new NodeSelectedEvent { StartsBattle = false });
            yield return null;

            Assert.IsTrue(bannerGateway.IsVisible);
            Assert.AreEqual(0, bannerGateway.HideCount);
        }

        [UnityTest]
        public IEnumerator BattleReturnRestoresMapBannerWhenAllowed()
        {
            var bannerGateway = new FakeBannerAdGateway();
            CreateManager(
                CreatePolicy(everyNBattles: 2, minIntervalSeconds: 0f),
                new FakeInterstitialGateway(),
                bannerGateway: bannerGateway);

            EventBus.Emit(new NodeSelectedEvent { StartsBattle = true });
            EventBus.Emit(new BattleReturnedToMapEvent());
            yield return null;

            Assert.IsTrue(bannerGateway.IsVisible);
            Assert.AreEqual(BannerAdPlacement.Map, bannerGateway.LastPlacement);
        }

        [UnityTest]
        public IEnumerator AdsRemovedSuppressesBannerShow()
        {
            var bannerGateway = new FakeBannerAdGateway();
            var entitlement = new FakeEntitlementProvider { Removed = true };
            var manager = CreateManager(
                CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f),
                new FakeInterstitialGateway(),
                entitlement,
                bannerGateway: bannerGateway);

            manager.SetBannerPlacement(BannerAdPlacement.Map);
            yield return null;

            Assert.IsFalse(bannerGateway.IsVisible);
            Assert.AreEqual(0, bannerGateway.ShowCount);
            Assert.AreEqual(1, bannerGateway.HideCount);
        }

        [UnityTest]
        public IEnumerator SuccessfulAdRemovalPurchaseMarksEntitlementAndSuppressesAds()
        {
            var gateway = new FakeInterstitialGateway();
            var bannerGateway = new FakeBannerAdGateway();
            var entitlement = new FakeEntitlementProvider();
            var purchaseGateway = new FakeAdRemovalPurchaseGateway();
            var manager = CreateManager(
                CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f),
                gateway,
                entitlement,
                bannerGateway: bannerGateway,
                adRemovalPurchaseGateway: purchaseGateway);

            EventBus.Emit(new RunStartedEvent { Seed = 1, MaxHp = 80 });
            yield return null;

            Assert.IsTrue(bannerGateway.IsVisible);

            Assert.IsTrue(manager.TryPurchaseAdRemoval());
            EventBus.Emit(new BattleReturnedToMapEvent());
            yield return null;

            Assert.IsTrue(entitlement.Removed);
            Assert.AreEqual(1, purchaseGateway.PurchaseCalls);
            Assert.IsFalse(bannerGateway.IsVisible);
            Assert.AreEqual(0, gateway.ShowCount);
        }

        [UnityTest]
        public IEnumerator FailedAdRemovalPurchaseDoesNotMutateEntitlement()
        {
            var entitlement = new FakeEntitlementProvider();
            var purchaseGateway = new FakeAdRemovalPurchaseGateway { PurchaseResult = false };
            var manager = CreateManager(
                CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f),
                new FakeInterstitialGateway(),
                entitlement,
                adRemovalPurchaseGateway: purchaseGateway);

            Assert.IsFalse(manager.TryPurchaseAdRemoval());
            yield return null;

            Assert.IsFalse(entitlement.Removed);
            Assert.AreEqual(1, purchaseGateway.PurchaseCalls);
        }

        [UnityTest]
        public IEnumerator NotReadyAdRemovalPurchaseDoesNotCallGatewayOrMutateEntitlement()
        {
            var entitlement = new FakeEntitlementProvider();
            var purchaseGateway = new FakeAdRemovalPurchaseGateway { PurchaseReady = false };
            var manager = CreateManager(
                CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f),
                new FakeInterstitialGateway(),
                entitlement,
                adRemovalPurchaseGateway: purchaseGateway);

            Assert.IsFalse(manager.TryPurchaseAdRemoval());
            yield return null;

            Assert.IsFalse(entitlement.Removed);
            Assert.AreEqual(0, purchaseGateway.PurchaseCalls);
        }

        [UnityTest]
        public IEnumerator SuccessfulAdRemovalRestoreMarksEntitlementAndSuppressesAds()
        {
            var gateway = new FakeInterstitialGateway();
            var entitlement = new FakeEntitlementProvider();
            var purchaseGateway = new FakeAdRemovalPurchaseGateway();
            var manager = CreateManager(
                CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f),
                gateway,
                entitlement,
                adRemovalPurchaseGateway: purchaseGateway);

            Assert.IsTrue(manager.TryRestoreAdRemoval());
            EventBus.Emit(new RunEndEvent { IsVictory = false });
            yield return null;

            Assert.IsTrue(entitlement.Removed);
            Assert.AreEqual(1, purchaseGateway.RestoreCalls);
            Assert.AreEqual(0, gateway.ShowCount);
        }

        [UnityTest]
        public IEnumerator FailedAdRemovalRestoreDoesNotMutateEntitlement()
        {
            var entitlement = new FakeEntitlementProvider();
            var purchaseGateway = new FakeAdRemovalPurchaseGateway { RestoreResult = false };
            var manager = CreateManager(
                CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f),
                new FakeInterstitialGateway(),
                entitlement,
                adRemovalPurchaseGateway: purchaseGateway);

            Assert.IsFalse(manager.TryRestoreAdRemoval());
            yield return null;

            Assert.IsFalse(entitlement.Removed);
            Assert.AreEqual(1, purchaseGateway.RestoreCalls);
        }

        [UnityTest]
        public IEnumerator SharedRemoteConfigSuppressesInterstitialAndBannerPolicies()
        {
            var gateway = new FakeInterstitialGateway();
            var bannerGateway = new FakeBannerAdGateway();
            var manager = CreateManager(
                CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f),
                gateway,
                bannerGateway: bannerGateway);
            var remoteConfig = new RemoteConfigService();
            manager.ConfigureRemoteConfig(remoteConfig);

            remoteConfig.ApplyJson("{\"version\":\"ads-off\",\"flags\":[{\"key\":\"ads.interstitial.enabled\",\"value\":false},{\"key\":\"ads.banner.enabled\",\"value\":false}]}");
            EventBus.Emit(new RunEndEvent { IsVictory = false });
            manager.SetBannerPlacement(BannerAdPlacement.Map);
            yield return null;

            Assert.AreEqual(0, gateway.ShowCount);
            Assert.IsFalse(bannerGateway.IsVisible);
            Assert.AreEqual(1, bannerGateway.HideCount);
        }

        [UnityTest]
        public IEnumerator SharedRemoteConfigUpdatesPoliciesAfterManagerConfiguration()
        {
            var gateway = new FakeInterstitialGateway();
            var bannerGateway = new FakeBannerAdGateway();
            var manager = CreateManager(
                CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f),
                gateway,
                bannerGateway: bannerGateway);
            var remoteConfig = new RemoteConfigService();
            manager.ConfigureRemoteConfig(remoteConfig);

            remoteConfig.ApplyJson("{\"version\":\"ads-on\",\"ints\":[{\"key\":\"ads.interstitial.every_n_battles\",\"value\":1}],\"floats\":[{\"key\":\"ads.interstitial.min_interval_seconds\",\"value\":0}]}");
            EventBus.Emit(new BattleReturnedToMapEvent());
            manager.SetBannerPlacement(BannerAdPlacement.Map);
            yield return null;

            Assert.AreEqual(1, gateway.ShowCount);
            Assert.IsTrue(bannerGateway.IsVisible);

            remoteConfig.ApplyJson("{\"version\":\"ads-off\",\"flags\":[{\"key\":\"ads.interstitial.enabled\",\"value\":false},{\"key\":\"ads.banner.enabled\",\"value\":false}],\"ints\":[{\"key\":\"ads.interstitial.every_n_battles\",\"value\":1}],\"floats\":[{\"key\":\"ads.interstitial.min_interval_seconds\",\"value\":0}]}");
            EventBus.Emit(new BattleReturnedToMapEvent());
            manager.SetBannerPlacement(BannerAdPlacement.Map);
            yield return null;

            Assert.AreEqual(1, gateway.ShowCount);
            Assert.IsFalse(bannerGateway.IsVisible);
        }

        [UnityTest]
        public IEnumerator RunCompletedBattleReturnDoesNotRestoreBanner()
        {
            var bannerGateway = new FakeBannerAdGateway();
            CreateManager(
                CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f),
                new FakeInterstitialGateway(),
                bannerGateway: bannerGateway);

            EventBus.Emit(new NodeSelectedEvent { StartsBattle = true });
            EventBus.Emit(new RunCompletedEvent { IsVictory = true, GoldEarned = 99 });
            EventBus.Emit(new BattleReturnedToMapEvent());
            yield return null;

            Assert.IsFalse(bannerGateway.IsVisible);
        }

        [UnityTest]
        public IEnumerator FailedGatewayShowDoesNotResetBattleCounter()
        {
            var gateway = new FakeInterstitialGateway { ShowResult = false };
            var manager = CreateManager(CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f), gateway);

            EventBus.Emit(new RunEndEvent { IsVictory = true });
            EventBus.Emit(new BattleReturnedToMapEvent());
            yield return null;

            Assert.AreEqual(1, gateway.ShowAttempts);
            Assert.AreEqual(0, gateway.ShowCount);
            Assert.AreEqual(1, manager.BattlesSinceLastInterstitial);
        }

        [UnityTest]
        public IEnumerator SuccessfulShowIncrementsSessionAndDailyCounters()
        {
            var gateway = new FakeInterstitialGateway();
            var dateProvider = new FakeAdDateProvider { Day = "20260602" };
            var impressionStore = new FakeAdImpressionStore();
            var manager = CreateManager(
                CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f),
                gateway,
                dateProvider: dateProvider,
                impressionStore: impressionStore);

            EventBus.Emit(new BattleReturnedToMapEvent());
            yield return null;

            Assert.AreEqual(1, gateway.ShowCount);
            Assert.AreEqual(1, manager.SessionInterstitialShownCount);
            Assert.AreEqual(1, impressionStore.GetInterstitialDailyCount("20260602"));
        }

        [UnityTest]
        public IEnumerator SessionCapSuppressesLaterInterstitials()
        {
            var gateway = new FakeInterstitialGateway();
            var policy = CreatePolicy(
                everyNBattles: 1,
                minIntervalSeconds: 0f,
                sessionCap: 1,
                dailyCap: 5);
            CreateManager(policy, gateway);

            EventBus.Emit(new BattleReturnedToMapEvent());
            yield return null;
            EventBus.Emit(new BattleReturnedToMapEvent());
            yield return null;

            Assert.AreEqual(1, gateway.ShowCount);
        }

        [UnityTest]
        public IEnumerator DailyCapSuppressesInterstitialsFromStore()
        {
            var gateway = new FakeInterstitialGateway();
            var dateProvider = new FakeAdDateProvider { Day = "20260602" };
            var impressionStore = new FakeAdImpressionStore();
            impressionStore.SetInterstitialDailyCount("20260602", 5);
            var policy = CreatePolicy(
                everyNBattles: 1,
                minIntervalSeconds: 0f,
                sessionCap: 2,
                dailyCap: 5);
            CreateManager(
                policy,
                gateway,
                dateProvider: dateProvider,
                impressionStore: impressionStore);

            EventBus.Emit(new BattleReturnedToMapEvent());
            yield return null;

            Assert.AreEqual(0, gateway.ShowCount);
        }

        [UnityTest]
        public IEnumerator InterstitialDailyCountUsesSameDayKeyForRequestAndPersist()
        {
            var gateway = new FakeInterstitialGateway();
            var dateProvider = new SequenceAdDateProvider("20260602", "20260603");
            var impressionStore = new FakeAdImpressionStore();
            CreateManager(
                CreatePolicy(everyNBattles: 1, minIntervalSeconds: 0f),
                gateway,
                dateProvider: dateProvider,
                impressionStore: impressionStore);

            EventBus.Emit(new BattleReturnedToMapEvent());
            yield return null;

            Assert.AreEqual(1, gateway.ShowCount);
            Assert.AreEqual(1, impressionStore.GetInterstitialDailyCount("20260602"));
            Assert.AreEqual(0, impressionStore.GetInterstitialDailyCount("20260603"));
        }

        private static AdManager CreateManager(
            InterstitialAdPolicy policy,
            FakeInterstitialGateway gateway,
            FakeEntitlementProvider entitlement = null,
            FakeAdClock clock = null,
            IAdDateProvider dateProvider = null,
            FakeAdImpressionStore impressionStore = null,
            BannerAdPolicy bannerPolicy = null,
            FakeBannerAdGateway bannerGateway = null,
            FakeAdRemovalPurchaseGateway adRemovalPurchaseGateway = null)
        {
            var host = new GameObject("AdManagerTestHost");
            var manager = host.AddComponent<AdManager>();
            manager.Configure(
                policy,
                gateway,
                entitlement,
                clock,
                dateProvider,
                impressionStore,
                bannerPolicy,
                bannerGateway,
                adRemovalPurchaseGateway);
            return manager;
        }

        private static InterstitialAdPolicy CreatePolicy(
            int everyNBattles,
            float minIntervalSeconds,
            int sessionCap = 2,
            int dailyCap = 5)
        {
            var config = new RemoteConfigService();
            config.Apply(new RemoteConfigDocument
            {
                Version = "test",
                Ints = new[]
                {
                    new RemoteConfigIntValue
                    {
                        Key = InterstitialAdPolicy.EveryNBattlesKey,
                        Value = everyNBattles,
                    },
                    new RemoteConfigIntValue
                    {
                        Key = InterstitialAdPolicy.SessionCapKey,
                        Value = sessionCap,
                    },
                    new RemoteConfigIntValue
                    {
                        Key = InterstitialAdPolicy.DailyCapKey,
                        Value = dailyCap,
                    },
                },
                Floats = new[]
                {
                    new RemoteConfigFloatValue
                    {
                        Key = InterstitialAdPolicy.MinIntervalSecondsKey,
                        Value = minIntervalSeconds,
                    },
                },
            });
            return new InterstitialAdPolicy(config);
        }

        private sealed class FakeInterstitialGateway : IInterstitialAdGateway
        {
            public bool Ready = true;
            public bool ShowResult = true;
            public int ShowAttempts;
            public int ShowCount;

            public bool IsReady => Ready;

            public bool Show()
            {
                ShowAttempts++;
                if (!ShowResult)
                    return false;

                ShowCount++;
                return true;
            }
        }

        private sealed class FakeEntitlementProvider : IAdRemovalEntitlementStore
        {
            public bool Removed;

            public bool AdsRemoved => Removed;

            public void SetAdsRemoved(bool removed)
            {
                Removed = removed;
            }
        }

        private sealed class FakeAdClock : IAdClock
        {
            public float Now;

            public float RealtimeSinceStartup => Now;
        }

        private sealed class FakeAdDateProvider : IAdDateProvider
        {
            public string Day;

            public string TodayKey => Day;
        }

        private sealed class SequenceAdDateProvider : IAdDateProvider
        {
            private readonly string[] _days;
            private int _index;

            public SequenceAdDateProvider(params string[] days)
            {
                _days = days;
            }

            public string TodayKey
            {
                get
                {
                    int index = _index < _days.Length ? _index : _days.Length - 1;
                    _index++;
                    return _days[index];
                }
            }
        }

        private sealed class FakeAdImpressionStore : IAdImpressionStore
        {
            private readonly System.Collections.Generic.Dictionary<string, int> _dailyCounts = new();

            public int GetInterstitialDailyCount(string dayKey)
            {
                return _dailyCounts.TryGetValue(dayKey, out int count) ? count : 0;
            }

            public void SetInterstitialDailyCount(string dayKey, int count)
            {
                _dailyCounts[dayKey] = count;
            }
        }

        private sealed class FakeBannerAdGateway : IBannerAdGateway
        {
            public bool IsVisible { get; private set; }
            public int ShowCount { get; private set; }
            public int HideCount { get; private set; }
            public BannerAdPlacement LastPlacement { get; private set; }

            public void Show(BannerAdPlacement placement)
            {
                IsVisible = true;
                ShowCount++;
                LastPlacement = placement;
            }

            public void Hide()
            {
                IsVisible = false;
                HideCount++;
            }
        }

        private sealed class FakeAdRemovalPurchaseGateway : IAdRemovalPurchaseGateway
        {
            public bool PurchaseReady = true;
            public bool RestoreReady = true;
            public bool PurchaseResult = true;
            public bool RestoreResult = true;
            public int PurchaseCalls;
            public int RestoreCalls;

            public bool IsPurchaseReady => PurchaseReady;
            public bool IsRestoreReady => RestoreReady;

            public bool PurchaseAdRemoval()
            {
                PurchaseCalls++;
                return PurchaseResult;
            }

            public bool RestoreAdRemoval()
            {
                RestoreCalls++;
                return RestoreResult;
            }
        }
    }
}
