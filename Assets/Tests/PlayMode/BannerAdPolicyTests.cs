using Match3.Ads;
using Match3.Core.Remote;
using NUnit.Framework;

namespace Match3.Tests
{
    public class BannerAdPolicyTests
    {
        [Test]
        public void ShouldShow_ReturnsFalseWhenAdsRemoved()
        {
            var policy = new BannerAdPolicy();

            Assert.IsFalse(policy.ShouldShow(new BannerAdRequest(
                BannerAdPlacement.Map,
                adsRemoved: true)));
        }

        [Test]
        public void ShouldShow_UsesRemoteEnabledFlag()
        {
            var config = new RemoteConfigService();
            config.ApplyJson("{\"version\":\"1.0.0\",\"flags\":[{\"key\":\"ads.banner.enabled\",\"value\":false}]}");
            var policy = new BannerAdPolicy(config);

            Assert.IsFalse(policy.ShouldShow(new BannerAdRequest(
                BannerAdPlacement.Map,
                adsRemoved: false)));
        }

        [Test]
        public void ShouldShow_AllowsMainMenuAndMapByDefault()
        {
            var policy = new BannerAdPolicy();

            Assert.IsTrue(policy.ShouldShow(new BannerAdRequest(
                BannerAdPlacement.MainMenu,
                adsRemoved: false)));
            Assert.IsTrue(policy.ShouldShow(new BannerAdRequest(
                BannerAdPlacement.Map,
                adsRemoved: false)));
        }

        [Test]
        public void ShouldShow_NeverAllowsBattlePlacement()
        {
            var policy = new BannerAdPolicy();

            Assert.IsFalse(policy.ShouldShow(new BannerAdRequest(
                BannerAdPlacement.Battle,
                adsRemoved: false)));
        }

        [Test]
        public void ShouldShow_CanDisableIndividualMenuAndMapPlacements()
        {
            var config = new RemoteConfigService();
            config.ApplyJson("{\"version\":\"1.0.0\",\"flags\":[{\"key\":\"ads.banner.show_on_main_menu\",\"value\":false},{\"key\":\"ads.banner.show_on_map\",\"value\":false}]}");
            var policy = new BannerAdPolicy(config);

            Assert.IsFalse(policy.ShouldShow(new BannerAdRequest(
                BannerAdPlacement.MainMenu,
                adsRemoved: false)));
            Assert.IsFalse(policy.ShouldShow(new BannerAdRequest(
                BannerAdPlacement.Map,
                adsRemoved: false)));
        }
    }
}
