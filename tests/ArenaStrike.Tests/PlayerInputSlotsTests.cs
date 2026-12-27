using ArenaStrike.Core;
using ArenaStrike.Server;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    [TestFixture]
    public class PlayerInputSlotsTests
    {
        [Test]
        public void PlayerIdsBeyondConcurrentLimit_AreStoredAndCollectedInAscendingOrder()
        {
            var slots = new PlayerInputSlots();
            Assert.That(slots.TryAssign(41), Is.True);
            Assert.That(slots.TryAssign(17), Is.True);
            Assert.That(slots.TryAssign(103), Is.True);

            Assert.That(slots.TrySet(41, new InputCommand(1, 1, 0, false)), Is.True);
            Assert.That(slots.TrySet(103, new InputCommand(1, -1, 0, false)), Is.True);
            Assert.That(slots.TrySet(17, new InputCommand(1, 0, 1, false)), Is.True);

            var inputs = new InputCommand[GameConfig.MaxPlayers];
            var ids = new int[GameConfig.MaxPlayers];
            int count = slots.Collect(inputs, ids);

            Assert.That(count, Is.EqualTo(3));
            Assert.That(ids.Take(count), Is.EqualTo(new[] { 17, 41, 103 }));
            Assert.That(inputs[0].MoveX, Is.EqualTo(0));
            Assert.That(inputs[1].MoveX, Is.EqualTo(1));
            Assert.That(inputs[2].MoveX, Is.EqualTo(-1));
        }

        [Test]
        public void ReleasedPlayerSlot_CannotAcceptStaleInputAndCanBeReused()
        {
            var slots = new PlayerInputSlots();
            Assert.That(slots.TryAssign(500), Is.True);
            Assert.That(slots.TrySet(500, new InputCommand(1, 1, 0, false)), Is.True);

            slots.Release(500);

            Assert.That(slots.TrySet(500, new InputCommand(2, 1, 0, false)), Is.False);
            Assert.That(slots.TryAssign(900), Is.True);
            Assert.That(slots.TrySet(900, new InputCommand(3, -1, 0, false)), Is.True);

            var inputs = new InputCommand[GameConfig.MaxPlayers];
            var ids = new int[GameConfig.MaxPlayers];
            int count = slots.Collect(inputs, ids);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(ids[0], Is.EqualTo(900));
            Assert.That(inputs[0].MoveX, Is.EqualTo(-1));
        }

        [Test]
        public void ActiveSlotCapacity_IsBoundedByConcurrentPlayersNotLifetimeIds()
        {
            var slots = new PlayerInputSlots();
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
            {
                Assert.That(slots.TryAssign(1000 + i * 37), Is.True);
            }

            Assert.That(slots.TryAssign(999999), Is.False);

            slots.Release(1000);
            Assert.That(slots.TryAssign(999999), Is.True);
        }

        [Test]
        public void Collect_IncludesLargestPositivePlayerId()
        {
            var slots = new PlayerInputSlots();
            Assert.That(slots.TryAssign(int.MaxValue), Is.True);
            Assert.That(slots.TrySet(int.MaxValue, new InputCommand(7, 1, 0, false)), Is.True);

            var inputs = new InputCommand[GameConfig.MaxPlayers];
            var ids = new int[GameConfig.MaxPlayers];
            Assert.That(slots.Collect(inputs, ids), Is.EqualTo(1));
            Assert.That(ids[0], Is.EqualTo(int.MaxValue));
            Assert.That(inputs[0].Tick, Is.EqualTo(7));
        }

        [Test]
        public void RepeatedSetForPlayer_CollectsOnlyLatestInputOnce()
        {
            var slots = new PlayerInputSlots();
            Assert.That(slots.TryAssign(72), Is.True);
            Assert.That(slots.TrySet(72, new InputCommand(1, -1, 0, false)), Is.True);
            Assert.That(slots.TrySet(72, new InputCommand(2, 1, 0, false)), Is.True);

            var inputs = new InputCommand[GameConfig.MaxPlayers];
            var ids = new int[GameConfig.MaxPlayers];
            int count = slots.Collect(inputs, ids);

            Assert.That(count, Is.EqualTo(1));
            Assert.That(ids[0], Is.EqualTo(72));
            Assert.That(inputs[0].Tick, Is.EqualTo(2));
            Assert.That(inputs[0].MoveX, Is.EqualTo(1));
            Assert.That(slots.Collect(inputs, ids), Is.Zero);
        }
    }
}
