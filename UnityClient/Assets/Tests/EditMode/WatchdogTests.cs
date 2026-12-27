#if UNITY_EDITOR && UNITY_INCLUDE_TESTS
using ArenaStrike.Client;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Client.Tests
{
    public class WatchdogTests
    {
        [Test]
        public void Watchdog_DetectsPredictionDivergence_AndOutOfBounds()
        {
            var watchdog = new ClientWatchdog();
            watchdog.CheckPredictionError(new Vec2(100, 100), new Vec2(600, 100));
            Assert.AreEqual(1, watchdog.PredictionDivergenceCount);
            Assert.GreaterOrEqual(watchdog.AlertCount, 1);

            var badState = new GameState();
            badState.PlayerCount = 1;
            badState.Players[0] = new PlayerState { Id = 1, X = -50, Y = 500 };
            watchdog.ValidateStateBounds(badState);
            Assert.AreEqual("خروج عن الحدود للاعب #1", watchdog.LatestAlert);
        }

        [Test]
        public void Watchdog_StallAlertsOncePerEpisode_UntilSnapshotResumes()
        {
            var watchdog = new ClientWatchdog();
            watchdog.MarkSnapshotReceived(1f);

            watchdog.CheckFrameHealth(0.016f, 3f, true);
            Assert.AreEqual(1, watchdog.AlertCount, "First stall must alert");

            watchdog.CheckFrameHealth(0.016f, 4f, true);
            watchdog.CheckFrameHealth(0.016f, 5f, true);
            Assert.AreEqual(1, watchdog.AlertCount, "Ongoing stall must not re-alert every 1.5s");

            watchdog.MarkSnapshotReceived(5f);
            watchdog.CheckFrameHealth(0.016f, 7f, true);
            Assert.AreEqual(2, watchdog.AlertCount, "A new stall episode after resume must alert again");
        }
    }
}
#endif
