using Match3.Core;
using Match3.Core.Remote;
using UnityEngine;

namespace Match3.Ads
{
    public interface IInterstitialAdGateway
    {
        bool IsReady { get; }
        bool Show();
    }

    public interface IBannerAdGateway
    {
        bool IsVisible { get; }
        void Show(BannerAdPlacement placement);
        void Hide();
    }

    public interface IAdEntitlementProvider
    {
        bool AdsRemoved { get; }
    }

    public interface IAdRemovalEntitlementStore : IAdEntitlementProvider
    {
        void SetAdsRemoved(bool removed);
    }

    public interface IAdRemovalPurchaseGateway
    {
        bool IsPurchaseReady { get; }
        bool IsRestoreReady { get; }
        bool PurchaseAdRemoval();
        bool RestoreAdRemoval();
    }

    public interface IAdClock
    {
        float RealtimeSinceStartup { get; }
    }

    public interface IAdDateProvider
    {
        string TodayKey { get; }
    }

    public interface IAdImpressionStore
    {
        int GetInterstitialDailyCount(string dayKey);
        void SetInterstitialDailyCount(string dayKey, int count);
    }

    public sealed class AdManager : MonoBehaviour
    {
        private InterstitialAdPolicy _interstitialPolicy;
        private BannerAdPolicy _bannerPolicy;
        private IInterstitialAdGateway _interstitialGateway;
        private IBannerAdGateway _bannerGateway;
        private IAdEntitlementProvider _entitlementProvider;
        private IAdRemovalPurchaseGateway _adRemovalPurchaseGateway;
        private IAdClock _clock;
        private IAdDateProvider _dateProvider;
        private IAdImpressionStore _impressionStore;
        private int _battlesSinceLastInterstitial;
        private float _lastInterstitialShownAt = -1f;
        private int _sessionInterstitialShownCount;
        private bool _runCompletedFlow;

        public int BattlesSinceLastInterstitial => _battlesSinceLastInterstitial;
        public int SessionInterstitialShownCount => _sessionInterstitialShownCount;
        public bool IsBannerVisible => _bannerGateway != null && _bannerGateway.IsVisible;

        public void Configure(
            InterstitialAdPolicy interstitialPolicy,
            IInterstitialAdGateway interstitialGateway,
            IAdEntitlementProvider entitlementProvider = null,
            IAdClock clock = null,
            IAdDateProvider dateProvider = null,
            IAdImpressionStore impressionStore = null,
            BannerAdPolicy bannerPolicy = null,
            IBannerAdGateway bannerGateway = null,
            IAdRemovalPurchaseGateway adRemovalPurchaseGateway = null)
        {
            _interstitialPolicy = interstitialPolicy ?? new InterstitialAdPolicy();
            _bannerPolicy = bannerPolicy ?? new BannerAdPolicy();
            _interstitialGateway = interstitialGateway ?? NullInterstitialAdGateway.Instance;
            _bannerGateway = bannerGateway ?? NullBannerAdGateway.Instance;
            _entitlementProvider = entitlementProvider ?? PlayerPrefsAdEntitlementProvider.Instance;
            _adRemovalPurchaseGateway = adRemovalPurchaseGateway ?? NullAdRemovalPurchaseGateway.Instance;
            _clock = clock ?? UnityAdClock.Instance;
            _dateProvider = dateProvider ?? SystemAdDateProvider.Instance;
            _impressionStore = impressionStore ?? PlayerPrefsAdImpressionStore.Instance;
        }

        public void ConfigureRemoteConfig(RemoteConfigService remoteConfig)
        {
            remoteConfig ??= new RemoteConfigService();
            _interstitialPolicy = new InterstitialAdPolicy(remoteConfig);
            _bannerPolicy = new BannerAdPolicy(remoteConfig);
        }

        public void ConfigureAdRemovalPurchaseGateway(IAdRemovalPurchaseGateway gateway)
        {
            _adRemovalPurchaseGateway = gateway ?? NullAdRemovalPurchaseGateway.Instance;
        }

        private void Awake()
        {
            EnsureConfigured();
        }

