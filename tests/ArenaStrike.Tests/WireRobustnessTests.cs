using ArenaStrike.Core;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    /// <summary>
    /// Envelope robustness for the hand-written wire parser: the whole message
    /// must be exactly one JSON object. Key-scanning decoders must never accept
    /// leading/trailing garbage, a second object, or unbalanced braces/brackets.
    /// </summary>
    [TestFixture]
    public class WireRobustnessTests
    {
        private const string ValidInput = "{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":0,\"y\":0,\"f\":0}";

        [Test]
        public void Decode_RejectsLeadingTrailingGarbage_AndSecondObject()
        {
            Assert.That(Wire.TryDecodeInput("GARBAGE" + ValidInput, out _), Is.False);
            Assert.That(Wire.TryDecodeInput(ValidInput + "GARBAGE", out _), Is.False);
            Assert.That(Wire.TryDecodeInput(ValidInput + ValidInput, out _), Is.False);
        }

        [Test]
        public void Decode_AcceptsSurroundingWhitespaceOnly()
        {
            Assert.That(Wire.TryDecodeInput("  \n" + ValidInput + " \t\r\n", out InputCommand decoded), Is.True);
            Assert.That(decoded.Tick, Is.EqualTo(1u));
        }

        [Test]
        public void Decode_RejectsUnbalancedEnvelope()
        {
            const string unbalanced = "{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":0,\"y\":0,\"f\":0";
            Assert.That(Wire.TryDecodeInput(unbalanced, out _), Is.False);
            Assert.That(Wire.TryDecodeInput(ValidInput + "}", out _), Is.False);
            Assert.That(Wire.TryDecodeInput("{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":0,\"y\":0,\"f\":0,]", out _), Is.False);
        }

        [Test]
        public void TryGetMessageType_RejectsMalformedEnvelope()
        {
            Assert.That(Wire.TryGetMessageType("GARBAGE" + ValidInput, out _), Is.False);
            Assert.That(Wire.TryGetMessageType(ValidInput + "GARBAGE", out _), Is.False);
            Assert.That(Wire.TryGetMessageType(ValidInput, out string type), Is.True);
            Assert.That(type, Is.EqualTo("input"));
        }

        [Test]
        public void DecodeHello_Ping_Welcome_RejectTrailingGarbage()
        {
            Assert.That(Wire.TryDecodeHello("{\"v\":1,\"type\":\"hello\",\"name\":\"Aya\"}xyz", out _), Is.False);
            Assert.That(Wire.TryDecodePing("{\"v\":1,\"type\":\"ping\",\"t\":5} more", out _), Is.False);
            Assert.That(Wire.TryDecodeWelcome("{\"v\":1,\"type\":\"welcome\",\"id\":1,\"t\":5}{}", out _, out _), Is.False);
        }

        [Test]
        public void Decode_RejectsMismatchedNestedDelimiters()
        {
            const string malformed = "{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":0,\"y\":0,\"f\":0,\"extra\":[{]}}";
            Assert.That(Wire.TryDecodeInput(malformed, out _), Is.False);
            Assert.That(Wire.TryGetMessageType(malformed, out _), Is.False);
        }

        [Test]
        public void Decode_UsesOnlyRootProperties_AndRejectsDuplicateKeys()
        {
            const string shadowed = "{\"extra\":{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":0,\"y\":0,\"f\":0},\"v\":2,\"type\":\"error\"}";
            const string duplicate = "{\"v\":1,\"v\":2,\"type\":\"input\",\"t\":1,\"x\":0,\"y\":0,\"f\":0}";
            Assert.That(Wire.TryDecodeInput(shadowed, out _), Is.False);
            Assert.That(Wire.TryDecodeInput(duplicate, out _), Is.False);
        }

        [Test]
        public void Decode_RejectsMalformedUnknownProperties()
        {
            const string malformed = "{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":0,\"y\":0,\"f\":0,\"extra\":,}";
            Assert.That(Wire.TryDecodeInput(malformed, out _), Is.False);
        }

        [Test]
        public void Decode_AcceptsValidUnknownJsonNumbers()
        {
            string[] validNumbers = { "0", "-0", "12", "-12", "1.25", "-0.5", "1e3", "1E+3", "-1.25e-3" };
            foreach (string number in validNumbers)
            {
                string json = ValidInput.Substring(0, ValidInput.Length - 1) + ",\"extra\":" + number + "}";
                Assert.That(Wire.TryGetMessageType(json, out string type), Is.True, number);
                Assert.That(type, Is.EqualTo("input"), number);
                Assert.That(Wire.TryDecodeInput(json, out _), Is.True, number);
            }
        }

        [Test]
        public void Decode_RejectsMalformedUnknownJsonNumbers()
        {
            string[] malformedNumbers = { "01", "-01", "-", "+1", ".1", "1.", "1e", "1e+", "1e-", "1.2.3", "--1" };
            foreach (string number in malformedNumbers)
            {
                string json = ValidInput.Substring(0, ValidInput.Length - 1) + ",\"extra\":" + number + "}";
                Assert.That(Wire.TryGetMessageType(json, out _), Is.False, number);
                Assert.That(Wire.TryDecodeInput(json, out _), Is.False, number);
            }
        }

        [Test]
        public void Decode_DeepNesting_DoesNotThrow_AndValidFieldsStillDecode()
        {
            string deep = new string('[', 40) + new string(']', 40);
            string json = "{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":0,\"y\":0,\"f\":0,\"extra\":" + deep + "}";
            Assert.LessOrEqual(System.Text.Encoding.UTF8.GetByteCount(json), GameConfig.MaxInputMessageBytes);
            Assert.DoesNotThrow(() => Wire.TryDecodeInput(json, out _));
            Assert.That(Wire.TryDecodeInput(json, out InputCommand decoded), Is.True);
            Assert.That(decoded.Tick, Is.EqualTo(1u));
        }

        [Test]
        public void TryGetMessageType_DeepNesting_DoesNotThrow()
        {
            // TryGetMessageType has no byte cap, but nesting is bounded to
            // avoid unbounded parser work and stack growth.
            string deep = new string('[', 500) + new string(']', 500);
            string json = "{\"type\":\"input\",\"extra\":" + deep + "}";
            Assert.DoesNotThrow(() => Wire.TryGetMessageType(json, out _));
            Assert.That(Wire.TryGetMessageType(json, out _), Is.False);
        }

        [Test]
        public void DecodeSnapshot_RejectsTrailingGarbage_WithoutCorruptingState()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out _);
            string json = Wire.EncodeSnapshot(state);
            uint before = state.Tick;
            Assert.That(Wire.TryDecodeSnapshot(json + "GARBAGE", state), Is.False);
            Assert.That(state.Tick, Is.EqualTo(before));
            Assert.That(Wire.TryDecodeSnapshot(json, state), Is.True);
        }
        [Test]
        public void DecodeSnapshot_RejectsOutOfRangeFields_WithoutCorruptingState()
        {
            var state = new GameState();
            Simulation.Reset(state);
            Simulation.TryAddPlayer(state, out _);
            string valid = Wire.EncodeSnapshot(state);

            Assert.That(Wire.TryDecodeSnapshot(valid.Replace("\"h\":5", "\"h\":999"), new GameState()), Is.False, "health above max rejected");
            Assert.That(Wire.TryDecodeSnapshot(valid.Replace("\"h\":5", "\"h\":-1"), new GameState()), Is.False, "negative health rejected");
            Assert.That(Wire.TryDecodeSnapshot(valid.Replace("\"a\":1", "\"a\":7"), new GameState()), Is.False, "alive flag must be 0 or 1");
            Assert.That(Wire.TryDecodeSnapshot(valid.Replace("\"s\":0", "\"s\":3"), new GameState()), Is.False, "stance out of range rejected");
            Assert.That(Wire.TryDecodeSnapshot(valid.Replace("\"l\":0", "\"l\":5"), new GameState()), Is.False, "lean out of range rejected");
            Assert.That(Wire.TryDecodeSnapshot(valid.Replace("\"m\":12", "\"m\":99"), new GameState()), Is.False, "ammo out of range rejected");
            Assert.That(Wire.TryDecodeSnapshot(valid.Replace("\"w\":0", "\"w\":7"), new GameState()), Is.False, "weapon out of range rejected");
            Assert.That(Wire.TryDecodeSnapshot(valid.Replace("\"k\":0", "\"k\":-1"), new GameState()), Is.False, "negative kills rejected");
            Assert.That(Wire.TryDecodeSnapshot(valid.Replace("\"i\":1", "\"i\":0"), new GameState()), Is.False, "non-positive player id rejected");

            // A dead player (health 0, alive 0) is a valid state and must pass.
            string dead = valid.Replace("\"h\":5", "\"h\":0").Replace("\"a\":1", "\"a\":0");
            Assert.That(Wire.TryDecodeSnapshot(dead, new GameState()), Is.True);
        }

        [Test]
        public void DecodeSnapshot_AcceptsInclusiveArenaBounds()
        {
            const string validPlayer = "{\"v\":1,\"type\":\"snap\",\"t\":1,\"p\":[{\"i\":1,\"x\":3999,\"y\":2999,\"h\":5,\"a\":1,\"k\":0,\"d\":0}],\"j\":[],\"e\":[]}";
            Assert.That(Wire.TryDecodeSnapshot(validPlayer, new GameState()), Is.True);
            Assert.That(Wire.TryDecodeSnapshot(validPlayer.Replace("\"x\":3999", "\"x\":4000"), new GameState()), Is.True);
            Assert.That(Wire.TryDecodeSnapshot(validPlayer.Replace("\"x\":3999", "\"x\":4001"), new GameState()), Is.False);
            Assert.That(Wire.TryDecodeSnapshot(validPlayer.Replace("\"y\":2999", "\"y\":3000"), new GameState()), Is.True);
            Assert.That(Wire.TryDecodeSnapshot(validPlayer.Replace("\"y\":2999", "\"y\":3001"), new GameState()), Is.False);

            const string validProjectile = "{\"v\":1,\"type\":\"snap\",\"t\":1,\"p\":[],\"j\":[{\"i\":1,\"o\":1,\"x\":3999,\"y\":2999,\"vx\":0,\"vy\":0}],\"e\":[]}";
            Assert.That(Wire.TryDecodeSnapshot(validProjectile, new GameState()), Is.True);
            Assert.That(Wire.TryDecodeSnapshot(validProjectile.Replace("\"x\":3999", "\"x\":4000"), new GameState()), Is.True);
            Assert.That(Wire.TryDecodeSnapshot(validProjectile.Replace("\"x\":3999", "\"x\":4001"), new GameState()), Is.False);
            Assert.That(Wire.TryDecodeSnapshot(validProjectile.Replace("\"y\":2999", "\"y\":3000"), new GameState()), Is.True);
            Assert.That(Wire.TryDecodeSnapshot(validProjectile.Replace("\"y\":2999", "\"y\":3001"), new GameState()), Is.False);
        }

        [Test]
        public void DecodeSnapshot_RejectsInvalidProjectileAndEventFields()
        {
            const string projValid = "{\"v\":1,\"type\":\"snap\",\"t\":1,\"p\":[],\"j\":[{\"i\":1,\"o\":1,\"x\":100,\"y\":100,\"vx\":50,\"vy\":0}],\"e\":[]}";
            Assert.That(Wire.TryDecodeSnapshot(projValid, new GameState()), Is.True);
            Assert.That(Wire.TryDecodeSnapshot(projValid.Replace("\"vx\":50", "\"vx\":99999"), new GameState()), Is.False, "absurd velocity rejected");
            Assert.That(Wire.TryDecodeSnapshot(projValid.Replace("\"o\":1", "\"o\":0"), new GameState()), Is.False, "non-positive owner id rejected");
            Assert.That(Wire.TryDecodeSnapshot(projValid.Replace("\"x\":100", "\"x\":-5"), new GameState()), Is.False, "out-of-arena projectile rejected");

            const string eventValid = "{\"v\":1,\"type\":\"snap\",\"t\":1,\"p\":[],\"j\":[],\"e\":[{\"t\":1,\"p\":2,\"o\":1}]}";
            Assert.That(Wire.TryDecodeSnapshot(eventValid, new GameState()), Is.True);
            Assert.That(Wire.TryDecodeSnapshot(eventValid.Replace("\"t\":1", "\"t\":99"), new GameState()), Is.False, "unknown event type rejected");
            Assert.That(Wire.TryDecodeSnapshot(eventValid.Replace("\"p\":2", "\"p\":0"), new GameState()), Is.False, "non-positive event player id rejected");
        }

        [Test]
        public void DecodeInput_RejectsMalformedOrDuplicateOptionalFields()
        {
            const string valid = "{\"v\":1,\"type\":\"input\",\"t\":1,\"x\":0,\"y\":0,\"f\":0,\"s\":0,\"l\":0,\"sp\":0,\"r\":0,\"w\":0}";

            Assert.That(Wire.TryDecodeInput(valid.Replace("\"s\":0", "\"s\":99"), out _), Is.False,
                "out-of-range stance must be rejected");
            Assert.That(Wire.TryDecodeInput(valid.Replace("\"l\":0", "\"l\":2"), out _), Is.False,
                "out-of-range lean must be rejected");
            Assert.That(Wire.TryDecodeInput(valid.Replace("\"sp\":0", "\"sp\":2"), out _), Is.False,
                "sprint must be encoded as 0 or 1");
            Assert.That(Wire.TryDecodeInput(valid.Replace("\"r\":0", "\"r\":2"), out _), Is.False,
                "reload must be encoded as 0 or 1");
            Assert.That(Wire.TryDecodeInput(valid.Replace("\"w\":0", "\"w\":99"), out _), Is.False,
                "unknown weapon must be rejected");

            string duplicate = valid.Replace("\"f\":0", "\"f\":0,\"s\":0,\"s\":1");
            Assert.That(Wire.TryDecodeInput(duplicate, out _), Is.False,
                "duplicate optional protocol fields must be rejected");
        }

        [Test]
        public void DecodeSnapshot_RejectsMalformedOrDuplicateOptionalPlayerFields()
        {
            var source = new GameState();
            Simulation.Reset(source);
            Simulation.TryAddPlayer(source, out _);
            string valid = Wire.EncodeSnapshot(source);

            Assert.That(Wire.TryDecodeSnapshot(valid.Replace("\"s\":0", "\"s\":99"), new GameState()), Is.False,
                "out-of-range snapshot stance must be rejected");
            Assert.That(Wire.TryDecodeSnapshot(valid.Replace("\"l\":0", "\"l\":2"), new GameState()), Is.False,
                "out-of-range snapshot lean must be rejected");
            Assert.That(Wire.TryDecodeSnapshot(valid.Replace("\"m\":12", "\"m\":\"invalid\""), new GameState()), Is.False,
                "malformed optional ammo must be rejected");

            string duplicate = valid.Replace("\"s\":0", "\"s\":0,\"s\":1");
            Assert.That(Wire.TryDecodeSnapshot(duplicate, new GameState()), Is.False,
                "duplicate optional snapshot fields must be rejected");
        }

        [Test]
        public void DecodeTickFields_AcceptsFullUInt32RangeAndRejectsOverflow()
        {
            const string inputPrefix = "{\"v\":1,\"type\":\"input\",\"t\":";
            const string inputSuffix = ",\"x\":0,\"y\":0,\"f\":0}";
            string inputAtInt32Boundary = inputPrefix + "2147483648" + inputSuffix;
            Assert.That(Wire.TryDecodeInput(inputAtInt32Boundary, out InputCommand input), Is.True);
            Assert.That(input.Tick, Is.EqualTo(2147483648u));

            string inputAtUInt32Max = inputPrefix + "4294967295" + inputSuffix;
            Assert.That(Wire.TryDecodeInput(inputAtUInt32Max, out input), Is.True);
            Assert.That(input.Tick, Is.EqualTo(uint.MaxValue));
            Assert.That(Wire.TryDecodeInput(inputPrefix + "4294967296" + inputSuffix, out _), Is.False);

            Assert.That(Wire.TryDecodePing("{\"v\":1,\"type\":\"ping\",\"t\":4294967295}", out uint pingTick), Is.True);
            Assert.That(pingTick, Is.EqualTo(uint.MaxValue));
            Assert.That(Wire.TryDecodeWelcome("{\"v\":1,\"type\":\"welcome\",\"id\":1,\"t\":4294967295}", out _, out uint welcomeTick), Is.True);
            Assert.That(welcomeTick, Is.EqualTo(uint.MaxValue));

            var source = new GameState();
            Simulation.Reset(source);
            source.Tick = uint.MaxValue;
            Assert.That(Wire.TryDecodeSnapshot(Wire.EncodeSnapshot(source), new GameState()), Is.True);
        }
    }
}
