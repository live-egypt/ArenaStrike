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
    }
}
