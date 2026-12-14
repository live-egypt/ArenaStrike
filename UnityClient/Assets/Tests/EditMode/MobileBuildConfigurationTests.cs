using ArenaStrike.Client.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace ArenaStrike.Client.Tests
{
    [TestFixture]
    public class MobileBuildConfigurationTests
    {
        [Test]
        public void ProductIdentity_UsesStableDisplayNameAndPackageIds()
        {
            MobileBuild.ConfigureProductIdentity();

            Assert.That(PlayerSettings.productName, Is.EqualTo(AppIdentityInitializer.DisplayName));
            Assert.That(
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android),
                Is.EqualTo(MobileBuild.PackageId));
            Assert.That(
                PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS),
                Is.EqualTo(MobileBuild.PackageId));
        }

        [Test]
        public void IconAssets_ArePersistedAndImported()
        {
            AppIdentityInitializer.Apply();

            Assert.That(
                AssetDatabase.LoadAssetAtPath<Texture2D>(AppIdentityInitializer.IconPath),
                Is.Not.Null,
                "The legacy Android and iOS app icon must be generated as a persistent project asset.");
            Assert.That(
                AssetDatabase.LoadAssetAtPath<Texture2D>(AppIdentityInitializer.ForegroundPath),
                Is.Not.Null,
                "The Android adaptive foreground must be generated as a project asset.");
            Assert.That(
                AssetDatabase.LoadAssetAtPath<Texture2D>(AppIdentityInitializer.BackgroundPath),
                Is.Not.Null,
                "The Android adaptive background must be generated as a project asset.");
        }

        [Test]
        public void AndroidConfiguration_UsesExactlyOneGameActivityEntryPoint()
        {
            MobileBuild.ConfigureAndroidEntryPoint();

            Assert.That(
                PlayerSettings.Android.applicationEntry,
                Is.EqualTo(AndroidApplicationEntry.GameActivity),
                "Android release builds must have one explicit Unity GameActivity launcher entry point.");
        }
    }
}