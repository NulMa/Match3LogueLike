using Match3.Ads;
using Match3.Core.Remote;
using NUnit.Framework;

namespace Match3.Tests
{
    public class InterstitialAdPolicyTests
    {
        [Test]
        public void ShouldShow_ReturnsFalseWhenAdsRemoved()
        {
            var policy = new InterstitialAdPolicy();

            Assert.IsFalse(policy.ShouldShow(new InterstitialAdRequest(
                InterstitialAdTrigger.RunEnded,
                10,
                999f,
                adsRemoved: true)));
        }

        [Test]
        public void ShouldShow_UsesRemoteEnabledFlag()
        {
            var config = new RemoteConfigService();
            config.ApplyJson("{\"version\":\"1.0.0\",\"flags\":[{\"key\":\"ads.interstitial.enabled\",\"value\":false}]}");
            var policy = new InterstitialAdPolicy(config);

            Assert.IsFalse(policy.ShouldShow(new InterstitialAdRequest(
                InterstitialAdTrigger.RunEnded,
                10,
                999f,
                adsRemoved: false)));
        }

        [Test]
        public void ShouldShow_RequiresMinimumInterval()
        {
            var config = new RemoteConfigService();
            config.ApplyJson("{\"version\":\"1.0.0\",\"floats\":[{\"key\":\"ads.interstitial.min_interval_seconds\",\"value\":120}]}");
            var policy = new InterstitialAdPolicy(config);

            Assert.IsFalse(policy.ShouldShow(new InterstitialAdRequest(
                InterstitialAdTrigger.RunEnded,
                10,
                119f,
                adsRemoved: false)));

            Assert.IsTrue(policy.ShouldShow(new InterstitialAdRequest(
                InterstitialAdTrigger.RunEnded,
                10,
                120f,
                adsRemoved: false)));
        }

        [Test]
        public void ShouldShow_BattleReturnUsesRemoteFrequency()
        {
            var config = new RemoteConfigService();
            config.ApplyJson("{\"version\":\"1.0.0\",\"ints\":[{\"key\":\"ads.interstitial.every_n_battles\",\"value\":2}]}");
            var policy = new InterstitialAdPolicy(config);

            Assert.IsFalse(policy.ShouldShow(new InterstitialAdRequest(
                InterstitialAdTrigger.BattleReturnedToMap,
                1,
                999f,
                adsRemoved: false)));

            Assert.IsTrue(policy.ShouldShow(new InterstitialAdRequest(
                InterstitialAdTrigger.BattleReturnedToMap,
                2,
                999f,
                adsRemoved: false)));
        }

        [Test]
        public void ShouldShow_AllowsRunEndIndependentlyFromBattleCount()
        {
            var policy = new InterstitialAdPolicy();

            Assert.IsTrue(policy.ShouldShow(new InterstitialAdRequest(
                InterstitialAdTrigger.RunEnded,
                0,
                999f,
                adsRemoved: false)));
        }

        [Test]
        public void ShouldShow_CanDisableIndividualTriggers()
        {
            var config = new RemoteConfigService();
            config.ApplyJson("{\"version\":\"1.0.0\",\"flags\":[{\"key\":\"ads.interstitial.show_on_run_end\",\"value\":false},{\"key\":\"ads.interstitial.show_on_battle_return\",\"value\":false}],\"ints\":[{\"key\":\"ads.interstitial.every_n_battles\",\"value\":1}]}");
            var policy = new InterstitialAdPolicy(config);

            Assert.IsFalse(policy.ShouldShow(new InterstitialAdRequest(
                InterstitialAdTrigger.RunEnded,
                10,
                999f,
                adsRemoved: false)));

            Assert.IsFalse(policy.ShouldShow(new InterstitialAdRequest(
                InterstitialAdTrigger.BattleReturnedToMap,
                10,
                999f,
                adsRemoved: false)));
        }

        [Test]
        public void FrequencyAndIntervalClampInvalidRemoteValues()
        {
            var config = new RemoteConfigService();
            config.ApplyJson("{\"version\":\"1.0.0\",\"ints\":[{\"key\":\"ads.interstitial.every_n_battles\",\"value\":0}],\"floats\":[{\"key\":\"ads.interstitial.min_interval_seconds\",\"value\":-5}]}");
            var policy = new InterstitialAdPolicy(config);

            Assert.AreEqual(1, policy.EveryNBattles);
            Assert.AreEqual(0f, policy.MinIntervalSeconds);
            Assert.IsTrue(policy.ShouldShow(new InterstitialAdRequest(
                InterstitialAdTrigger.BattleReturnedToMap,
                1,
                0f,
                adsRemoved: false)));
        }

        [Test]
        public void ShouldShow_RespectsRemoteSessionAndDailyCaps()
        {
            var config = new RemoteConfigService();
            config.ApplyJson("{\"version\":\"1.0.0\",\"ints\":[{\"key\":\"ads.interstitial.session_cap\",\"value\":2},{\"key\":\"ads.interstitial.daily_cap\",\"value\":5}]}");
            var policy = new InterstitialAdPolicy(config);

            Assert.IsFalse(policy.ShouldShow(new InterstitialAdRequest(
                InterstitialAdTrigger.RunEnded,
                10,
                999f,
                adsRemoved: false,
                sessionShownCount: 2,
                dailyShownCount: 0)));

            Assert.IsFalse(policy.ShouldShow(new InterstitialAdRequest(
                InterstitialAdTrigger.RunEnded,
                10,
                999f,
                adsRemoved: false,
                sessionShownCount: 0,
                dailyShownCount: 5)));

            Assert.IsTrue(policy.ShouldShow(new InterstitialAdRequest(
                InterstitialAdTrigger.RunEnded,
                10,
                999f,
                adsRemoved: false,
                sessionShownCount: 1,
                dailyShownCount: 4)));
        }

        [Test]
        public void CapsClampInvalidRemoteValuesToDisableInterstitials()
        {
            var config = new RemoteConfigService();
            config.ApplyJson("{\"version\":\"1.0.0\",\"ints\":[{\"key\":\"ads.interstitial.session_cap\",\"value\":-1},{\"key\":\"ads.interstitial.daily_cap\",\"value\":-1}]}");
            var policy = new InterstitialAdPolicy(config);

            Assert.AreEqual(0, policy.SessionCap);
            Assert.AreEqual(0, policy.DailyCap);
            Assert.IsFalse(policy.ShouldShow(new InterstitialAdRequest(
                InterstitialAdTrigger.RunEnded,
                10,
                999f,
                adsRemoved: false)));
        }
    }
}
