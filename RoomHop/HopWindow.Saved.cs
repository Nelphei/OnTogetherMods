using System;
using System.Collections.Generic;
using System.Linq;
using OnTogetherMods.Shared;
using UnityEngine;

namespace RoomHop
{
    // The Saved tab: favourite hosts (starred beside a session, kept by Steam account, with a bell
    // for a note when they open a session), full sessions you're waiting for room in ("Tell me"),
    // and the sessions you've been in lately. Favourites and recent sessions are kept in
    // BepInEx\config\RoomHop.json (Saved.cs); the waiting list only lasts while the game runs.
    internal sealed partial class HopWindow
    {
        private const int MaxWaiting = 5;
        // The Saved list's columns, from the row's left edge.
        private const float HostWidth = 148f;
        private const float WhereX = 176f;
        private const float BellX = 496f;
        private const float WhenX = 276f;
        private const float SavedPlayersX = 424f;
        private const float SavedPlayersWidth = 66f;

        // A full session you asked to be told about.
        private sealed class Waiting
        {
            public ulong Lobby;
            public string Name;
            public string Styled;
            public float Since;
            public SessionInfo Info;
        }

        private enum SavedKind { Header, Text, Favourite, Waiting, Recent }

        private struct SavedRow
        {
            public SavedKind Kind;
            public string Text;
            public FavouriteHost Favourite;
            public Waiting Waiting;
            public RecentSession Recent;
        }

        private readonly Saved _saved = new Saved();
        private readonly List<Waiting> _waiting = new List<Waiting>();
        private int _savedPage;
        // The favourite whose star was just taken away, while the status row offers Undo.
        private FavouriteHost _undoFavourite;

        // ---- Once a second, in the world ----

        private void UpdateSaved()
        {
            // Your own session closes when you leave it, so it isn't worth remembering.
            if (_here != null && !_host && _here.Owner != _me)
            {
                _saved.Visit(_here);
            }
            UpdateFavourites();
            UpdateWaiting();
        }

        // Where each favourite host is now: a Steam friend wherever Steam says they are, anyone else
        // in the public session they host (from the session list). A bell rings when a host who had
        // no session has one.
        private void UpdateFavourites()
        {
            if (_saved.Favourites.Count == 0)
            {
                return;
            }
            bool looked = _search.HasSearched && _friends.HasScanned;
            float age = Mathf.Max(S.RefreshSeconds.Value, 20f);
            foreach (FavouriteHost favourite in _saved.Favourites)
            {
                if (favourite.Name.Length == 0)
                {
                    string name = Game.SteamName(favourite.SteamId);
                    if (name != null)
                    {
                        favourite.Name = name;
                        favourite.Label = null;
                        _saved.Dirty = true;
                    }
                    else if (!favourite.AskedSteamForName)
                    {
                        favourite.AskedSteamForName = true;
                        Game.RequestSteamName(favourite.SteamId);
                    }
                }

                ulong friendLobby = _friends.LobbyOf(favourite.SteamId);
                SessionInfo listed = friendLobby != 0 ? null : _search.Results.FirstOrDefault(s => s.Owner == favourite.SteamId);
                ulong found = friendLobby != 0 ? friendLobby : listed?.Id ?? 0;
                if (found != 0)
                {
                    bool opened = favourite.Lobby == 0;
                    favourite.Lobby = found;
                    favourite.ViaFriend = friendLobby != 0;
                    if (opened && favourite.Known && favourite.Bell && found != _lobby.m_SteamID)
                    {
                        _notes.Add(NoteKind.Opened, favourite.SteamId, PlayerNames.Plain(HostLabel(favourite)), favourite.ViaFriend, found);
                    }
                }

                if (favourite.Lobby == 0)
                {
                    favourite.Info = null;
                }
                else if (favourite.Lobby == _lobby.m_SteamID && _here != null)
                {
                    favourite.Info = _here;
                    if (found == 0 && _here.Owner != favourite.SteamId)
                    {
                        // A friend who was here as a guest and has left.
                        favourite.Lobby = 0;
                        favourite.Info = null;
                    }
                }
                else if (listed != null && listed.Id == favourite.Lobby)
                {
                    favourite.Info = listed;
                }
                else
                {
                    // A friend's session, or one the list didn't show this time (the list only holds
                    // so many): Steam says whether it's still there.
                    LobbyData.Entry entry = LobbyData.Get(favourite.Lobby, age);
                    if (entry.Gone || (found == 0 && entry.Info != null && entry.Info.Owner != favourite.SteamId))
                    {
                        favourite.Lobby = 0;
                        favourite.Info = null;
                    }
                    else if (entry.Info != null)
                    {
                        favourite.Info = entry.Info;
                    }
                }
                if (looked)
                {
                    favourite.Known = true;
                }
            }
        }

