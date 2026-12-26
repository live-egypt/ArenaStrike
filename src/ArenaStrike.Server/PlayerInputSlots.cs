using ArenaStrike.Core;

namespace ArenaStrike.Server
{
    /// <summary>
    /// Maps unbounded, monotonic PlayerIds to a bounded set of active-player
    /// storage slots. Collection order is explicitly ascending PlayerId.
    /// This type is owned by GameHost's single simulation thread.
    /// </summary>
    public sealed class PlayerInputSlots
    {
        private readonly int[] _playerIds = new int[GameConfig.MaxPlayers];
        private readonly InputCommand[] _latestInputs = new InputCommand[GameConfig.MaxPlayers];
        private readonly bool[] _hasInput = new bool[GameConfig.MaxPlayers];

        public bool TryAssign(int playerId)
        {
            if (playerId <= 0) return false;
            if (FindSlot(playerId) >= 0) return true;

            for (int slot = 0; slot < _playerIds.Length; slot++)
            {
                if (_playerIds[slot] != 0) continue;
                _playerIds[slot] = playerId;
                return true;
            }
            return false;
        }

        public void Release(int playerId)
        {
            int slot = FindSlot(playerId);
            if (slot < 0) return;

            _playerIds[slot] = 0;
            _latestInputs[slot] = default;
            _hasInput[slot] = false;
        }

        public bool TrySet(int playerId, InputCommand input)
        {
            int slot = FindSlot(playerId);
            if (slot < 0) return false;

            _latestInputs[slot] = input;
            _hasInput[slot] = true;
            return true;
        }

        public int Collect(InputCommand[] inputs, int[] playerIds)
        {
            if (inputs == null) throw new ArgumentNullException(nameof(inputs));
            if (playerIds == null) throw new ArgumentNullException(nameof(playerIds));

            int capacity = Math.Min(inputs.Length, playerIds.Length);
            int count = 0;
            while (count < capacity)
            {
                int selectedSlot = -1;
                int selectedPlayerId = int.MaxValue;
                for (int slot = 0; slot < _playerIds.Length; slot++)
                {
                    int playerId = _playerIds[slot];
                    if (!_hasInput[slot] || playerId <= 0 || playerId >= selectedPlayerId) continue;
                    selectedSlot = slot;
                    selectedPlayerId = playerId;
                }

                if (selectedSlot < 0) break;
                inputs[count] = _latestInputs[selectedSlot];
                playerIds[count] = selectedPlayerId;
                _latestInputs[selectedSlot] = default;
                _hasInput[selectedSlot] = false;
                count++;
            }
            return count;
        }

        private int FindSlot(int playerId)
        {
            if (playerId <= 0) return -1;
            for (int slot = 0; slot < _playerIds.Length; slot++)
            {
                if (_playerIds[slot] == playerId) return slot;
            }
            return -1;
        }
    }
}
