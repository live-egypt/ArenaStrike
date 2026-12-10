using ArenaStrike.Core;

namespace ArenaStrike.Server
{
    /// <summary>One input frame from one connection, to be applied on the next tick.</summary>
    public sealed class InputEnvelope
    {
        public InputEnvelope(int playerId, InputCommand input)
        {
            PlayerId = playerId;
            Input = input;
        }

        public int PlayerId { get; }
        public InputCommand Input { get; }
    }

    /// <summary>Join request, processed by the tick thread (not the socket thread).</summary>
    public sealed class JoinCommand
    {
        public JoinCommand(string name, Connection connection)
        {
            Name = name;
            Connection = connection;
        }

        public string Name { get; }
        public Connection Connection { get; }
    }

    /// <summary>Leave request, processed by the tick thread.</summary>
    public sealed class LeaveCommand
    {
        public LeaveCommand(int playerId)
        {
            PlayerId = playerId;
        }

        public int PlayerId { get; }
    }
}