        private void UpdateWaiting()
        {
            for (int i = _waiting.Count - 1; i >= 0; i--)
            {
                Waiting waiting = _waiting[i];
                if (waiting.Lobby == _lobby.m_SteamID)
                {
                    _waiting.RemoveAt(i);
                    continue;
                }
                LobbyData.Entry entry = LobbyData.Get(waiting.Lobby, 20f);
                if (entry.Gone)
                {
                    _waiting.RemoveAt(i);
                    Status($"{WaitingName(waiting)} has closed");
                    continue;
                }
                // Only what Steam has said since you asked counts.
                if (entry.Info == null || entry.AnsweredAt < waiting.Since)
                {
                    continue;
                }
                waiting.Info = entry.Info;
                if (!entry.Info.Full && entry.Info.Members > 0)
                {
                    _waiting.RemoveAt(i);
                    _notes.Add(NoteKind.Room, 0, null, true, waiting.Lobby);
                }
            }
        }

        // ---- Stars, bells and "Tell me" ----

        private void ToggleFavourite(ulong host, string sessionName)
        {
            FavouriteHost had = _saved.Find(host);
            FavouriteHost favourite = _saved.Toggle(host, sessionName);
            if (had != null)
            {
                Status($"Took {PlayerNames.Plain(HostLabel(had))} off your favourite hosts");
                _undoFavourite = had;
            }
            else if (favourite == null)
            {
                Status($"You can keep up to {Saved.MaxFavourites} favourite hosts");
            }
            else
            {
                Status($"Saved the host of {Game.StyledName(sessionName)}: see the Saved tab");
            }
            _saved.Save();
        }

        // The status row's Undo, after a star was taken away.
        private void RestoreFavourite(FavouriteHost favourite)
        {
            if (_saved.Find(favourite.SteamId) == null)
            {
                _saved.Favourites.Add(favourite);
                _saved.Save();
            }
            Status($"{PlayerNames.Plain(HostLabel(favourite))} is back in your favourite hosts");
        }

        private bool IsWaiting(ulong lobby)
        {
            foreach (Waiting waiting in _waiting)
            {
                if (waiting.Lobby == lobby)
                {
                    return true;
                }
            }
            return false;
        }

        // A full session's "Tell me" button: a note when there's room in it. Click again to stop.
        private void ToggleWaiting(SessionInfo session)
        {
            Waiting waiting = _waiting.FirstOrDefault(w => w.Lobby == session.Id);
            if (waiting != null)
            {
                _waiting.Remove(waiting);
                Status($"Stopped watching {session.StyledName}");
                return;
            }
            if (_waiting.Count >= MaxWaiting)
            {
                Status($"You're already waiting for {MaxWaiting} sessions (see the Saved tab)");
                return;
            }
            _waiting.Add(new Waiting { Lobby = session.Id, Name = session.Name, Since = Time.unscaledTime, Info = session });
            Status($"You'll get a note when there's room in {session.StyledName}");
        }

        private static string WaitingName(Waiting waiting)
        {
            return waiting.Info != null ? waiting.Info.StyledName : waiting.Styled ?? (waiting.Styled = Game.StyledName(waiting.Name));
        }

        // A favourite's Steam name, or "Host of <session>" until Steam has told us.
        private static string HostLabel(FavouriteHost favourite)
        {
            if (favourite.Label == null)
            {
                string session = Game.PlainName(favourite.Session);
                favourite.Label = favourite.Name.Length > 0 ? favourite.Name
                    : session.Length > 0 ? $"Host of {session}"
                    : "A host";
            }
            return favourite.Label;
        }

        // ---- Drawing ----

