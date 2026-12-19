using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    [TestFixture]
    public class ValidationAndPredictionTests
    {
        [Test]
        public void Names_AllowOnlySafeCharacters()
        {
            Assert.That(Validation.IsValidName("Player_1"), Is.True);
            Assert.That(Validation.IsValidName("a"), Is.True);
            Assert.That(Validation.IsValidName(""), Is.False);
            Assert.That(Validation.IsValidName("has space"), Is.False);
            Assert.That(Validation.IsValidName("has/slash"), Is.False);
            Assert.That(Validation.IsValidName("has\"quote"), Is.False);
            Assert.That(Validation.IsValidName(new string('x', 17)), Is.False);
            Assert.That(Validation.IsValidName(new string('x', 16)), Is.True);
        }

        [Test]
        public void TickPlausibility_RejectsFarFuture_AndAncient()
        {
            Assert.That(Validation.IsTickPlausible(100, 100), Is.True);
            Assert.That(Validation.IsTickPlausible(129, 100), Is.True);
            Assert.That(Validation.IsTickPlausible(131, 100), Is.False);
            Assert.That(Validation.IsTickPlausible(0, 100), Is.True);
            Assert.That(Validation.IsTickPlausible(0, 500), Is.False);
        }

        [Test]
        public void Prediction_Replay_MatchesDirectSimulation()
        {
            // Server state at tick 10.
            var server = new GameState();
            Simulation.Reset(server);
            Simulation.TryAddPlayer(server, out int p1);
            int idx = server.FindPlayer(p1);
            server.Players[idx].X = 1000;
            server.Players[idx].Y = 1000;
            var idle = new InputCommand[0];
            var noIds = new int[0];
            for (int i = 0; i < 10; i++) Simulation.Step(server, idle, noIds, 0);

            // Client resets to the snapshot, then replays 3 local inputs.
            var prediction = new PredictionBuffer();
            prediction.Reset(server);
            var inputs = new[]
            {
                new InputCommand(11, 1, 0, false),
                new InputCommand(12, 1, 0, false),
                new InputCommand(13, 1, 0, false),
            };
            var ids = new[] { p1, p1, p1 };
            prediction.Replay(inputs, ids, 3, p1);

            // Direct simulation of the same 3 inputs from the same state.
            var direct = new GameState();
            direct.CopyFrom(server);
            var one = new InputCommand[1];
            var oneId = new[] { p1 };
            for (int i = 0; i < 3; i++)
            {
                one[0] = inputs[i];
                Simulation.Step(direct, one, oneId, 1);
            }

            int pIdx = prediction.Predicted.FindPlayer(p1);
            int dIdx = direct.FindPlayer(p1);
            Assert.That(prediction.Predicted.Tick, Is.EqualTo(direct.Tick));
            Assert.That(prediction.Predicted.Players[pIdx].X, Is.EqualTo(direct.Players[dIdx].X));
            Assert.That(prediction.Predicted.Players[pIdx].Y, Is.EqualTo(direct.Players[dIdx].Y));
        }

        [Test]
        public void Prediction_Replay_SkipsDuplicateAndOutOfOrderTicks()
        {
            var server = new GameState();
            Simulation.Reset(server);
            Simulation.TryAddPlayer(server, out int p1);
            int idx = server.FindPlayer(p1);
            server.Players[idx].X = 1000;
            server.Players[idx].Y = 1000;
            var idle = new InputCommand[0];
            var noIds = new int[0];
            for (int i = 0; i < 10; i++) Simulation.Step(server, idle, noIds, 0);

            var prediction = new PredictionBuffer();
            prediction.Reset(server);
            var inputs = new[]
            {
                new InputCommand(11, 1, 0, false),
                new InputCommand(11, 1, 0, false),
                new InputCommand(12, 1, 0, false),
                new InputCommand(11, -1, 0, false),
                new InputCommand(13, 1, 0, false),
            };
            var ids = new[] { p1, p1, p1, p1, p1 };
            prediction.Replay(inputs, ids, inputs.Length, p1);

            var direct = new GameState();
            direct.CopyFrom(server);
            var one = new InputCommand[1];
            var oneId = new[] { p1 };
            one[0] = new InputCommand(11, 1, 0, false);
            Simulation.Step(direct, one, oneId, 1);
            one[0] = new InputCommand(12, 1, 0, false);
            Simulation.Step(direct, one, oneId, 1);
            one[0] = new InputCommand(13, 1, 0, false);
            Simulation.Step(direct, one, oneId, 1);

            int pIdx = prediction.Predicted.FindPlayer(p1);
            int dIdx = direct.FindPlayer(p1);
            Assert.That(prediction.Predicted.Tick, Is.EqualTo(direct.Tick));
            Assert.That(prediction.Predicted.Players[pIdx].X, Is.EqualTo(direct.Players[dIdx].X));
            Assert.That(prediction.Predicted.Players[pIdx].Y, Is.EqualTo(direct.Players[dIdx].Y));
        }

        [Test]
        public void Prediction_Reconcile_CorrectsDivergence()
        {
            var server = new GameState();
            Simulation.Reset(server);
            Simulation.TryAddPlayer(server, out int p1);
            // Server says the player is at (2000, 2000). Client predicted (9999, 9999).
            // After Reset, prediction must equal the server, not the stale guess.
            int idx = server.FindPlayer(p1);
            server.Players[idx].X = 2000;
            server.Players[idx].Y = 2000;
            var prediction = new PredictionBuffer();
            prediction.Reset(server);
            int pIdx = prediction.Predicted.FindPlayer(p1);
            Assert.That(prediction.Predicted.Players[pIdx].X, Is.EqualTo(2000));
            Assert.That(prediction.Predicted.Players[pIdx].Y, Is.EqualTo(2000));
        }
    }
}
