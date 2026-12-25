#if UNITY_EDITOR && UNITY_INCLUDE_TESTS
using System.Collections.Generic;
using ArenaStrike.Client;
using NUnit.Framework;

namespace ArenaStrike.Client.Tests
{
    public class LocalizationTests
    {
        [Test]
        public void DefaultLanguage_IsArabic_AndSwitchesToEnglish()
        {
            Loc.SetLanguage("ar");
            Assert.AreEqual("ar", Loc.CurrentLanguage);
            Assert.IsTrue(Loc.IsRtl);
            Assert.AreEqual("إطلاق", Loc.Raw("fire"));

            Loc.SetLanguage("en");
            Assert.AreEqual("en", Loc.CurrentLanguage);
            Assert.IsFalse(Loc.IsRtl);
            Assert.AreEqual("FIRE", Loc.T("fire"));

            Loc.SetLanguage("ar");
        }

        [Test]
        public void RegisterLanguage_AllowsEasyFutureLanguageExtension()
        {
            Loc.RegisterLanguage("fr", new Dictionary<string, string> { ["fire"] = "TIRER" }, false);
            Loc.SetLanguage("fr");
            Assert.AreEqual("TIRER", Loc.T("fire"));
            // Missing key falls back cleanly to Arabic default
            Assert.AreEqual("تلقيم", Loc.Raw("reload"));

            Loc.SetLanguage("ar");
        }

        [Test]
        public void PendingLanguage_AppliesOnRestart_OrCancelsCleanly()
        {
            Loc.SetLanguage("ar");
            Loc.RequestLanguage("en");
            Assert.IsTrue(Loc.HasPendingLanguageChange);
            Assert.AreEqual("ar", Loc.CurrentLanguage);

            Loc.CancelPendingLanguage();
            Assert.IsFalse(Loc.HasPendingLanguageChange);
            Assert.AreEqual("ar", Loc.PendingLanguage);

            Loc.RequestLanguage("en");
            Loc.ApplyPendingLanguageForRestart();
            Assert.IsFalse(Loc.HasPendingLanguageChange);
            Assert.AreEqual("en", Loc.CurrentLanguage);

            Loc.SetLanguage("ar");
        }
    }
}
#endif
