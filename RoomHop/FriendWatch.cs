using System;
using System.Collections.Generic;
using System.Linq;
using OnTogetherMods.Shared;
using Steamworks;
using UnityEngine;

namespace RoomHop
{
    internal struct Friend
    {
        public ulong Id;
        // Their Steam name.
        public string Name;
    }

    // One session with Steam friends in it.
    internal sealed class FriendSession
    {
        public ulong Lobby;
        public readonly List<Friend> Friends = new List<Friend>();
        // Null until Steam has described the session.
        public SessionInfo Info;

        // The friends' names for the window (TextMeshPro, small), the host first.
        public string Line
        {
            get
            {
                if (_line == null || _lineOwner != (Info?.Owner ?? 0))
                {
                    _lineOwner = Info?.Owner ?? 0;
                    IEnumerable<string> names = Friends
                        .OrderBy(f => f.Id == _lineOwner ? 0 : 1)
                        .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                        .Select(f => PlayerNames.Plain(f.Name) + (f.Id == _lineOwner ? " (host)" : ""));
                    _line = "<size=13>" + string.Join(", ", names) + "</size>";
                }
                return _line;
            }
        }

        private string _line;
        private ulong _lineOwner;
    }

    // Which sessions your Steam friends are in, the way the game's own Friends list finds them
    // (SteamLobbyManager.CheckFriends): Steam says which game each friend is playing and which lobby
    // they're in. It also notices a friend who was in your session turning up in another one.
    // Friends who show as Offline or Invisible on Steam can't be seen.
    internal sealed class FriendWatch
    {
        private const float ScanSeconds = 5f;
        // How long after last seeing a friend in your session a move still counts as "hopped" (they
        // may go through the main menu to get to the next session).
        private const float WithSeconds = 300f;

        // A friend who was in your session is now in another: their Steam ID, and the session.
        public event Action<ulong, ulong> Hopped;

        public bool HasScanned { get; private set; }
        public float ScannedAt { get; private set; } = -1000f;
        // Friends in the game who aren't in a session (Steam names).
        public List<string> NotInSession { get; private set; } = new List<string>();
        // True while Steam hasn't yet described one of the sessions.
        public bool Waiting { get; private set; }

        // Which session each friend in the game is in (friends in the menus aren't here).
        private Dictionary<ulong, ulong> _lobbyOf = new Dictionary<ulong, ulong>();
        private List<FriendSession> _groups = new List<FriendSession>();
        private List<FriendSession> _shown = new List<FriendSession>();
        private int _shownFrame = -1;
        // Friends seen in your session, and when.
        private readonly Dictionary<ulong, float> _with = new Dictionary<ulong, float>();
        private ulong _myLobby;
        private float _nextScan;
        private bool _askAgain;

        // Looks again now, and asks Steam about every session again.
        public void Refresh()
        {
            _nextScan = 0f;
            _askAgain = true;
        }

        // The session this Steam friend is in, as of the last look, or 0 (not a friend, not in a
        // session, or showing as Offline).
        public ulong LobbyOf(ulong friend)
        {
            return _lobbyOf.TryGetValue(friend, out ulong lobby) ? lobby : 0;
        }

        // Every frame in the world. scan: something wants to know where friends are (the Friends or
        // Saved tab, follow notes, a favourite's bell). hops: follow notes are on.
        public void Update(CSteamID myLobby, bool scan, bool hops)
        {
            if (myLobby.m_SteamID != _myLobby)
            {
                _myLobby = myLobby.m_SteamID;
                _with.Clear();
            }
            if (!scan || !Game.SteamReady || Time.unscaledTime < _nextScan)
            {
                return;
            }
            _nextScan = Time.unscaledTime + ScanSeconds;
            try
            {
                Scan(hops);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
        }

        // The sessions to list, with what Steam says about each: yours first, then the ones with the
        // most friends. Worked out once a frame. here: the session you're in, already read.
        public List<FriendSession> Sessions(SessionInfo here, float maxAge)
        {
            if (_shownFrame == Time.frameCount)
            {
                return _shown;
            }
            _shownFrame = Time.frameCount;
            bool askAgain = _askAgain;
            _askAgain = false;
            bool waiting = false;
            var shown = new List<FriendSession>();
            foreach (FriendSession group in _groups)
            {
                if (here != null && group.Lobby == here.Id)
                {
                    group.Info = here;
                }
                else
                {
                    LobbyData.Entry entry = LobbyData.Get(group.Lobby, askAgain ? 0f : maxAge);
                    group.Info = entry.Info;
                    waiting |= entry.Waiting;
                }
                // Like the game's list: a session Steam counts nobody in isn't shown.
                if (group.Info != null && group.Info.Members > 0)
                {
                    shown.Add(group);
                }
            }
            Waiting = waiting;
            ulong mine = here?.Id ?? 0;
            _shown = shown
                .OrderBy(g => g.Lobby == mine ? 0 : 1)
                .ThenByDescending(g => g.Friends.Count)
                .ThenBy(g => g.Info.PlainName, StringComparer.OrdinalIgnoreCase)
                .ToList();
            return _shown;
        }

        private void Scan(bool watch)
        {
            float now = Time.unscaledTime;
            var groups = new Dictionary<ulong, FriendSession>();
            var lobbyOf = new Dictionary<ulong, ulong>();
            var idle = new List<string>();
            int count = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
            for (int i = 0; i < count; i++)
            {
                CSteamID id = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
                if (!SteamFriends.GetFriendGamePlayed(id, out FriendGameInfo_t playing) || !Game.IsThisGame(playing.m_gameID))
                {
                    continue;
                }
                string name = SteamFriends.GetFriendPersonaName(id) ?? "";
                ulong lobby = playing.m_steamIDLobby.m_SteamID;
                if (lobby == 0)
                {
                    idle.Add(name);
                    continue;
                }
                if (!groups.TryGetValue(lobby, out FriendSession group))
                {
                    group = new FriendSession { Lobby = lobby };
                    groups[lobby] = group;
                }
                group.Friends.Add(new Friend { Id = id.m_SteamID, Name = name });
                lobbyOf[id.m_SteamID] = lobby;

                if (lobby == _myLobby)
                {
                    _with[id.m_SteamID] = now;
                    // Remembers their name tag, for a note after they've left.
                    Game.PlayerName(id);
                }
                else if (_with.TryGetValue(id.m_SteamID, out float seen))
                {
                    _with.Remove(id.m_SteamID);
                    if (watch && now - seen <= WithSeconds)
                    {
                        Hopped?.Invoke(id.m_SteamID, lobby);
                    }
                }
            }
            foreach (ulong old in _with.Where(w => now - w.Value > WithSeconds).Select(w => w.Key).ToList())
            {
                _with.Remove(old);
            }

            // Sessions already listed keep their object (and what Steam said about them).
            foreach (FriendSession was in _groups)
            {
                if (groups.TryGetValue(was.Lobby, out FriendSession group))
                {
                    group.Info = was.Info;
                }
            }
            _groups = groups.Values.ToList();
            _lobbyOf = lobbyOf;
            idle.Sort(StringComparer.OrdinalIgnoreCase);
            NotInSession = idle;
            HasScanned = true;
            ScannedAt = now;
            _shownFrame = -1;
        }
    }
}
