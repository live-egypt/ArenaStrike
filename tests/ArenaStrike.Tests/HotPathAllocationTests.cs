using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Regression guards for the 30 Hz hot path. BotBrain.Decide runs once per
    /// bot per tick and Simulation.Step once per tick; both must stay
    /// allocation-free so the server GC never pauses mid-match. If this test
    /// fails, the change introduced a heap allocation (LINQ, boxing, string
    /// ops, or a cached-object escape) - fix the allocation, do not delete
    /// the guard.
    /// </summary>
    [TestFixture]
    public class HotPathAllocationTests
    {
        private static GameState CreateTwoPlayerState()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int firstId);
            Simulation.TryAddPlayer(state, out int secondId);
            int fIdx = state.FindPlayer(firstId);
            int eIdx = state.FindPlayer(secondId);
            state.Players[fIdx].X = 1000;
            state.Players[fIdx].Y = 1500;
            state.Players[eIdx].X = 2200;
            state.Players[eIdx].Y = 1500;
            return state;
        }

        [Test]
        public void BotBrain_Decide_IsAllocationFree()
        {
            GameState state = CreateTwoPlayerState();
            int botId = state.Players[0].Id;

            for (int i = 0; i < 64; i++)
            {
                BotBrain.Decide(state, botId);
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++)
            {
                BotBrain.Decide(state, botId);
            }
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(after - before, Is.EqualTo(0), "BotBrain.Decide must not allocate on the heap.");
        }

        [Test]
        public void BotBrain_Decide_IsAllocationFree_AcrossAllRolesAndStances()
        {
            for (int caseIndex = 0; caseIndex < 8; caseIndex++)
            {
                GameState state = CreateTwoPlayerState();
                int botId = state.Players[0].Id;
                int bIdx = state.FindPlayer(botId);
                state.Players[bIdx].FireCooldown = caseIndex % 3;
                state.Players[bIdx].Ammo = caseIndex % 2;
                state.Players[bIdx].Health = 100 - caseIndex * 10;
                if (caseIndex % 4 == 0)
                {
                    state.Projectiles[0] = new ProjectileState
                    {
                        Id = 1,
                        OwnerId = state.Players[1].Id,
                        X = state.Players[bIdx].X - 200,
                        Y = state.Players[bIdx].Y,
                        VelX = 50,
                        VelY = 0,
                        LifeTicks = 60,
                    };
                    state.ProjectileCount = 1;
                }

                for (int i = 0; i < 16; i++)
                {
                    BotBrain.Decide(state, botId);
                }

                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int i = 0; i < 256; i++)
                {
                    BotBrain.Decide(state, botId);
                }
                long after = GC.GetAllocatedBytesForCurrentThread();

                Assert.That(after - before, Is.EqualTo(0), $"Allocation detected in Decide for case {caseIndex}.");
            }
        }

        [Test]
        public void Simulation_Step_IsAllocationFree()
        {
            GameState state = CreateTwoPlayerState();
            for (int i = 0; i < 32; i++)
            {
                Simulation.Step(state, Array.Empty<InputCommand>(), Array.Empty<int>(), 0);
            }

            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 300; i++)
            {
                Simulation.Step(state, Array.Empty<InputCommand>(), Array.Empty<int>(), 0);
            }
            long after = GC.GetAllocatedBytesForCurrentThread();

            Assert.That(after - before, Is.EqualTo(0), "Simulation.Step must not allocate on the heap.");
        }
    }
}
