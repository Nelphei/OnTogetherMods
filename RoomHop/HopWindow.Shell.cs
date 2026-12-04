using System;
using System.Collections.Generic;
using System.Linq;
using OnTogetherMods.Shared;
using UnityEngine;

namespace RoomHop
{
    // What Bubble Shell's commands (ShellCommands.cs) ask of the window. A hop started from the
    // console goes the same way as one from the window: the session is looked up, then the window
    // asks "Hop to ...?" (and the console's "hop yes" can answer it).
    internal sealed partial class HopWindow
    {
        // How long a host who typed "hop yes" has to type it again.
        private const float HostWarningSeconds = 30f;

        internal static HopWindow Instance => _instance;

        // The console asked for a list: keep the search (or the friends look) going for a moment
        // even with the window closed.
        private float _listWantedUntil = -1000f;
        private float _friendsWantedUntil = -1000f;
        private ulong _hostWarnedFor;
        private float _hostWarnedAt = -1000f;

        // The public sessions as last found, nearest first like the game's list. looking: a search
        // is on its way (the list may be old or empty). seconds: how old the list is.
        internal List<SessionInfo> ShellSessions(out bool looking, out float seconds)
        {
            float now = Time.unscaledTime;
            if (!_search.HasSearched || now - _search.FinishedAt > S.RefreshSeconds.Value)
            {
                _listWantedUntil = now + 10f;
                if (!_search.Searching)
                {
                    _nextSearch = 0f;
                }
            }
            looking = _search.Searching || now < _listWantedUntil && now - _search.FinishedAt > S.RefreshSeconds.Value;
            seconds = now - _search.FinishedAt;
            return _search.Results
                .OrderBy(s => s.Full)
                .ThenBy(s => s.Band)
                .ThenByDescending(s => s.Members)
                .ToList();
        }

        // The sessions your Steam friends are in. looking: Steam is still being asked.
        internal List<FriendSession> ShellFriendSessions(out bool looking)
        {
            float now = Time.unscaledTime;
            if (now > _friendsWantedUntil - 20f)
            {
                // Looks now, then keeps looking for half a minute.
                _friendsWantedUntil = now + 30f;
                _friends.Refresh();
            }
            List<FriendSession> sessions = _friends.Sessions(_here, S.RefreshSeconds.Value);
            looking = !_friends.HasScanned || _friends.Waiting || now - _friends.ScannedAt > 10f;
            return sessions;
        }

        // Every session the window knows by name, for "hop <name>": the public list, friends'
        // sessions, favourite hosts' sessions and the ones you were in lately.
        internal Dictionary<ulong, string> ShellKnownSessions()
        {
            var known = new Dictionary<ulong, string>();
            foreach (SessionInfo session in _search.Results)
            {
                known[session.Id] = session.PlainName;
            }
            foreach (FriendSession session in _friends.Sessions(_here, S.RefreshSeconds.Value))
            {
                known[session.Lobby] = session.Info.PlainName;
            }
            foreach (FavouriteHost favourite in _saved.Favourites)
            {
                if (favourite.Info != null)
                {
                    known[favourite.Info.Id] = favourite.Info.PlainName;
                }
            }
            foreach (RecentSession recent in _saved.Recent)
            {
                if (!known.ContainsKey(recent.LobbyId))
                {
                    known[recent.LobbyId] = Game.PlainName(recent.Name);
                }
            }
            known.Remove(_lobby.m_SteamID);
            return known;
        }

        // Starts a hop: looks the session up and opens the window, which asks before you go.
        internal string ShellHop(ulong lobby, string name)
        {
            if (!Game.InWorld)
            {
                return "! Join a session first.";
            }
            if (Hopper.Stage == HopStage.Asking)
            {
                return "! You're waiting for a host to let you in. Cancel that in the Room Hop window first.";
            }
            if (Hopper.Stage == HopStage.Joining)
            {
                return "! You're already hopping.";
            }
            if (lobby == _lobby.m_SteamID)
            {
                return "! You're already in that session.";
            }
            _status = null;
            _hostWarnedFor = 0;
            Hopper.Check(lobby, name ?? "");
            if (Hopper.Stage != HopStage.Checking)
            {
                // The console says why, so the line at the top of the screen isn't needed.
                _noticeUntil = 0f;
                return "! " + PlainStatus("Couldn't look at that session");
            }
            StopTyping();
            _open = true;
            string plain = Game.PlainName(name ?? "");
            return $"Looking at {(plain.Length > 0 ? plain : "that session")}. The Room Hop window asks before you hop: hop yes goes, hop no stays.";
        }

