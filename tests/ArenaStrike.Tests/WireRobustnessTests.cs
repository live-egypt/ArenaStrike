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
            // TryGetMessageType has no byte cap; deep nesting must be handled
            // iteratively without stack overflow.
            string deep = new string('[', 500) + new string(']', 500);
            string json = "{\"type\":\"input\",\"extra\":" + deep + "}";
            Assert.DoesNotThrow(() => Wire.TryGetMessageType(json, out _));
            Assert.That(Wire.TryGetMessageType(json, out string type), Is.True);
            Assert.That(type, Is.EqualTo("input"));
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
    }
}
