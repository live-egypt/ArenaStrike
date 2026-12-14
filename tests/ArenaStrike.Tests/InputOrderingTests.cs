using System;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Guarantees the invariant the server's tick input assembly relies on:
    /// applying the same set of (playerId, input) pairs in any array order
    /// produces byte-identical snapshots, so fixed-slot collection in
    /// GameHost.StepAndBroadcast is observationally equivalent to any other
    /// ordering. Mirrors the Dictionary-iteration elimination in GameHost.
    /// </summary>
    [TestFixture]
    public class InputOrderingTests
    {
        private static InputCommand[] BuildInputs(uint tick, int count)
        {
            var inputs = new InputCommand[count];
            for (int i = 0; i < count; i++)
            {
                inputs[i] = new InputCommand(
                    tick,
                    moveX: (i % 3) - 1,
                    moveY: ((i + 1) % 3) - 1,
                    fire: i % 2 == 0,
                    stance: i % 3,
                    lean: i % 2 == 0 ? 1 : -1,
                    sprint: i % 4 == 0,
                    reload: i % 5 == 0,
                    weapon: i % 2);
            }
            return inputs;
        }

        private static int[] BuildIds(int count)
        {
            int[] ids = new int[count];
            for (int i = 0; i < count; i++) ids[i] = i + 1;
            return ids;
        }

        private static void Advance(GameState state, int ticks)
        {
            var inputs = new InputCommand[GameConfig.MaxPlayers];
            var ids = new int[GameConfig.MaxPlayers];
            for (int t = 0; t < ticks; t++)
            {
                int count = 0;
                for (int pid = 1; pid <= GameConfig.MaxPlayers; pid++)
                {
                    if (state.FindPlayer(pid) < 0) continue;
                    inputs[count] = new InputCommand((uint)state.Tick, 0, 0, false);
                    ids[count] = pid;
                    count++;
                }
                Simulation.Step(state, inputs, ids, count);
            }
        }

        [Test]
        public void SameInputs_DifferentArrayOrder_ProduceIdenticalSnapshots()
        {
            var stateA = new GameState();
            Simulation.Reset(stateA);
            var stateB = new GameState();
            Simulation.Reset(stateB);

            int playerCount = 6;
            int[] ids = BuildIds(playerCount);
            for (int i = 0; i < playerCount; i++)
            {
                Assert.That(Simulation.TryAddPlayer(stateA, out _), Is.True);
                Assert.That(Simulation.TryAddPlayer(stateB, out _), Is.True);
            }

            Advance(stateA, 10);
            Advance(stateB, 10);
            Assert.That(stateA.Tick, Is.EqualTo(stateB.Tick));

            const uint tick = 100;
            var inputsA = BuildInputs(tick, playerCount);
            var inputsB = new InputCommand[playerCount];
            for (int i = 0; i < playerCount; i++) inputsB[i] = inputsA[playerCount - 1 - i];

            int[] idsA = ids;
            int[] idsB = new int[playerCount];
            for (int i = 0; i < playerCount; i++) idsB[i] = ids[playerCount - 1 - i];

            Simulation.Step(stateA, inputsA, idsA, playerCount);
            Simulation.Step(stateB, inputsB, idsB, playerCount);

            Assert.That(Wire.EncodeSnapshot(stateB), Is.EqualTo(Wire.EncodeSnapshot(stateA)));
            Assert.That(stateB.EventCount, Is.EqualTo(stateA.EventCount));
        }

        [Test]
        public void AscendingPlayerIdCollection_MatchesReferenceOrdering_OverManyTicks()
        {
            var stateA = new GameState();
            Simulation.Reset(stateA);
            var stateB = new GameState();
            Simulation.Reset(stateB);

            int playerCount = 8;
            int[] ids = BuildIds(playerCount);
            for (int i = 0; i < playerCount; i++)
            {
                Assert.That(Simulation.TryAddPlayer(stateA, out _), Is.True);
                Assert.That(Simulation.TryAddPlayer(stateB, out _), Is.True);
            }

            var inputs = new InputCommand[GameConfig.MaxPlayers];
            var inputsB = new InputCommand[GameConfig.MaxPlayers];
            var idsA = new int[GameConfig.MaxPlayers];
            var idsB = new int[GameConfig.MaxPlayers];
            for (int t = 0; t < 120; t++)
            {
                for (int i = 0; i < playerCount; i++)
                {
                    inputs[i] = new InputCommand((uint)t, (i % 3) - 1, ((i + 1) % 3) - 1, i % 2 == 0);
                }

                for (int i = 0; i < playerCount; i++)
                {
                    idsA[i] = ids[i];
                    idsB[playerCount - 1 - i] = ids[i];
                    inputsB[playerCount - 1 - i] = inputs[i];
                }

                Simulation.Step(stateA, inputs, idsA, playerCount);
                Simulation.Step(stateB, inputsB, idsB, playerCount);

                Assert.That(Wire.EncodeSnapshot(stateB), Is.EqualTo(Wire.EncodeSnapshot(stateA)));
                Assert.That(stateB.EventCount, Is.EqualTo(stateA.EventCount));
            }
        }

        [Test]
        public void FullMaxPlayers_InputBatch_RemainsDeterministicAcrossReversedOrder()
        {
            var stateA = new GameState();
            Simulation.Reset(stateA);
            var stateB = new GameState();
            Simulation.Reset(stateB);

            int[] ids = BuildIds(GameConfig.MaxPlayers);
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
            {
                Assert.That(Simulation.TryAddPlayer(stateA, out _), Is.True);
                Assert.That(Simulation.TryAddPlayer(stateB, out _), Is.True);
            }

            Advance(stateA, 5);
            Advance(stateB, 5);

            const uint tick = 50;
            var inputsA = BuildInputs(tick, GameConfig.MaxPlayers);
            var inputsB = new InputCommand[GameConfig.MaxPlayers];
            var idsB = new int[GameConfig.MaxPlayers];
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
            {
                inputsB[i] = inputsA[GameConfig.MaxPlayers - 1 - i];
                idsB[i] = ids[GameConfig.MaxPlayers - 1 - i];
            }

            Simulation.Step(stateA, inputsA, ids, GameConfig.MaxPlayers);
            Simulation.Step(stateB, inputsB, idsB, GameConfig.MaxPlayers);

            Assert.That(Wire.EncodeSnapshot(stateB), Is.EqualTo(Wire.EncodeSnapshot(stateA)));
            Assert.That(stateB.PlayerCount, Is.EqualTo(GameConfig.MaxPlayers));
        }
    }
}
