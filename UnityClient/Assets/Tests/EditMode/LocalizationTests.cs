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

        [Test]
        public void ArabicFix_PreservesLatinAndDigitOrder_AndIsIdempotent()
        {
            string mixed = ArabicText.Fix("abc دفاع 12");
            StringAssert.Contains("abc", mixed);
            Assert.IsFalse(mixed.Contains("cba"), "Latin run must keep logical order");
            StringAssert.Contains("12", mixed);
            Assert.IsFalse(mixed.Contains("21"), "Digit run must keep logical order");
            Assert.AreEqual(mixed, ArabicText.Fix(mixed), "Fix must be idempotent on already-shaped text");
        }

        [Test]
        public void ArabicFix_PureArabic_StillShapesAndReverses()
        {
            const string input = "سلام";
            string fixedText = ArabicText.Fix(input);
            Assert.AreEqual(input.Length, fixedText.Length);
            Assert.AreNotEqual(input, fixedText, "Pure Arabic must be shaped/reversed for LTR OnGUI");
            foreach (char c in fixedText)
            {
                Assert.IsFalse(c >= '\u0600' && c <= '\u06FF', "Base Arabic letters must become presentation forms");
            }
        }

        [Test]
        public void PendingLanguage_IsNotPersistedBeforeApply()
        {
            Loc.SetLanguage("ar");
            Loc.RequestLanguage("en");
            Assert.IsTrue(Loc.HasPendingLanguageChange);
            // Simulate a process restart: prefs must still hold the applied language.
            Loc.LoadSavedLanguage();
            Assert.AreEqual("ar", Loc.CurrentLanguage, "Pending choice must not persist before Apply");
            Loc.CancelPendingLanguage();
            Loc.SetLanguage("ar");
        }
    }
}
#endif
