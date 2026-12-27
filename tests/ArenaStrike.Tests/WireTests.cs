using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    [TestFixture]
    public class WireTests
    {
        [Test]
        public void Input_RoundTrip()
        {
            var original = new InputCommand(42, -1, 1, true);
            string json = Wire.EncodeInput(original);
            Assert.That(Wire.TryDecodeInput(json, out InputCommand decoded), Is.True);
            Assert.That(decoded.Tick, Is.EqualTo(42u));
            Assert.That(decoded.MoveX, Is.EqualTo(-1));
            Assert.That(decoded.MoveY, Is.EqualTo(1));
            Assert.That(decoded.Fire, Is.True);
        }

        [Test]
        public void Input_Malformed_IsRejected()
        {
            Assert.That(Wire.TryDecodeInput("not json", out _), Is.False);
            Assert.That(Wire.TryDecodeInput("{\"v\":2,\"type\":\"input\",\"t\":1,\"x\":0,\"y\":0,\"f\":0}", out _), Is.False);
            Assert.That(Wire.TryDecodeInput("{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":5,\"y\":0,\"f\":0}", out _), Is.False);
            Assert.That(Wire.TryDecodeInput("{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":0,\"y\":0,\"f\":2}", out _), Is.False);
            Assert.That(Wire.TryDecodeInput("{\"v\":1,\"type\":\"snap\",\"t\":1,\"x\":0,\"y\":0,\"f\":0}", out _), Is.False);
        }

        [Test]
        public void Hello_RoundTrip_AndBadNamesRejected()
        {
            string json = Wire.EncodeHello("Player_1");
            Assert.That(Wire.TryDecodeHello(json, out string name), Is.True);
            Assert.That(name, Is.EqualTo("Player_1"));
            Assert.That(Wire.TryDecodeHello("{\"v\":1,\"type\":\"hello\",\"name\":\"bad name!\"}", out _), Is.False);
            Assert.That(Wire.TryDecodeHello("{\"v\":1,\"type\":\"hello\",\"name\":\"\"}", out _), Is.False);
        }

        [Test]
        public void Hello_AcceptsJsonWhitespace()
        {
            const string json = "{ \n  \"v\" : 1, \n  \"type\" : \"hello\", \n  \"name\" : \"SmokeTest\" \n}";
            Assert.That(Wire.TryGetMessageType(json, out string type), Is.True);
            Assert.That(type, Is.EqualTo("hello"));
            Assert.That(Wire.TryDecodeHello(json, out string name), Is.True);
            Assert.That(name, Is.EqualTo("SmokeTest"));
        }

        [Test]
        public void Input_AcceptsJsonWhitespace()
        {
            const string json = "{ \"v\" : 1, \"type\" : \"input\", \"t\" : 42, \"x\" : -1, \"y\" : 1, \"f\" : 1 }";
            Assert.That(Wire.TryDecodeInput(json, out InputCommand decoded), Is.True);
            Assert.That(decoded.Tick, Is.EqualTo(42u));
            Assert.That(decoded.MoveX, Is.EqualTo(-1));
            Assert.That(decoded.MoveY, Is.EqualTo(1));
            Assert.That(decoded.Fire, Is.True);
        }

        [Test]
        public void Snapshot_RoundTrip_PreservesState()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out int p1);
            Simulation.TryAddPlayer(state, out int p2);
            var inputs = new[] { new InputCommand(1, 1, 0, true), new InputCommand(1, 0, 1, false) };
            var ids = new[] { p1, p2 };
            for (int i = 0; i < 5; i++) Simulation.Step(state, inputs, ids, 2);

            string json = Wire.EncodeSnapshot(state);
            var decoded = new GameState();
            Assert.That(Wire.TryDecodeSnapshot(json, decoded), Is.True);
            Assert.That(decoded.Tick, Is.EqualTo(state.Tick));
            Assert.That(decoded.PlayerCount, Is.EqualTo(state.PlayerCount));
            Assert.That(decoded.ProjectileCount, Is.EqualTo(state.ProjectileCount));
            for (int i = 0; i < state.PlayerCount; i++)
            {
                Assert.That(decoded.Players[i].Id, Is.EqualTo(state.Players[i].Id));
                Assert.That(decoded.Players[i].X, Is.EqualTo(state.Players[i].X));
                Assert.That(decoded.Players[i].Y, Is.EqualTo(state.Players[i].Y));
                Assert.That(decoded.Players[i].Health, Is.EqualTo(state.Players[i].Health));
            }
        }

        [Test]
        public void Snapshot_AcceptsJsonWhitespaceAroundArraysAndObjectProperties()
        {
            var source = new GameState();
            Simulation.Reset(source);
            Simulation.TryAddPlayer(source, out _);

            string json = Wire.EncodeSnapshot(source)
                .Replace("\"p\":[", "\"p\" : [ \n")
                .Replace("],\"j\":[", " ] , \"j\" : [ \n")
                .Replace("],\"e\":[", " ] , \"e\" : [ \n");

            Assert.That(json, Does.Contain("\"p\" : ["));
            Assert.That(json, Does.Contain("\"j\" : ["));
            Assert.That(json, Does.Contain("\"e\" : ["));

            var decoded = new GameState();
            Assert.That(Wire.TryDecodeSnapshot(json, decoded), Is.True);
            Assert.That(decoded.Tick, Is.EqualTo(source.Tick));
            Assert.That(decoded.PlayerCount, Is.EqualTo(source.PlayerCount));
            Assert.That(decoded.Players[0].Id, Is.EqualTo(source.Players[0].Id));
        }

        [Test]
        public void TryGetMessageType_DecodesEscapedJsonQuote()
        {
            const string json = "{\"type\":\"he\\\"llo\"}";
            Assert.That(Wire.TryGetMessageType(json, out string type), Is.True);
            Assert.That(type, Is.EqualTo("he\"llo"));
        }

        [Test]
        public void Hello_DecodesUnicodeEscapeBeforeNameValidation()
        {
            const string json = "{\"v\":1,\"type\":\"hello\",\"name\":\"\\u0050layer_1\"}";
            Assert.That(Wire.TryDecodeHello(json, out string name), Is.True);
            Assert.That(name, Is.EqualTo("Player_1"));
        }

        [Test]
        public void Snapshot_Malformed_IsRejected_WithoutCorruptingState()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out _);
            uint before = state.Tick;
            Assert.That(Wire.TryDecodeSnapshot("garbage", state), Is.False);
            Assert.That(state.Tick, Is.EqualTo(before));
        }

        [Test]
        public void Welcome_RoundTrip()
        {
            string json = Wire.EncodeWelcome(7, 99);
            Assert.That(Wire.TryDecodeWelcome(json, out int id, out uint tick), Is.True);
            Assert.That(id, Is.EqualTo(7));
            Assert.That(tick, Is.EqualTo(99u));
        }

        [Test]
        public void TryFindInt_RejectsInt32Overflow()
        {
            string overflowJson = "{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":2147483648,\"y\":0,\"f\":0}";
            Assert.That(Wire.TryDecodeInput(overflowJson, out _), Is.False);
            string longOverflowJson = "{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":999999999999999999999999999999999999999999999999999999999999,\"y\":0,\"f\":0}";
            Assert.That(Wire.TryDecodeInput(longOverflowJson, out _), Is.False);
        }

        [Test]
        public void Ping_And_Welcome_RejectWrongProtocolVersion()
        {
            Assert.That(Wire.TryDecodePing("{\"v\":2,\"type\":\"ping\",\"t\":10}", out _), Is.False);
            Assert.That(Wire.TryDecodeWelcome("{\"v\":2,\"type\":\"welcome\",\"id\":1,\"t\":10}", out _, out _), Is.False);
            Assert.That(Wire.TryDecodeWelcome("{\"v\":1,\"type\":\"welcome\",\"id\":0,\"t\":10}", out _, out _), Is.False);
        }

        [Test]
        public void Snapshot_WorstCaseLoad_StaysUnderWireLimit_AndRoundTrips()
        {
            var state = new GameState();
            Simulation.Reset(state);
            state.Tick = 9999;
            state.PlayerCount = GameConfig.MaxPlayers;
            for (int i = 0; i < GameConfig.MaxPlayers; i++)
            {
                state.Players[i] = new PlayerState
                {
                    Id = i + 1,
                    X = 100 + i * 200,
                    Y = 200 + i * 100,
                    Health = GameConfig.PlayerMaxHealth,
                    Alive = true,
                    Kills = i,
                    Deaths = i % 3,
                    Stance = i % 3,
                    Lean = (i % 3) - 1,
                    Ammo = GameConfig.MagazineSize,
                    Weapon = i % 2,
                };
            }
            state.ProjectileCount = GameConfig.MaxProjectiles;
            for (int i = 0; i < GameConfig.MaxProjectiles; i++)
            {
                state.Projectiles[i] = new ProjectileState
                {
                    Id = i + 1,
                    OwnerId = (i % GameConfig.MaxPlayers) + 1,
                    X = 500 + i * 20,
                    Y = 500 + i * 15,
                    VelX = 50,
                    VelY = 0,
                    LifeTicks = 100,
                };
            }
            state.EventCount = GameConfig.MaxEventsPerTick;
            for (int i = 0; i < GameConfig.MaxEventsPerTick; i++)
            {
                state.Events[i] = new GameEvent(GameEvent.Kill, i + 1, (i + 1) % GameConfig.MaxPlayers + 1, 9999);
            }

            string json = Wire.EncodeSnapshot(state);
            int byteCount = System.Text.Encoding.UTF8.GetByteCount(json);
            Assert.That(byteCount, Is.LessThan(GameConfig.MaxSnapshotMessageBytes));

            var decoded = new GameState();
            Assert.That(Wire.TryDecodeSnapshot(json, decoded), Is.True);
            Assert.That(decoded.PlayerCount, Is.EqualTo(GameConfig.MaxPlayers));
            Assert.That(decoded.ProjectileCount, Is.EqualTo(GameConfig.MaxProjectiles));
            Assert.That(decoded.EventCount, Is.EqualTo(GameConfig.MaxEventsPerTick));
        }

        [Test]
        public void EncodeHello_SpecialCharacters_AreEscapedToJsonSafe()
        {
            string json = Wire.EncodeHello("a\"b\\c");
            Assert.That(json, Is.EqualTo("{\"v\":1,\"type\":\"hello\",\"name\":\"a\\\"b\\\\c\"}"));
        }

        [Test]
        public void EncodeHello_ControlCharacters_AreUnicodeEscaped()
        {
            string json = Wire.EncodeHello("a\nb\tc");
            Assert.That(json, Does.Not.Contain("\n"));
            Assert.That(json, Does.Not.Contain("\t"));
            Assert.That(json, Is.EqualTo("{\"v\":1,\"type\":\"hello\",\"name\":\"a\\nb\\tc\"}"));
        }

        [Test]
        public void EncodeError_SpecialCharacters_AreEscapedToJsonSafe()
        {
            string json = Wire.EncodeError("quote\" backslash\\ end");
            Assert.That(json, Is.EqualTo("{\"v\":1,\"type\":\"error\",\"msg\":\"quote\\\" backslash\\\\ end\"}"));
        }

        [Test]
        public void EncodeError_NullMessage_ProducesEmptyJsonString()
        {
            string json = Wire.EncodeError(null);
            Assert.That(json, Is.EqualTo("{\"v\":1,\"type\":\"error\",\"msg\":\"\"}"));
        }

        [Test]
        public void EscapeJsonString_PlainName_IsUnchanged()
        {
            Assert.That(Wire.EscapeJsonString("Player_1-OK"), Is.EqualTo("Player_1-OK"));
        }

        [Test]
        public void Encode_UsesInvariantCultureForNumbers()
        {
            var previous = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                var culture = (System.Globalization.CultureInfo)System.Globalization.CultureInfo.InvariantCulture.Clone();
                culture.NumberFormat.NegativeSign = "~";
                System.Threading.Thread.CurrentThread.CurrentCulture = culture;

                string inputJson = Wire.EncodeInput(new InputCommand(7, -1, 0, false));
                Assert.That(inputJson, Does.Contain("\"x\":-1"));
                Assert.That(inputJson, Does.Not.Contain("~"));

                var state = new GameState();
                Simulation.Reset(state);
                Simulation.TryAddPlayer(state, out int sid);
                int sIdx = state.FindPlayer(sid);
                state.Players[sIdx].X = -5;
                state.Players[sIdx].Y = -7;
                string snapshotJson = Wire.EncodeSnapshot(state);
                Assert.That(snapshotJson, Does.Contain("\"x\":-5"));
                Assert.That(snapshotJson, Does.Contain("\"y\":-7"));
                Assert.That(snapshotJson, Does.Not.Contain("~"));
            }
            finally
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = previous;
            }
        }
    }
}
