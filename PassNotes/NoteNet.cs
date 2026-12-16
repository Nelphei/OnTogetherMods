using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using Steamworks;
using UnityEngine;

namespace PassNotes
{
    // How Pass Notes talks over Steam.
    //
    // Steam lobby chat, to everyone in the session with the mod: only "I have Pass Notes" (HELLO /
    // HERE). The game never sends or reads lobby chat (its chat box goes through PurrNet), so players
    // without the mod never see these, the same as Emote Sync, Desk Swarm, Buddy Up, Card Table and
    // Room Hop (each with its own tag).
    //
    // Steam's player-to-player messages (ISteamNetworkingMessages), to one player: the notes. They
    // never go through the game's chat, its host or the other players. This is Steam's newer
    // messaging: Valve relays it through its own network by default, so the two players don't learn
    // each other's IP address, and it's the one Valve lists encryption for. Nothing in the game or
    // in PurrNet's Steam transport uses it (that uses ISteamNetworkingSockets), so only this mod
    // answers when someone asks to open a line, and it only says yes to players in your session.
    // (Card Table uses the older SteamNetworking P2P calls, where the game says yes to anyone.)
    internal sealed class NoteNet : INoteNet
    {
        // Any number works as long as both ends use it; other mods on this API would pick their own.
        private const int Channel = 4208;
        private const int MaxMessagesPerFrame = 32;
        private const int SendFlags = Constants.k_nSteamNetworkingSend_Reliable |
                                      Constants.k_nSteamNetworkingSend_AutoRestartBrokenSession;

        private Callback<LobbyChatMsg_t> _chatMsg;
        private Callback<LobbyChatUpdate_t> _chatUpdate;
        private Callback<SteamNetworkingMessagesSessionRequest_t> _sessionRequest;
        private Callback<SteamNetworkingMessagesSessionFailed_t> _sessionFailed;
        private readonly byte[] _chatBuffer = new byte[256];
        private readonly byte[] _packet = new byte[Wire.MaxPacketBytes];
        private readonly IntPtr[] _messages = new IntPtr[MaxMessagesPerFrame];
        // Players a line was opened with, so it can be closed when you leave.
        private readonly HashSet<ulong> _lines = new HashSet<ulong>();
        private float _nextPoll;
        private CSteamID _lobby = CSteamID.Nil;
        private ulong _me;

        // Lobby chat from another player: who, HELLO or HERE, and who they take notes from.
        public event Action<ulong, string, NotesFrom> Broadcasted;

        // A packet another player sent to you alone: who, the bytes, how many.
        public event Action<ulong, byte[], int> Direct;

        public event Action<ulong> MemberLeft;

        // Steam couldn't open or keep a line to this player.
        public event Action<ulong> Unreachable;

        // You joined or left a session.
        public event Action LobbyChanged;

        private static bool DebugLog => Plugin.Settings.DebugLog.Value;

        public ulong Me
        {
            get
            {
                if (_me == 0 && Game.SteamReady)
                {
                    _me = SteamUser.GetSteamID().m_SteamID;
                }
                return _me;
            }
        }

        public bool InLobby => _lobby != CSteamID.Nil;

        public CSteamID Lobby => _lobby;

        // Every frame.
        public void Update()
        {
            Poll();
            if (InLobby)
            {
                ReadMessages();
            }
        }

        public bool IsMember(ulong player)
        {
            if (!InLobby)
            {
                return false;
            }
            int count = SteamMatchmaking.GetNumLobbyMembers(_lobby);
            for (int i = 0; i < count; i++)
            {
                if (SteamMatchmaking.GetLobbyMemberByIndex(_lobby, i).m_SteamID == player)
                {
                    return true;
                }
            }
            return false;
        }

        // Everyone in the session but you, for the log.
        public int OthersHere => InLobby ? Math.Max(0, SteamMatchmaking.GetNumLobbyMembers(_lobby) - 1) : 0;

        public void Broadcast(string line)
        {
            if (!InLobby)
            {
                return;
            }
            byte[] bytes = Encoding.ASCII.GetBytes(line);
            if (!SteamMatchmaking.SendLobbyChatMsg(_lobby, bytes, bytes.Length))
            {
                Plugin.Log.LogWarning($"Steam didn't send \"{line}\" to the session.");
            }
            else if (DebugLog)
            {
                Plugin.Log.LogInfo($"Sent to all: {line}");
            }
        }

