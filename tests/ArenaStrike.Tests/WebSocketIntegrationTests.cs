using System.Net.WebSockets;
using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Live wire-protocol integration test: starts the real ArenaStrike.Server
    /// process, connects one real WebSocket client to /ws, performs the
    /// hello -> welcome -> input -> snapshot flow, and asserts core snapshot
    /// fields (tick, player identity, health, alive, movement).
    /// </summary>
    [TestFixture]
    [NonParallelizable]
    public class WebSocketIntegrationTests
    {
        [OneTimeSetUp]
        public void StartServer() => ServerTestHost.Start();

        [OneTimeTearDown]
        public void StopServer() => ServerTestHost.Stop();

        [Test]
        public async Task Hello_Input_Snapshot_Flow()
        {
            using ClientWebSocket ws = await WebSocketTestClient.ConnectAsync();

            await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeHello("IntegrationBot"));
            string welcomeJson = await WebSocketTestClient.ReceiveUntilTypeAsync(ws, "welcome", TimeSpan.FromSeconds(10));
            Assert.That(Wire.TryDecodeWelcome(welcomeJson, out int playerId, out uint welcomeTick), Is.True,
                $"Welcome did not decode: {welcomeJson}");
            Assert.That(playerId, Is.GreaterThan(0));

            uint lastTick = welcomeTick;
            uint inputTick = 0;
            int initialX = 0, initialY = 0;
            int finalX = 0, finalY = 0;
            bool haveInitial = false;
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(5);
            uint moveTargetTick = uint.MaxValue;

            while (DateTime.UtcNow < deadline)
            {
                string json = await WebSocketTestClient.ReceiveTextAsync(ws, deadline - DateTime.UtcNow);
                if (!Wire.TryGetMessageType(json, out string type) || type != "snap") continue;
                var state = new GameState();
                Assert.That(Wire.TryDecodeSnapshot(json, state), Is.True, $"Snapshot did not decode: {json}");

                Assert.That(state.Tick, Is.GreaterThan(lastTick), "Snapshot tick must strictly increase.");
                lastTick = state.Tick;

                int idx = state.FindPlayer(playerId);
                Assert.That(idx, Is.GreaterThanOrEqualTo(0), $"Own player {playerId} missing from snapshot.");

                PlayerState me = state.Players[idx];
                if (!haveInitial)
                {
                    Assert.That(me.Health, Is.EqualTo(GameConfig.PlayerMaxHealth), "New player must spawn at full health.");
                    Assert.That(me.Alive, Is.True, "New player must spawn alive.");
                    initialX = me.X;
                    initialY = me.Y;
                    haveInitial = true;
                    inputTick = state.Tick + 1;
                    moveTargetTick = state.Tick + GameConfig.TickRate;
                }
                finalX = me.X;
                finalY = me.Y;

                if (state.Tick < moveTargetTick)
                {
                    int moveX = initialX <= GameConfig.ArenaWidthCm / 2 ? 1 : -1;
                    int moveY = initialY <= GameConfig.ArenaHeightCm / 2 ? 1 : -1;
                    var input = new InputCommand(inputTick, moveX, moveY, false, 0, 0, false, false, 0);
                    inputTick++;
                    await WebSocketTestClient.SendTextAsync(ws, Wire.EncodeInput(input));
                }
                else
                {
                    break;
                }
            }

            Assert.That(haveInitial, Is.True, "No snapshot received after welcome.");
            Assert.That(lastTick, Is.GreaterThanOrEqualTo(moveTargetTick), "Did not receive snapshots for a full second of movement.");

            double displacement = Math.Sqrt(
                Math.Pow(finalX - initialX, 2) + Math.Pow(finalY - initialY, 2));
            Assert.That(displacement, Is.GreaterThanOrEqualTo(100.0),
                $"Player did not move in response to input: ({initialX},{initialY}) -> ({finalX},{finalY}).");

            await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "done", CancellationToken.None);
        }
    }
}
