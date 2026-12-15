using System;
using System.Collections.Generic;

namespace PassNotes
{
    internal enum NoteState
    {
        Sending,    // on its way: the other game hasn't answered yet
        Delivered,  // their game said it arrived
        Failed,     // no answer (they left, Steam couldn't reach them, or they aren't taking your notes)
    }

    internal sealed class Note
    {
        public bool Mine;
        public int Id;
        public string Text;
        public NoteState State;
        // When it was sent or arrived, on the notebook's clock (seconds).
        public double At;
        // The same moment by this computer's clock, for the time shown in front of the note.
        public readonly DateTime Clock = DateTime.Now;

        // The window's layout for this note, worked out once per width and font (not part of the rules).
        public float LaidFor = -1f;
        public object LaidFont;
        public float BubbleWidth;
        public float BubbleHeight;
    }

    // You and one other player.
    internal sealed class Conversation
    {
        public readonly ulong With;
        public readonly List<Note> Notes = new List<Note>();
        // They've said they have Pass Notes, and haven't left since.
        public bool HasMod;
        // Still in your session.
        public bool Here;
        public int Unread;
        // What you've typed to them and not sent yet.
        public string Draft = "";
        // First seen first, so the window's list doesn't jump about.
        public readonly int Order;

        internal int NextId = 1;
        internal readonly RateLimit Incoming = new RateLimit(Notebook.TakePerWindow, Notebook.WindowSeconds);

        public Conversation(ulong with, int order)
        {
            With = with;
            Order = order;
        }

        public bool CanSend => Here && HasMod;
    }

    // How the notebook reaches the other players (NoteNet in the game, a stand-in when checked outside it).
    internal interface INoteNet
    {
        ulong Me { get; }
        bool InLobby { get; }
        bool IsMember(ulong player);
        // To everyone in the session with the mod.
        void Broadcast(string line);
        // To one player, and nobody else. False if Steam wouldn't take it.
        bool SendTo(ulong player, byte[] packet);
    }

    internal enum SendResult
    {
        Sent,
        Empty,
        TooFast,
        Gone,       // they've left the session, or never said they have the mod
        Failed,     // Steam wouldn't take it
    }

    // Everything Pass Notes knows in this session: who has the mod, and the notes passed with each
    // of them. Nothing here is ever written to disk, and all of it is forgotten when you leave the
    // session. No Unity or Steam in here, so it can be checked outside the game.
    internal sealed class Notebook
    {
        // The oldest notes of a long conversation are dropped.
        public const int MaxNotesKept = 200;
        // Your own notes: this many per WindowSeconds (the game's chat allows 10 per 5 s).
        public const int SendPerWindow = 6;
        // From one player: more than this many per WindowSeconds are dropped, whatever their game says.
        public const int TakePerWindow = 10;
        public const double WindowSeconds = 5.0;
        // A note nobody has answered for this long counts as not delivered. The first note to
        // someone waits for Steam to set up the line, which can take a few seconds.
        public const double AckSeconds = 15.0;
        // Answers to "hello" are held back a moment, and never sent closer together than this.
        private const double HereGap = 2.0;
        // How many of a conversation's newest notes are checked for "still waiting".
        private const int SweepDepth = 48;

        private readonly INoteNet _net;
        private readonly Random _random;
        private readonly Dictionary<ulong, Conversation> _byPlayer = new Dictionary<ulong, Conversation>();
        private readonly List<Conversation> _all = new List<Conversation>();
        private readonly RateLimit _outgoing = new RateLimit(SendPerWindow, WindowSeconds);
        private double _now;
        private double _hereAt = -1;
        private double _lastHere = -100;
        private double _nextSweep;
        private int _nextOrder;

        public Notebook(INoteNet net, int seed = 0)
        {
            _net = net;
            _random = seed == 0 ? new Random() : new Random(seed);
        }

        // False for a player whose notes you don't want (muted or ignored in the game's player list).
        // Their notes are dropped without an answer, so their game shows "not delivered".
        public Func<ulong, bool> Accepts = _ => true;

        // A note arrived.
        public event Action<Conversation, Note> Arrived;

        // Everyone known this session, first seen first: players with the mod, and players you've
        // passed notes with who have left.
        public IReadOnlyList<Conversation> Conversations => _all;

        public int Unread
        {
            get
            {
                int unread = 0;
                foreach (Conversation c in _all)
                {
                    unread += c.Unread;
                }
                return unread;
            }
        }

        public Conversation With(ulong player)
        {
            return _byPlayer.TryGetValue(player, out Conversation c) ? c : null;
        }

        // How long until you may send another note (0 = now).
        public double SendWait => _outgoing.Wait(_now);

