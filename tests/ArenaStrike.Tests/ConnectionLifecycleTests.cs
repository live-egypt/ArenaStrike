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
        public void TryAssignPlayerId_DoesNotAllocateAfterDrainCloseBegins()
        {
            var connection = new Connection(null!, null!);
            connection.RequestDrainClose();
            bool allocationRan = false;

            Assert.That(connection.TryAssignPlayerId(() =>
            {
                allocationRan = true;
                return 42;
            }), Is.False);
            Assert.That(allocationRan, Is.False);
            Assert.That(connection.PlayerId, Is.Zero);
            connection.Complete();
        }

        [Test]
        public void TryAssignPlayerId_AllocatesAndAssignsWhileConnectionIsOpen()
        {
            var connection = new Connection(null!, null!);

            Assert.That(connection.TryAssignPlayerId(() => 42), Is.True);
            Assert.That(connection.PlayerId, Is.EqualTo(42));
            connection.Complete();
        }
    }
}
