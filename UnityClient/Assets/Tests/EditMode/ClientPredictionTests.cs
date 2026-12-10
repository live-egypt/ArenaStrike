#if UNITY_EDITOR && UNITY_INCLUDE_TESTS
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Client.Tests
{
    /// <summary>
    /// EditMode smoke test: the Unity client uses the exact same
    /// PredictionBuffer as the server tests. If this fails, the Core DLL
    /// in Assets/Plugins is stale - rebuild it (see Assets/Plugins/README.md).
    /// </summary>
    public class ClientPredictionTests
    {
        [Test]
        public void Prediction_Replay_MatchesDirectSimulation()
        {
            var server = new GameState();
            Simulation.Reset(server);
            Simulation.TryAddPlayer(server, out int p1);
            var idle = new InputCommand[0];
            var noIds = new int[0];
            for (int i = 0; i < 10; i++) Simulation.Step(server, idle, noIds, 0);

            var prediction = new PredictionBuffer();
            prediction.Reset(server);
            var inputs = new[]
            {
                new InputCommand(11, 1, 0, false),
                new InputCommand(12, 1, 0, false),
            };
            var ids = new[] { p1, p1 };
            prediction.Replay(inputs, ids, 2, p1);

            var direct = new GameState();
            direct.CopyFrom(server);
            var one = new InputCommand[1];
            var oneId = new[] { p1 };
            for (int i = 0; i < 2; i++)
            {
                one[0] = inputs[i];
                Simulation.Step(direct, one, oneId, 1);
            }
            int pIdx = prediction.Predicted.FindPlayer(p1);
            int dIdx = direct.FindPlayer(p1);
            Assert.AreEqual(direct.Players[dIdx].X, prediction.Predicted.Players[pIdx].X);
            Assert.AreEqual(direct.Players[dIdx].Y, prediction.Predicted.Players[pIdx].Y);
        }
    }
}
#endif
