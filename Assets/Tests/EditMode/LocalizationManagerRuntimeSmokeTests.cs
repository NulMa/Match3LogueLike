using Match3.Core;
using NUnit.Framework;

namespace Match3.Tests
{
    public class LocalizationManagerRuntimeSmokeTests
    {
        [TearDown]
        public void TearDown()
        {
            LocalizationManager.SetLanguage("en");
        }

        [Test]
        public void MissingLanguageFallsBackToEnglishTable()
        {
            LocalizationManager.SetLanguage("zz_missing_language");

            Assert.AreEqual("Unknown Enemy", LocalizationManager.Get("enemy.name.unknown"));
        }

        [Test]
        public void MissingKeyReturnsKey()
        {
            LocalizationManager.SetLanguage("en");

            Assert.AreEqual("missing.runtime.key", LocalizationManager.Get("missing.runtime.key"));
        }

        [Test]
        public void FormattedKeysSubstituteRuntimeArguments()
        {
            LocalizationManager.SetLanguage("en");

            Assert.AreEqual("HP 7 / 80", LocalizationManager.Get("map.hp", 7, 80));
        }
    }
}
