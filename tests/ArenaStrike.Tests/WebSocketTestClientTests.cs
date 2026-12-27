using System.Text;
using NUnit.Framework;

namespace ArenaStrike.Tests
{
    [TestFixture]
    public class WebSocketTestClientTests
    {
        [Test]
        public void DecodeTextFragments_ReassemblesUtf8CodePointSplitAcrossFrames()
        {
            byte[] payload = Encoding.UTF8.GetBytes("A😀B");
            var fragments = new[]
            {
                payload.Take(3).ToArray(),
                payload.Skip(3).ToArray()
            };

            Assert.That(WebSocketTestClient.DecodeTextFragments(fragments), Is.EqualTo("A😀B"));
        }

        [Test]
        public void DecodeTextFragments_EnforcesMessageSizeLimit()
        {
            var fragments = new[]
            {
                new byte[600 * 1024],
                new byte[500 * 1024]
            };

            Assert.Throws<InvalidDataException>(() => WebSocketTestClient.DecodeTextFragments(fragments));
        }
    }
}