        private void DrawSaved(Rect body)
        {
            float y = body.y;
            GUI.Label(new Rect(body.x, y, body.width, RowHeight),
                "Star a session's host to keep them here. Their bell tells you when they open a session.", _dimStyle);
            y += RowHeight + Gap;
            GUI.Label(new Rect(body.x + BellX - 20f, y, 62f, ColumnsHeight), "tell me", _dimCentredStyle);
            y += ColumnsHeight + Gap;

            float listHeight = RowsPerPage * (ListRowHeight + Gap);
            _listRect = new Rect(body.x, y, body.width, listHeight);
            List<SavedRow> rows = SavedRows();
            int pages = Math.Max(1, (rows.Count + RowsPerPage - 1) / RowsPerPage);
            _savedPage = Mathf.Clamp(_savedPage, 0, pages - 1);
            HandleWheel(pages, _savedPage, p => _savedPage = p);

            float rowY = y;
            foreach (SavedRow row in rows.Skip(_savedPage * RowsPerPage).Take(RowsPerPage))
            {
                DrawSavedRow(new Rect(body.x, rowY, body.width, ListRowHeight), row);
                rowY += ListRowHeight + Gap;
            }
            y += listHeight;

            string text = _search.Searching ? "Looking for your favourite hosts..." : "";
            DrawPager(new Rect(body.x, y, body.width, RowHeight), _search.Searching, text, RefreshSaved, _savedPage, pages, p => _savedPage = p);
        }

        private void RefreshSaved()
        {
            _nextSearch = 0f;
            _friends.Refresh();
        }

        // The tab's lines, top to bottom: each part's heading, then its rows.
        private List<SavedRow> SavedRows()
        {
            var rows = new List<SavedRow> { new SavedRow { Kind = SavedKind.Header, Text = "Favourite hosts" } };
            if (_saved.Favourites.Count == 0)
            {
                rows.Add(new SavedRow { Kind = SavedKind.Text, Text = "None yet. Click the star beside a session to save its host." });
            }
            // Hosts with a session first, then by name.
            foreach (FavouriteHost favourite in _saved.Favourites
                         .OrderBy(f => f.Info != null ? 0 : 1)
                         .ThenBy(HostLabel, StringComparer.OrdinalIgnoreCase))
            {
                rows.Add(new SavedRow { Kind = SavedKind.Favourite, Favourite = favourite });
            }

            if (_waiting.Count > 0)
            {
                rows.Add(new SavedRow { Kind = SavedKind.Header, Text = "Waiting for room" });
                foreach (Waiting waiting in _waiting)
                {
                    rows.Add(new SavedRow { Kind = SavedKind.Waiting, Waiting = waiting });
                }
            }

            rows.Add(new SavedRow { Kind = SavedKind.Header, Text = "Recent sessions" });
            int recents = 0;
            foreach (RecentSession recent in _saved.Recent)
            {
                if (recent.LobbyId != _lobby.m_SteamID)
                {
                    rows.Add(new SavedRow { Kind = SavedKind.Recent, Recent = recent });
                    recents++;
                }
            }
            if (recents == 0)
            {
                rows.Add(new SavedRow { Kind = SavedKind.Text, Text = "Sessions you've been in show up here once you leave them." });
            }
            return rows;
        }

        private void DrawSavedRow(Rect r, SavedRow row)
        {
            switch (row.Kind)
            {
                case SavedKind.Header:
                    GUI.Label(new Rect(r.x, r.y + 4f, r.width, r.height - 4f), row.Text, _goldStyle);
                    break;
                case SavedKind.Text:
                    GUI.Label(new Rect(r.x + StarWidth, r.y, r.width - StarWidth, r.height), row.Text, _dimStyle);
                    break;
                case SavedKind.Favourite:
                    FavouriteRow(r, row.Favourite);
                    break;
                case SavedKind.Waiting:
                    WaitingRow(r, row.Waiting);
                    break;
                case SavedKind.Recent:
                    RecentRow(r, row.Recent);
                    break;
            }
        }

