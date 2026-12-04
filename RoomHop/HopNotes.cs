using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RoomHop
{
    internal enum NoteKind
    {
        Hopped,  // someone you were with went to another session
        Opened,  // a favourite host has a session now
        Room,    // a full session you asked about has room
    }

    // The little notes "Sam hopped to Cozy Study Room [Follow]", "Mika opened Mika's place [Join]"
    // and "There's room in fishing club [Join]": kept until the note's time is up, you close it, or
    // you click its button. The window draws them (HopWindow.DrawNotes).
    internal sealed class HopNotes
    {
        internal sealed class Note
        {
            public NoteKind Kind;
            // Who it's about (0 for a Room note).
            public ulong Who;
            // Ready for TextMeshPro.
            public string WhoName;
            // The session may show even when it isn't in the public list: it came from your Steam
            // friends list, or you picked it yourself.
            public bool Trusted;
            public ulong Lobby;
            public float Born;
            // When the note goes away (0 until it first shows).
            public float Until;
            // Worked out by Update once Steam has described the session.
            public bool Ready;
            public string Text;
            public string Button;
            public string SessionName;
            public bool Full;
        }

        private const int MaxNotes = 3;
        // How long Steam gets to describe the session before the note is dropped.
        private const float DetailSeconds = 6f;
        // The same person hopping to the same session isn't noted again within this.
        private const float RepeatSeconds = 120f;

        private readonly List<Note> _notes = new List<Note>();
        private readonly Dictionary<(ulong who, ulong lobby), float> _noted = new Dictionary<(ulong, ulong), float>();

        // The notes with their session's details in, oldest first.
        public List<Note> Shown { get; private set; } = new List<Note>();

        public void Add(NoteKind kind, ulong who, string whoName, bool trusted, ulong lobby)
        {
            float now = Time.unscaledTime;
            if (lobby == 0)
            {
                return;
            }
            if (kind == NoteKind.Hopped)
            {
                if (_noted.TryGetValue((who, lobby), out float when) && now - when < RepeatSeconds)
                {
                    return;
                }
                _noted[(who, lobby)] = now;
            }
            // One note of a kind per person (where they went last), and one per session.
            _notes.RemoveAll(n => n.Kind == kind && (who != 0 ? n.Who == who : n.Lobby == lobby));
            _notes.Add(new Note { Kind = kind, Who = who, WhoName = whoName, Trusted = trusted, Lobby = lobby, Born = now });
            while (_notes.Count > MaxNotes)
            {
                _notes.RemoveAt(0);
            }
        }

        public void Remove(Note note)
        {
            _notes.Remove(note);
            Shown.Remove(note);
        }

        public void Clear()
        {
            _notes.Clear();
            Shown = new List<Note>();
        }

        // Every frame in the world. myLobby: the session you're in. seconds: how long a note stays.
        public void Update(ulong myLobby, float seconds)
        {
            if (_notes.Count == 0)
            {
                if (Shown.Count > 0)
                {
                    Shown = new List<Note>();
                }
                return;
            }
            float now = Time.unscaledTime;
            for (int i = _notes.Count - 1; i >= 0; i--)
            {
                Note note = _notes[i];
                // You're there now.
                if (note.Lobby == myLobby)
                {
                    _notes.RemoveAt(i);
                    continue;
                }
                LobbyData.Entry entry = LobbyData.Get(note.Lobby, 15f);
                SessionInfo info = entry.Info;
                if (info == null)
                {
                    if (LobbyData.Paused && !note.Ready)
                    {
                        // Steam isn't being asked right now: the wait starts over.
                        note.Born = now;
                    }
                    else if (entry.Gone || (!note.Ready && now - note.Born > DetailSeconds))
                    {
                        _notes.RemoveAt(i);
                    }
                    continue;
                }
                // Someone who isn't your Steam friend only leads you to sessions in the public list.
                if (info.Members == 0 || (!note.Trusted && !info.Public))
                {
                    _notes.RemoveAt(i);
                    continue;
                }
                if (note.Until <= 0f)
                {
                    note.Until = now + seconds;
                }
                else if (now > note.Until)
                {
                    _notes.RemoveAt(i);
                    continue;
                }
                note.Ready = true;
                note.Full = info.Full;
                note.SessionName = info.Name;
                // TextMeshPro's alpha tag has no closing tag: full alpha is set again with another.
                string players = $"   <alpha=#A6>{info.Members}/{info.Places}<alpha=#FF>";
                switch (note.Kind)
                {
                    case NoteKind.Hopped:
                        note.Text = $"{note.WhoName} hopped to {info.StyledName}{players}";
                        note.Button = "Follow";
                        break;
                    case NoteKind.Opened:
                        // A Steam friend may be a guest in someone else's session.
                        note.Text = $"{note.WhoName} {(info.Owner == note.Who ? "opened" : "is in")} {info.StyledName}{players}";
                        note.Button = info.Ask ? "Ask" : "Join";
                        break;
                    default:
                        note.Text = $"There's room in {info.StyledName}{players}";
                        note.Button = info.Ask ? "Ask" : "Join";
                        break;
                }
            }
            Shown = _notes.Where(n => n.Ready).ToList();

            foreach ((ulong, ulong) old in _noted.Where(n => now - n.Value > RepeatSeconds).Select(n => n.Key).ToList())
            {
                _noted.Remove(old);
            }
        }
    }
}
