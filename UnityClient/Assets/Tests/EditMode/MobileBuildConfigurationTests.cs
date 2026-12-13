using ArenaStrike.Client.Editor;
using NUnit.Framework;
using UnityEditor;

namespace ArenaStrike.Client.Tests
{
    [TestFixture]
    public class MobileBuildConfigurationTests
    {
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