        private void OnEnable()
        {
            EnsureConfigured();
            EventBus.Subscribe<RunStartedEvent>(OnRunStarted);
            EventBus.Subscribe<NodeSelectedEvent>(OnNodeSelected);
            EventBus.Subscribe<RunEndEvent>(OnRunEnd);
            EventBus.Subscribe<RunCompletedEvent>(OnRunCompleted);
            EventBus.Subscribe<BattleReturnedToMapEvent>(OnBattleReturnedToMap);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RunStartedEvent>(OnRunStarted);
            EventBus.Unsubscribe<NodeSelectedEvent>(OnNodeSelected);
            EventBus.Unsubscribe<RunEndEvent>(OnRunEnd);
            EventBus.Unsubscribe<RunCompletedEvent>(OnRunCompleted);
            EventBus.Unsubscribe<BattleReturnedToMapEvent>(OnBattleReturnedToMap);
        }

        private void OnRunStarted(RunStartedEvent _)
        {
            _runCompletedFlow = false;
            _battlesSinceLastInterstitial = 0;
            SetBannerPlacement(BannerAdPlacement.Map);
        }

        private void OnNodeSelected(NodeSelectedEvent _)
        {
            if (_.StartsBattle)
                HideBanner();
        }

        private void OnRunEnd(RunEndEvent evt)
        {
            if (evt.IsVictory)
                return;

            TryShowInterstitial(InterstitialAdTrigger.RunEnded);
        }

        private void OnRunCompleted(RunCompletedEvent evt)
        {
            if (!evt.IsVictory)
                return;

            _runCompletedFlow = true;
            TryShowInterstitial(InterstitialAdTrigger.RunEnded);
        }

        private void OnBattleReturnedToMap(BattleReturnedToMapEvent _)
        {
            if (_runCompletedFlow)
                return;

            SetBannerPlacement(BannerAdPlacement.Map);
            _battlesSinceLastInterstitial++;
            TryShowInterstitial(InterstitialAdTrigger.BattleReturnedToMap);
        }

        public void SetBannerPlacement(BannerAdPlacement placement)
        {
            EnsureConfigured();

            if (_bannerPolicy.ShouldShow(new BannerAdRequest(placement, _entitlementProvider.AdsRemoved)))
                _bannerGateway.Show(placement);
            else
                _bannerGateway.Hide();
        }

        public void HideBanner()
        {
            EnsureConfigured();
            _bannerGateway.Hide();
        }

        public bool TryPurchaseAdRemoval()
        {
            EnsureConfigured();

            if (!AdRemovalPurchaseService.TryPurchaseAdRemoval(_adRemovalPurchaseGateway, GetEntitlementStore()))
                return false;

            HideBanner();
            return true;
        }

        public bool TryRestoreAdRemoval()
        {
            EnsureConfigured();

            if (!AdRemovalPurchaseService.TryRestoreAdRemoval(_adRemovalPurchaseGateway, GetEntitlementStore()))
                return false;

            HideBanner();
            return true;
        }

        private bool TryShowInterstitial(InterstitialAdTrigger trigger)
        {
            EnsureConfigured();

            if (!_interstitialGateway.IsReady)
                return false;

            string todayKey = _dateProvider.TodayKey;
            var request = new InterstitialAdRequest(
                trigger,
                _battlesSinceLastInterstitial,
                SecondsSinceLastInterstitial(),
                _entitlementProvider.AdsRemoved,
                _sessionInterstitialShownCount,
                _impressionStore.GetInterstitialDailyCount(todayKey));

            if (!_interstitialPolicy.ShouldShow(request))
                return false;

            if (!_interstitialGateway.Show())
                return false;

            _lastInterstitialShownAt = _clock.RealtimeSinceStartup;
            _battlesSinceLastInterstitial = 0;
            _sessionInterstitialShownCount++;
            _impressionStore.SetInterstitialDailyCount(
                todayKey,
                _impressionStore.GetInterstitialDailyCount(todayKey) + 1);
            return true;
        }

        private float SecondsSinceLastInterstitial()
        {
            return _lastInterstitialShownAt < 0f
                ? -1f
                : Mathf.Max(0f, _clock.RealtimeSinceStartup - _lastInterstitialShownAt);
        }

        private IAdRemovalEntitlementStore GetEntitlementStore()
        {
            return _entitlementProvider as IAdRemovalEntitlementStore;
        }

        private void EnsureConfigured()
        {
            _interstitialPolicy ??= new InterstitialAdPolicy();
            _bannerPolicy ??= new BannerAdPolicy();
            _interstitialGateway ??= NullInterstitialAdGateway.Instance;
            _bannerGateway ??= NullBannerAdGateway.Instance;
            _entitlementProvider ??= PlayerPrefsAdEntitlementProvider.Instance;
            _adRemovalPurchaseGateway ??= NullAdRemovalPurchaseGateway.Instance;
            _clock ??= UnityAdClock.Instance;
            _dateProvider ??= SystemAdDateProvider.Instance;
            _impressionStore ??= PlayerPrefsAdImpressionStore.Instance;
        }
    }

