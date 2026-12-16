using System;
using System.Text;
using Steamworks;

namespace RoomHop
{
    // Tells the other players in your session who have Room Hop where you hop, through Steam lobby
    // chat, the same way Emote Sync, Desk Swarm and Buddy Up talk (with its own tag). The game never
    // sends or reads lobby chat (its chat box goes through PurrNet), so players without the mod
    // never see these messages.
    internal sealed class HopChannel
    {
        private const string Tag = "OTRH1";
        private const string Hop = "HOP";

        private Callback<LobbyChatMsg_t> _chatMsg;
        private readonly byte[] _buffer = new byte[256];

        // The session you're in (Nil for none), kept up to date by the window.
        public CSteamID Lobby { get; set; } = CSteamID.Nil;

        // Someone here is hopping: who, and the session they're going to.
        public event Action<CSteamID, ulong> Hopped;

        public void Listen()
        {
            if (_chatMsg == null)
            {
                _chatMsg = Callback<LobbyChatMsg_t>.Create(OnChatMsg);
            }
        }

        // The mod is being taken out. Steam would go on calling this copy for as long as the game runs.
        public void Stop()
        {
            _chatMsg?.Dispose();
            _chatMsg = null;
        }

        // "I'm hopping to this session", to everyone in the session you're leaving.
        public static bool SendHop(CSteamID from, ulong target)
        {
            byte[] bytes = Encoding.ASCII.GetBytes($"{Tag} {Hop} {target}");
            return SteamMatchmaking.SendLobbyChatMsg(from, bytes, bytes.Length);
        }

        private void OnChatMsg(LobbyChatMsg_t msg)
        {
            if (Lobby == CSteamID.Nil || msg.m_ulSteamIDLobby != Lobby.m_SteamID)
            {
                return;
            }
            int length = SteamMatchmaking.GetLobbyChatEntry(Lobby, (int)msg.m_iChatID, out CSteamID sender,
                _buffer, _buffer.Length, out EChatEntryType _);
            // Steam echoes our own messages back to us.
            if (length <= 0 || sender == SteamUser.GetSteamID())
            {
                return;
            }
            string[] words = Encoding.ASCII.GetString(_buffer, 0, length).TrimEnd('\0').Split(' ');
            if (words.Length < 3 || words[0] != Tag || words[1] != Hop || !ulong.TryParse(words[2], out ulong target) || target == 0)
            {
                return;
            }
            try
            {
                Hopped?.Invoke(sender, target);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
        }
    }
}