        public bool SendTo(ulong player, byte[] packet)
        {
            if (!InLobby || player == 0 || packet == null || packet.Length == 0)
            {
                return false;
            }
            var to = new SteamNetworkingIdentity();
            to.SetSteamID64(player);
            // Steam copies the bytes before this returns, so they only need to stay put that long.
            GCHandle pinned = GCHandle.Alloc(packet, GCHandleType.Pinned);
            EResult result;
            try
            {
                result = SteamNetworkingMessages.SendMessageToUser(ref to, pinned.AddrOfPinnedObject(), (uint)packet.Length, SendFlags, Channel);
            }
            finally
            {
                pinned.Free();
            }
            _lines.Add(player);
            if (result != EResult.k_EResultOK)
            {
                Plugin.Log.LogWarning($"Steam didn't take a packet for {NameOf(player)} ({result}).");
                return false;
            }
            if (DebugLog)
            {
                // Never the text of a note: only what kind of packet it was and how big.
                Plugin.Log.LogInfo($"Sent {Kind(packet, packet.Length)} ({packet.Length} bytes) to {NameOf(player)}.");
            }
            return true;
        }

        // The mod is being taken out. Steam would go on calling this copy for as long as the game
        // runs. The lines to other players stay open: a new copy of the mod goes on using them.
        public void Stop()
        {
            _chatMsg?.Dispose();
            _chatUpdate?.Dispose();
            _sessionRequest?.Dispose();
            _sessionFailed?.Dispose();
            _chatMsg = null;
            _chatUpdate = null;
            _sessionRequest = null;
            _sessionFailed = null;
        }

        private static string NameOf(ulong id)
        {
            try
            {
                return SteamFriends.GetFriendPersonaName(new CSteamID(id));
            }
            catch (Exception)
            {
                return id.ToString();
            }
        }

        // "MSG" or "ACK" for the log, never more of the packet than that.
        private static string Kind(byte[] bytes, int length)
        {
            int start = Wire.Tag.Length + 1;
            string kind = length >= start + 3 ? Encoding.ASCII.GetString(bytes, start, 3) : "";
            return kind == Wire.Msg || kind == Wire.Ack ? kind : "something else";
        }

        // Checks once a second which Steam lobby you're in.
        private void Poll()
        {
            if (Time.unscaledTime < _nextPoll)
            {
                return;
            }
            _nextPoll = Time.unscaledTime + 1f;

            CSteamID lobby = ReadLobby();
            if (lobby == _lobby)
            {
                return;
            }
            CloseLines();
            _lobby = lobby;
            if (InLobby && _chatMsg == null)
            {
                _chatMsg = Callback<LobbyChatMsg_t>.Create(OnChatMsg);
                _chatUpdate = Callback<LobbyChatUpdate_t>.Create(OnChatUpdate);
                _sessionRequest = Callback<SteamNetworkingMessagesSessionRequest_t>.Create(OnSessionRequest);
                _sessionFailed = Callback<SteamNetworkingMessagesSessionFailed_t>.Create(OnSessionFailed);
                try
                {
                    // PurrNet's Steam transport needs Valve's relay network too, so this is normally
                    // done already; asking again does nothing.
                    SteamNetworkingUtils.InitRelayNetworkAccess();
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning($"Couldn't ask Steam for its relay network: {e.Message}");
                }
            }
            if (DebugLog)
            {
                Plugin.Log.LogInfo(InLobby ? $"In a session with {OthersHere} other player(s)." : "Left the session.");
            }
            LobbyChanged?.Invoke();
        }

        private static CSteamID ReadLobby()
        {
            // Only in the world: on the main menu MonoSingleton.I searches the whole scene.
            if (!Game.InWorld || !Game.SteamReady)
            {
                return CSteamID.Nil;
            }
            try
            {
                MultiplayerManager multiplayer = MonoSingleton<MultiplayerManager>.I;
                if (multiplayer == null || !ulong.TryParse(multiplayer.LobbyCode, out ulong id) || id == 0)
                {
                    return CSteamID.Nil;
                }
                var lobby = new CSteamID(id);
                // Steam reports 0 members for a lobby you aren't in.
                return SteamMatchmaking.GetNumLobbyMembers(lobby) > 0 ? lobby : CSteamID.Nil;
            }
            catch (Exception)
            {
                // No lobby yet.
                return CSteamID.Nil;
            }
        }

