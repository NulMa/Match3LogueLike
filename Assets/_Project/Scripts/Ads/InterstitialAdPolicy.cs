using Match3.Core.Remote;
using UnityEngine;

namespace Match3.Ads
{
    public enum InterstitialAdTrigger
    {
        BattleReturnedToMap,
        RunEnded
    }

    public readonly struct InterstitialAdRequest
    {
        public InterstitialAdRequest(
            InterstitialAdTrigger trigger,
            int battlesSinceLastShown,
            float secondsSinceLastShown,
            bool adsRemoved,
            int sessionShownCount = 0,
            int dailyShownCount = 0)
        {
            Trigger = trigger;
            BattlesSinceLastShown = battlesSinceLastShown;
            SecondsSinceLastShown = secondsSinceLastShown;
            AdsRemoved = adsRemoved;
            SessionShownCount = sessionShownCount;
            DailyShownCount = dailyShownCount;
        }

        public InterstitialAdTrigger Trigger { get; }
        public int BattlesSinceLastShown { get; }
        public float SecondsSinceLastShown { get; }
        public bool AdsRemoved { get; }
        public int SessionShownCount { get; }
        public int DailyShownCount { get; }
    }

    public sealed class InterstitialAdPolicy
    {
        public const string EnabledKey = "ads.interstitial.enabled";
        public const string ShowOnRunEndKey = "ads.interstitial.show_on_run_end";
        public const string ShowOnBattleReturnKey = "ads.interstitial.show_on_battle_return";
        public const string EveryNBattlesKey = "ads.interstitial.every_n_battles";
        public const string MinIntervalSecondsKey = "ads.interstitial.min_interval_seconds";
        public const string SessionCapKey = "ads.interstitial.session_cap";
        public const string DailyCapKey = "ads.interstitial.daily_cap";

        private const int DefaultEveryNBattles = 3;
        private const float DefaultMinIntervalSeconds = 300f;
        private const int DefaultSessionCap = 2;
        private const int DefaultDailyCap = 5;

        private readonly RemoteConfigService _remoteConfig;

        public InterstitialAdPolicy(RemoteConfigService remoteConfig = null)
        {
            _remoteConfig = remoteConfig ?? new RemoteConfigService();
        }

        public bool ShouldShow(InterstitialAdRequest request)
        {
            if (request.AdsRemoved)
                return false;

            if (!_remoteConfig.GetBool(EnabledKey, true))
                return false;

            if (SecondsSinceLastShown(request) < MinIntervalSeconds)
                return false;

            if (Mathf.Max(0, request.SessionShownCount) >= SessionCap)
                return false;

            if (Mathf.Max(0, request.DailyShownCount) >= DailyCap)
                return false;

            switch (request.Trigger)
            {
                case InterstitialAdTrigger.RunEnded:
                    return _remoteConfig.GetBool(ShowOnRunEndKey, true);
                case InterstitialAdTrigger.BattleReturnedToMap:
                    return _remoteConfig.GetBool(ShowOnBattleReturnKey, true)
                        && Mathf.Max(0, request.BattlesSinceLastShown) >= EveryNBattles;
                default:
                    return false;
            }
        }

        public int EveryNBattles => Mathf.Max(1, _remoteConfig.GetInt(EveryNBattlesKey, DefaultEveryNBattles));

        public float MinIntervalSeconds => Mathf.Max(0f, _remoteConfig.GetFloat(
            MinIntervalSecondsKey,
            DefaultMinIntervalSeconds));

        public int SessionCap => Mathf.Max(0, _remoteConfig.GetInt(SessionCapKey, DefaultSessionCap));

        public int DailyCap => Mathf.Max(0, _remoteConfig.GetInt(DailyCapKey, DefaultDailyCap));

        private static float SecondsSinceLastShown(InterstitialAdRequest request)
        {
            return request.SecondsSinceLastShown < 0f ? float.MaxValue : request.SecondsSinceLastShown;
        }
    }
}