        private void FavouriteRow(Rect r, FavouriteHost favourite)
        {
            Star(new Rect(r.x, r.y, StarWidth, r.height), favourite.SteamId, favourite.Session);
            _canvas.Name(new Rect(r.x + StarWidth, r.y, HostWidth, r.height), PlayerNames.Plain(HostLabel(favourite)), White);

            SessionInfo s = favourite.Info;
            // TextMeshPro's alpha tag has no closing tag: full alpha is set again with another.
            string where = s != null
                ? $"{(s.Owner == favourite.SteamId ? "" : "in ")}{s.StyledName}   <alpha=#A6>{s.Members}/{s.Places}<alpha=#FF>"
                : favourite.Known ? "<alpha=#73>no session open<alpha=#FF>" : "<alpha=#73>looking...<alpha=#FF>";
            _canvas.Name(new Rect(r.x + WhereX, r.y, BellX - 8f - WhereX, r.height), where, White);

            var bell = new Rect(r.x + BellX, r.y, 22f, r.height);
            Color was = GUI.color;
            GUI.color = favourite.Bell ? Gold : Faint;
            GUI.DrawTexture(new Rect(bell.x + 2f, bell.y + (bell.height - 18f) / 2f, 16.5f, 18f), _bellTexture);
            GUI.color = was;
            if (GUI.Button(bell, GUIContent.none, GUIStyle.none))
            {
                _clicks.Add(() =>
                {
                    favourite.Bell = !favourite.Bell;
                    _saved.Save();
                    Status(favourite.Bell ? "You'll get a note when they open a session" : "No more notes about this host");
                });
            }

            if (s != null)
            {
                HopButton(SavedButton(r), s);
            }
        }

        private void WaitingRow(Rect r, Waiting waiting)
        {
            _canvas.Name(new Rect(r.x + StarWidth, r.y, WhenX - 6f - StarWidth, r.height), WaitingName(waiting), White);
            float seconds = Time.unscaledTime - waiting.Since;
            string time = seconds < 60f ? $"{(int)seconds} s" : $"{(int)(seconds / 60f)} min";
            GUI.Label(new Rect(r.x + WhenX, r.y, SavedPlayersX - 4f - WhenX, r.height), $"watching for {time}", _smallDimStyle);
            if (waiting.Info != null)
            {
                GUI.Label(new Rect(r.x + SavedPlayersX, r.y, SavedPlayersWidth, r.height),
                    $"{waiting.Info.Members}/{waiting.Info.Places}", _dimCentredStyle);
            }
            if (GUI.Button(SavedButton(r), "Stop", _buttonStyle))
            {
                _clicks.Add(() => _waiting.Remove(waiting));
            }
        }

        private void RecentRow(Rect r, RecentSession recent)
        {
            // Only the rows on the page ask Steam whether their session is still open.
            LobbyData.Entry entry = LobbyData.Get(recent.LobbyId, S.RefreshSeconds.Value);
            SessionInfo s = entry.Info;
            Star(new Rect(r.x, r.y, StarWidth, r.height), s != null ? s.Owner : recent.HostId, recent.Name);
            string name = s != null ? s.StyledName : recent.Styled ?? (recent.Styled = Game.StyledName(recent.Name));
            _canvas.Name(new Rect(r.x + StarWidth, r.y, WhenX - 6f - StarWidth, r.height), name, s != null ? White : Dim);
            GUI.Label(new Rect(r.x + WhenX, r.y, SavedPlayersX - 4f - WhenX, r.height), LeftAgo(recent.SeenUtc), _smallDimStyle);

            string players = s != null ? $"{s.Members}/{s.Places}" : entry.Gone ? "closed" : "...";
            GUI.Label(new Rect(r.x + SavedPlayersX, r.y, SavedPlayersWidth, r.height), players,
                s != null && !s.Full ? _centredStyle : _dimCentredStyle);
            if (s != null)
            {
                HopButton(SavedButton(r), s);
            }
        }

        private static Rect SavedButton(Rect r)
        {
            return new Rect(r.xMax - JoinWidth, r.y + 1f, JoinWidth, r.height - 2f);
        }

        // "left just now", "left 10 min ago", "left 3 h ago", "left yesterday", "left 4 days ago".
        private static string LeftAgo(DateTime seenUtc)
        {
            TimeSpan time = DateTime.UtcNow - seenUtc;
            if (time.TotalMinutes < 1)
            {
                return "left just now";
            }
            if (time.TotalMinutes < 60)
            {
                return $"left {(int)time.TotalMinutes} min ago";
            }
            if (time.TotalHours < 24)
            {
                return $"left {(int)time.TotalHours} h ago";
            }
            int days = (int)time.TotalDays;
            return days == 1 ? "left yesterday" : $"left {days} days ago";
        }
    }
}
