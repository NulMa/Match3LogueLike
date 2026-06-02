using Match3.Core.Remote;

namespace Match3.Ads
{
    public enum BannerAdPlacement
    {
        MainMenu,
        Map,
        Battle
    }

    public readonly struct BannerAdRequest
    {
        public BannerAdRequest(BannerAdPlacement placement, bool adsRemoved)
        {
            Placement = placement;
            AdsRemoved = adsRemoved;
        }

        public BannerAdPlacement Placement { get; }
        public bool AdsRemoved { get; }
    }

    public sealed class BannerAdPolicy
    {
        public const string EnabledKey = "ads.banner.enabled";
        public const string ShowOnMainMenuKey = "ads.banner.show_on_main_menu";
        public const string ShowOnMapKey = "ads.banner.show_on_map";

        private readonly RemoteConfigService _remoteConfig;

        public BannerAdPolicy(RemoteConfigService remoteConfig = null)
        {
            _remoteConfig = remoteConfig ?? new RemoteConfigService();
        }

        public bool ShouldShow(BannerAdRequest request)
        {
            if (request.AdsRemoved)
                return false;

            if (!_remoteConfig.GetBool(EnabledKey, true))
                return false;

            switch (request.Placement)
            {
                case BannerAdPlacement.MainMenu:
                    return _remoteConfig.GetBool(ShowOnMainMenuKey, true);
                case BannerAdPlacement.Map:
                    return _remoteConfig.GetBool(ShowOnMapKey, true);
                default:
                    return false;
            }
        }
    }
}
