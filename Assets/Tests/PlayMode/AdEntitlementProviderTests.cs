using Match3.Ads;
using NUnit.Framework;
using UnityEngine;

namespace Match3.Tests
{
    public class AdEntitlementProviderTests
    {
        [SetUp]
        public void SetUp()
        {
            PlayerPrefs.DeleteKey(PlayerPrefsAdEntitlementProvider.AdsRemovedKey);
        }

        [TearDown]
        public void TearDown()
        {
            PlayerPrefs.DeleteKey(PlayerPrefsAdEntitlementProvider.AdsRemovedKey);
        }

        [Test]
        public void PlayerPrefsAdEntitlementProvider_PersistsAdsRemovedState()
        {
            PlayerPrefsAdEntitlementProvider.Instance.SetAdsRemoved(true);

            Assert.IsTrue(PlayerPrefsAdEntitlementProvider.Instance.AdsRemoved);

            PlayerPrefsAdEntitlementProvider.Instance.SetAdsRemoved(false);

            Assert.IsFalse(PlayerPrefsAdEntitlementProvider.Instance.AdsRemoved);
        }

        [Test]
        public void PlayerPrefsAdImpressionStore_PersistsDailyInterstitialCount()
        {
            string key = PlayerPrefsAdImpressionStore.GetInterstitialDailyCountKey("20260602");
            PlayerPrefs.DeleteKey(key);

            PlayerPrefsAdImpressionStore.Instance.SetInterstitialDailyCount("20260602", 3);

            Assert.AreEqual(3, PlayerPrefsAdImpressionStore.Instance.GetInterstitialDailyCount("20260602"));

            PlayerPrefs.DeleteKey(key);
        }
    }
}