        // "hop yes" and "hop no": the answer to the window's "Hop to ...?" box.
        internal string ShellAnswer(bool yes)
        {
            if (Hopper.Stage == HopStage.Checking)
            {
                return "~ Still looking at that session. Try again in a moment.";
            }
            SessionInfo target = Hopper.Target;
            if (Hopper.Stage != HopStage.Confirming || target == null)
            {
                return "! Nothing to answer. hop <session> first (rooms lists them).";
            }
            string name = target.PlainName.Length > 0 ? target.PlainName : "that session";
            if (!yes)
            {
                Hopper.Cancel();
                return "Staying here.";
            }
            // The window's red warning, for a host with company: say yes twice.
            int others = _here != null ? Math.Max(0, _here.Members - 1) : 0;
            float now = Time.unscaledTime;
            if (_host && others > 0 && !(_hostWarnedFor == target.Id && now - _hostWarnedAt < HostWarningSeconds))
            {
                _hostWarnedFor = target.Id;
                _hostWarnedAt = now;
                return $"! You're the host: leaving ends your session for the {Count(others, "other")} here. hop yes again to go anyway.";
            }
            _hostWarnedFor = 0;
            StopTyping();
            Hopper.Confirm();
            if (Hopper.Stage == HopStage.None)
            {
                return "! " + PlainStatus("Couldn't hop there");
            }
            return target.Ask
                ? $"Asked the host of {name} to let you in. You can keep playing while you wait."
                : $"Hopping to {name}.";
        }

        // "back": the session you were in before this one.
        internal string ShellBack()
        {
            if (!Game.InWorld)
            {
                return "! Join a session first.";
            }
            RecentSession recent = _saved.Recent.FirstOrDefault(r => r.LobbyId != _lobby.m_SteamID);
            return recent == null
                ? "~ No session to go back to yet. The ones you leave are kept (see the Saved tab)."
                : ShellHop(recent.LobbyId, recent.Name);
        }

        // The notes showing now, newest first: who each is about (plain text) and its session.
        internal List<(string who, string session)> ShellNotes()
        {
            return _notes.Shown
                .AsEnumerable()
                .Reverse()
                .Select(n => (PlayerNames.WithoutTags(n.WhoName ?? "").Trim(), Game.PlainName(n.SessionName ?? "")))
                .ToList();
        }

        // "follow": the newest note's button (Follow, Join or Ask), or the note about that player
        // (or session).
        internal string ShellFollow(string typed)
        {
            if (!Game.InWorld)
            {
                return "! Join a session first.";
            }
            List<HopNotes.Note> notes = _notes.Shown.AsEnumerable().Reverse().ToList();
            if (notes.Count == 0)
            {
                return "~ Nobody to follow right now. A note shows up when someone you were with hops.";
            }
            HopNotes.Note note = notes[0];
            if (!string.IsNullOrWhiteSpace(typed))
            {
                note = notes.FirstOrDefault(n =>
                    PlayerNames.WithoutTags(n.WhoName ?? "").IndexOf(typed, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    Game.PlainName(n.SessionName ?? "").IndexOf(typed, StringComparison.OrdinalIgnoreCase) >= 0);
                if (note == null)
                {
                    return $"! No note about {typed} right now.";
                }
            }
            if (note.Full)
            {
                return "! That session is full right now.";
            }
            string said = ShellHop(note.Lobby, note.SessionName);
            // The note has done its job once the hop is on its way (like its Follow button).
            if (Hopper.Stage == HopStage.Checking)
            {
                _notes.Remove(note);
            }
            return said;
        }

        // True when the last search for sessions got no answer from Steam.
        internal bool ShellSearchFailed => _search.Failed && !_search.Searching;

        // The session you're in (0 for none).
        internal ulong ShellHere => _lobby.m_SteamID;

        // The window's last status line as plain text for the console, or `fallback` if there's none.
        private string PlainStatus(string fallback)
        {
            string text = _status != null && Time.unscaledTime < _statusUntil ? PlayerNames.WithoutTags(_status).Trim() : fallback;
            return text.EndsWith(".") || text.EndsWith("!") || text.EndsWith("?") ? text : text + ".";
        }
    }
}
