#if UNITY_EDITOR && UNITY_INCLUDE_TESTS
using ArenaStrike.Client.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;

namespace ArenaStrike.Client.Tests
{
    public class MobileBuildSettingsTests
    {
        [Test]
        public void AndroidSettings_TargetAndroid12Plus_WithArm64AndIl2Cpp()
        {
            MobileBuild.ConfigureAndroidSettings();

            Assert.GreaterOrEqual(
                (int)PlayerSettings.Android.minSdkVersion,
                (int)AndroidSdkVersions.AndroidApiLevel31,
                "Minimum Android SDK must be Android 12 (API 31) or higher.");
            Assert.AreEqual(
                ScriptingImplementation.IL2CPP,
                PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android));
            Assert.IsTrue(
                (PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0,
                "ARM64 architecture must be enabled for Android 12+ devices.");
            Assert.IsFalse(
                EditorUserBuildSettings.buildAppBundle,
                "APK build requires buildAppBundle to be false.");
        }

        [Test]
        public void IosSettings_TargetIos15Plus_WithIl2Cpp()
        {
            MobileBuild.ConfigureIosSettings();

            Assert.AreEqual(
                ScriptingImplementation.IL2CPP,
                PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS));
            Assert.AreEqual("15.0", PlayerSettings.iOS.targetOSVersionString);
            Assert.AreEqual(MobileBuild.PackageId, PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS));
        }

        [Test]
        public void MobileOrientation_IsLockedToLandscape_AndBuildNumberPositive()
        {
            MobileBuild.ConfigureMobileOrientation();
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeLeft);
            Assert.IsTrue(PlayerSettings.allowedAutorotateToLandscapeRight);
            Assert.IsFalse(PlayerSettings.allowedAutorotateToPortrait);
            Assert.GreaterOrEqual(MobileBuild.ReadCiBuildNumber(), 1);
        }
    }
}
#endif
