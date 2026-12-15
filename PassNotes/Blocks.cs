using System;
using System.Collections.Generic;

namespace PassNotes
{
    internal sealed class BlockedPlayer
    {
        public ulong Id;
        // Their name as it showed when you blocked them, for the list of blocked players once
        // they've left (TextMeshPro rich text, every tag closed).
        public string Name = "";
        // When you blocked them (UTC).
        public DateTime Since;
    }

    // The players whose notes you never want. Unlike the notes, this is kept between sessions
    // (BlockFile writes it to BepInEx\config\PassNotes.json). No Unity in here, so it can be
    // checked outside the game.
    internal sealed class Blocks
    {
        private readonly List<BlockedPlayer> _list = new List<BlockedPlayer>();
        private readonly HashSet<ulong> _ids = new HashSet<ulong>();

        // Someone was blocked or unblocked (not raised by Load).
        public event Action Changed;

        // Oldest first.
        public IReadOnlyList<BlockedPlayer> All => _list;

        public int Count => _list.Count;

        public bool Has(ulong player) => _ids.Contains(player);

        public void Add(ulong player, string name)
        {
            if (player == 0 || !_ids.Add(player))
            {
                return;
            }
            _list.Add(new BlockedPlayer { Id = player, Name = name ?? "", Since = DateTime.UtcNow });
            Changed?.Invoke();
        }

        public bool Remove(ulong player)
        {
            if (!_ids.Remove(player))
            {
                return false;
            }
            _list.RemoveAll(b => b.Id == player);
            Changed?.Invoke();
            return true;
        }

        // The saved list, read at start.
        public void Load(IEnumerable<BlockedPlayer> saved)
        {
            foreach (BlockedPlayer b in saved)
            {
                if (b != null && b.Id != 0 && _ids.Add(b.Id))
                {
                    b.Name = b.Name ?? "";
                    _list.Add(b);
                }
            }
        }
    }
}
