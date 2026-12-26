using ArenaStrike.Server;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    [TestFixture]
    public class ConnectionLifecycleTests
    {
        [Test]
        public void TryRejectAndDrainClose_QueuesFinalFrameBeforeCompletingWriter()
        {
            var connection = new Connection(null!, null!);

            Assert.That(connection.TryRejectAndDrainClose("{\"v\":1,\"type\":\"error\",\"code\":\"full\"}"), Is.True);
            Assert.That(connection.DrainCloseRequested, Is.True);
            Assert.That(connection.CloseRequested, Is.False);
            Assert.That(connection.TrySend("late frame"), Is.False);
            connection.Complete();
        }

        [Test]
        public void TryAssignPlayerId_FailsAfterDrainCloseBegins()
        {
            var connection = new Connection(null!, null!);
            connection.RequestDrainClose();

            Assert.That(connection.TryAssignPlayerId(42), Is.False);
            Assert.That(connection.PlayerId, Is.Zero);
            connection.Complete();
        }
    }
}