        // Every frame.
        public void Update(double now)
        {
            _now = now;
            if (_hereAt >= 0 && now >= _hereAt)
            {
                _hereAt = -1;
                if (_net.InLobby)
                {
                    _lastHere = now;
                    _net.Broadcast(Wire.HereLine());
                }
            }
            if (now >= _nextSweep)
            {
                _nextSweep = now + 0.5;
                foreach (Conversation c in _all)
                {
                    // Notes still waiting for an answer are among the newest ones.
                    for (int i = c.Notes.Count - 1; i >= 0 && i >= c.Notes.Count - SweepDepth; i--)
                    {
                        Note note = c.Notes[i];
                        if (note.Mine && note.State == NoteState.Sending && now - note.At > AckSeconds)
                        {
                            note.State = NoteState.Failed;
                        }
                    }
                }
            }
        }

        // You joined or left a session. Everything from the last one is forgotten, and in a new one
        // everyone with the mod is asked to say so.
        public void LobbyChanged()
        {
            _byPlayer.Clear();
            _all.Clear();
            _nextOrder = 0;
            _hereAt = -1;
            if (_net.InLobby)
            {
                _net.Broadcast(Wire.HelloLine());
            }
        }

        // A HELLO or HERE from someone in the session.
        public void Broadcasted(ulong sender, string kind)
        {
            if (!_net.InLobby || sender == _net.Me || !_net.IsMember(sender))
            {
                return;
            }
            Known(sender);
            if (kind == Wire.Hello && _hereAt < 0)
            {
                // A moment later, so a room full of players doesn't answer in the same instant, and
                // one answer covers everyone who arrived together.
                double at = _now + 0.3 + 0.9 * _random.NextDouble();
                _hereAt = Math.Max(at, _lastHere + HereGap);
            }
        }

        // A packet sent to you alone.
        public void Packet(ulong sender, byte[] bytes, int length)
        {
            if (!_net.InLobby || sender == _net.Me || !_net.IsMember(sender) ||
                !Wire.TryReadPacket(bytes, length, out string kind, out int id, out string text))
            {
                return;
            }
            if (kind == Wire.Ack)
            {
                Conversation to = With(sender);
                Note sent = to == null ? null : to.Notes.FindLast(n => n.Mine && n.Id == id);
                if (sent != null)
                {
                    // An answer that comes after "not delivered" still counts.
                    sent.State = NoteState.Delivered;
                }
                return;
            }

            if (!Accepts(sender))
            {
                return;
            }
            // Sending a note says "I have the mod" as well as any hello.
            Conversation c = Known(sender);
            if (!c.Incoming.Allow(_now))
            {
                return;
            }
            var note = new Note { Mine = false, Id = id, Text = text, State = NoteState.Delivered, At = _now };
            Add(c, note);
            c.Unread++;
            _net.SendTo(sender, Wire.AckPacket(id));
            Arrived?.Invoke(c, note);
        }

        public void MemberLeft(ulong player)
        {
            Conversation c = With(player);
            if (c == null)
            {
                return;
            }
            c.Here = false;
            c.HasMod = false;
            FailWaiting(c);
            if (c.Notes.Count == 0)
            {
                // Nothing to keep: they drop out of the list.
                _byPlayer.Remove(player);
                _all.Remove(c);
            }
        }

        // Steam couldn't reach this player.
        public void Unreachable(ulong player)
        {
            Conversation c = With(player);
            if (c != null)
            {
                FailWaiting(c);
            }
        }

        public SendResult Send(ulong to, string text)
        {
            string clean = Wire.Clean(text);
            if (clean.Length == 0)
            {
                return SendResult.Empty;
            }
            Conversation c = With(to);
            if (c == null || !c.CanSend || !_net.InLobby)
            {
                return SendResult.Gone;
            }
            if (!_outgoing.Allow(_now))
            {
                return SendResult.TooFast;
            }
            var note = new Note { Mine = true, Id = c.NextId++, Text = clean, State = NoteState.Sending, At = _now };
            Add(c, note);
            if (!_net.SendTo(to, Wire.MsgPacket(note.Id, clean)))
            {
                note.State = NoteState.Failed;
                return SendResult.Failed;
            }
            return SendResult.Sent;
        }

        // You've seen this conversation's notes.
        public void Read(Conversation c)
        {
            c.Unread = 0;
        }

        private Conversation Known(ulong player)
        {
            if (!_byPlayer.TryGetValue(player, out Conversation c))
            {
                c = new Conversation(player, _nextOrder++);
                _byPlayer[player] = c;
                _all.Add(c);
            }
            c.HasMod = true;
            c.Here = true;
            return c;
        }

        private static void Add(Conversation c, Note note)
        {
            c.Notes.Add(note);
            if (c.Notes.Count > MaxNotesKept)
            {
                c.Notes.RemoveAt(0);
            }
        }

        private static void FailWaiting(Conversation c)
        {
            foreach (Note note in c.Notes)
            {
                if (note.Mine && note.State == NoteState.Sending)
                {
                    note.State = NoteState.Failed;
                }
            }
        }
    }
}