        // Leaving a session hangs up on everyone you passed notes with there.
        private void CloseLines()
        {
            foreach (ulong player in _lines)
            {
                try
                {
                    var identity = new SteamNetworkingIdentity();
                    identity.SetSteamID64(player);
                    SteamNetworkingMessages.CloseSessionWithUser(ref identity);
                }
                catch (Exception)
                {
                    // Steam has gone away; the line goes with it.
                }
            }
            _lines.Clear();
        }

        private void ReadMessages()
        {
            int count = SteamNetworkingMessages.ReceiveMessagesOnChannel(Channel, _messages, _messages.Length);
            for (int i = 0; i < count; i++)
            {
                IntPtr pointer = _messages[i];
                ulong from = 0;
                int size = -1;
                try
                {
                    SteamNetworkingMessage_t message = SteamNetworkingMessage_t.FromIntPtr(pointer);
                    from = message.m_identityPeer.GetSteamID64();
                    // Anything too big to be ours is dropped unread.
                    if (message.m_cbSize > 0 && message.m_cbSize <= _packet.Length && message.m_pData != IntPtr.Zero)
                    {
                        size = message.m_cbSize;
                        Marshal.Copy(message.m_pData, _packet, 0, size);
                    }
                }
                finally
                {
                    // Steam owns the message's memory until it's handed back.
                    SteamNetworkingMessage_t.Release(pointer);
                }
                if (size <= 0 || from == 0)
                {
                    continue;
                }
                if (DebugLog)
                {
                    Plugin.Log.LogInfo($"Got {Kind(_packet, size)} ({size} bytes) from {NameOf(from)}.");
                }
                try
                {
                    Direct?.Invoke(from, _packet, size);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError($"Failed to handle a packet from {NameOf(from)}: {e}");
                }
            }
        }

        private void OnChatMsg(LobbyChatMsg_t msg)
        {
            if (!InLobby || msg.m_ulSteamIDLobby != _lobby.m_SteamID)
            {
                return;
            }
            int length = SteamMatchmaking.GetLobbyChatEntry(_lobby, (int)msg.m_iChatID, out CSteamID sender,
                _chatBuffer, _chatBuffer.Length, out EChatEntryType _);
            // Steam echoes our own messages back to us.
            if (length <= 0 || sender.m_SteamID == Me || !Wire.TryReadBroadcast(_chatBuffer, length, out string kind, out NotesFrom from))
            {
                return;
            }
            if (DebugLog)
            {
                Plugin.Log.LogInfo($"Got {kind} from {NameOf(sender.m_SteamID)} (takes notes from: {from}).");
            }
            try
            {
                Broadcasted?.Invoke(sender.m_SteamID, kind, from);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Failed to handle {kind} from {NameOf(sender.m_SteamID)}: {e}");
            }
        }

        private void OnChatUpdate(LobbyChatUpdate_t update)
        {
            const uint gone = (uint)(EChatMemberStateChange.k_EChatMemberStateChangeLeft |
                EChatMemberStateChange.k_EChatMemberStateChangeDisconnected |
                EChatMemberStateChange.k_EChatMemberStateChangeKicked |
                EChatMemberStateChange.k_EChatMemberStateChangeBanned);

            if (InLobby && update.m_ulSteamIDLobby == _lobby.m_SteamID && (update.m_rgfChatMemberStateChange & gone) != 0)
            {
                try
                {
                    MemberLeft?.Invoke(update.m_ulSteamIDUserChanged);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError(e);
                }
            }
        }

        // Steam asks before the first message from a player gets through. Only players in your
        // session get a yes; anyone else is left without an answer, and Steam drops their messages.
        private void OnSessionRequest(SteamNetworkingMessagesSessionRequest_t request)
        {
            SteamNetworkingIdentity remote = request.m_identityRemote;
            ulong player = remote.GetSteamID64();
            bool member = player != 0 && IsMember(player);
            if (member)
            {
                SteamNetworkingMessages.AcceptSessionWithUser(ref remote);
                _lines.Add(player);
            }
            if (DebugLog)
            {
                Plugin.Log.LogInfo($"{NameOf(player)} asked to open a line: {(member ? "yes" : "no, not in this session")}.");
            }
        }

        private void OnSessionFailed(SteamNetworkingMessagesSessionFailed_t failed)
        {
            ulong player = failed.m_info.m_identityRemote.GetSteamID64();
            Plugin.Log.LogWarning($"Couldn't reach {NameOf(player)} through Steam (reason {failed.m_info.m_eEndReason}: {failed.m_info.m_szEndDebug}).");
            if (player != 0)
            {
                try
                {
                    Unreachable?.Invoke(player);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogError(e);
                }
            }
        }
    }
}