    public static class AdRemovalPurchaseService
    {
        public static bool TryPurchaseAdRemoval(
            IAdRemovalPurchaseGateway gateway,
            IAdRemovalEntitlementStore entitlementStore)
        {
            if (gateway == null || entitlementStore == null || !gateway.IsPurchaseReady)
                return false;

            if (!gateway.PurchaseAdRemoval())
                return false;

            entitlementStore.SetAdsRemoved(true);
            return true;
        }

        public static bool TryRestoreAdRemoval(
            IAdRemovalPurchaseGateway gateway,
            IAdRemovalEntitlementStore entitlementStore)
        {
            if (gateway == null || entitlementStore == null || !gateway.IsRestoreReady)
                return false;

            if (!gateway.RestoreAdRemoval())
                return false;

            entitlementStore.SetAdsRemoved(true);
            return true;
        }
    }

    internal sealed class NullInterstitialAdGateway : IInterstitialAdGateway
    {
        public static readonly NullInterstitialAdGateway Instance = new NullInterstitialAdGateway();

        public bool IsReady => false;

        private NullInterstitialAdGateway()
        {
        }

        public bool Show() => false;
    }

    internal sealed class NullBannerAdGateway : IBannerAdGateway
    {
        public static readonly NullBannerAdGateway Instance = new NullBannerAdGateway();

        public bool IsVisible => false;

        private NullBannerAdGateway()
        {
        }

        public void Show(BannerAdPlacement placement)
        {
        }

        public void Hide()
        {
        }
    }

    internal sealed class NullAdRemovalPurchaseGateway : IAdRemovalPurchaseGateway
    {
        public static readonly NullAdRemovalPurchaseGateway Instance = new NullAdRemovalPurchaseGateway();

        public bool IsPurchaseReady => false;
        public bool IsRestoreReady => false;

        private NullAdRemovalPurchaseGateway()
        {
        }

        public bool PurchaseAdRemoval() => false;
        public bool RestoreAdRemoval() => false;
    }

    public sealed class PlayerPrefsAdEntitlementProvider : IAdRemovalEntitlementStore
    {
        public const string AdsRemovedKey = "ads.removed";
        public static readonly PlayerPrefsAdEntitlementProvider Instance = new PlayerPrefsAdEntitlementProvider();

        public bool AdsRemoved => PlayerPrefs.GetInt(AdsRemovedKey, 0) == 1;

        private PlayerPrefsAdEntitlementProvider()
        {
        }

        public void SetAdsRemoved(bool removed)
        {
            PlayerPrefs.SetInt(AdsRemovedKey, removed ? 1 : 0);
            PlayerPrefs.Save();
        }
    }

    internal sealed class UnityAdClock : IAdClock
    {
        public static readonly UnityAdClock Instance = new UnityAdClock();

        public float RealtimeSinceStartup => Time.realtimeSinceStartup;

        private UnityAdClock()
        {
        }
    }

    internal sealed class SystemAdDateProvider : IAdDateProvider
    {
        public static readonly SystemAdDateProvider Instance = new SystemAdDateProvider();

        public string TodayKey => System.DateTime.Now.ToString("yyyyMMdd");

        private SystemAdDateProvider()
        {
        }
    }

    public sealed class PlayerPrefsAdImpressionStore : IAdImpressionStore
    {
        public const string InterstitialDailyCountPrefix = "ads.interstitial.daily_count.";
        public static readonly PlayerPrefsAdImpressionStore Instance = new PlayerPrefsAdImpressionStore();

        private PlayerPrefsAdImpressionStore()
        {
        }

        public int GetInterstitialDailyCount(string dayKey)
        {
            return PlayerPrefs.GetInt(GetInterstitialDailyCountKey(dayKey), 0);
        }

        public void SetInterstitialDailyCount(string dayKey, int count)
        {
            PlayerPrefs.SetInt(GetInterstitialDailyCountKey(dayKey), Mathf.Max(0, count));
            PlayerPrefs.Save();
        }

        public static string GetInterstitialDailyCountKey(string dayKey)
        {
            return InterstitialDailyCountPrefix + dayKey;
        }
    }
}
