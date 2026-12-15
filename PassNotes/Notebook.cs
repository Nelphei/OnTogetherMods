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

    // Why you can't pass someone a note right now.
    internal enum CantSend
    {
        None,           // you can
        Left,           // they've left the session
        NoMod,          // they don't have Pass Notes (any more)
        Blocked,        // you've blocked them
        FriendsOnly,    // they only take notes from their Steam friends and buddies
        Nobody,         // they aren't taking notes
    }

    internal static class CantSendText
    {
        // For an empty typing box.
        public static string Hint(CantSend why)
        {
            switch (why)
            {
                case CantSend.Left:
                    return "They've left the session";
                case CantSend.NoMod:
                    return "They don't have Pass Notes now";
                case CantSend.Blocked:
                    return "You've blocked them";
                case CantSend.FriendsOnly:
                    return "They only take notes from friends";
                case CantSend.Nobody:
                    return "They aren't taking notes";
                default:
                    return "They can't get notes now";
            }
        }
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
        // Who they take notes from, as their last HELLO or HERE said (older versions don't say).
        public NotesFrom TheirSetting = NotesFrom.Anyone;
        // Since they last arrived: you've passed them a note, and they've passed you one. Whatever
        // either of you picked as NotesFrom, someone you've written to can answer.
        public bool WroteTo;
        public bool WroteMe;

        internal int NextId = 1;
        internal readonly RateLimit Incoming = new RateLimit(Notebook.TakePerWindow, Notebook.WindowSeconds);
        private readonly Notebook _book;

        public Conversation(ulong with, int order, Notebook book)
        {
            With = with;
            Order = order;
            _book = book;
        }

        public bool Blocked => _book.Blocks.Has(With);

        public CantSend Why
        {
            get
            {
                if (!Here)
                {
                    return CantSend.Left;
                }
                if (!HasMod)
                {
                    return CantSend.NoMod;
                }
                if (Blocked)
                {
                    return CantSend.Blocked;
                }
                if (WroteMe || TheirSetting == NotesFrom.Anyone)
                {
                    return CantSend.None;
                }
                if (TheirSetting == NotesFrom.FriendsAndBuddies)
                {
                    // Steam friends are friends both ways, and so are buddies.
                    return _book.IsFriend(With) ? CantSend.None : CantSend.FriendsOnly;
                }
                return CantSend.Nobody;
            }
        }

        public bool CanSend => Why == CantSend.None;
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
        Blocked,    // you've blocked them
        Closed,     // they don't take notes from you (their NotesFrom setting)
        Failed,     // Steam wouldn't take it
    }

    // Everything Pass Notes knows in this session: who has the mod, and the notes passed with each
    // of them. None of that is ever written to disk, and all of it is forgotten when you leave the
    // session. The block list (Blocks) is the one thing kept, and NotesHost saves it. No Unity or
    // Steam in here, so it can be checked outside the game.
    //
    // Whose notes are taken: never a blocked player's, or one you've muted or ignored in the game's
    // player list. Otherwise it goes by your NotesFrom setting (Setting): anyone; only Steam friends
    // and buddies; or nobody. Either way someone you've passed a note to since they arrived can
    // answer it. A note that isn't taken is dropped without an answer, so the sender's game shows
    // "not delivered" and never learns why. Your setting goes out with HELLO and HERE, so the others'
    // games can say "only takes notes from friends" before anyone writes.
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

        // True for a player you've muted or ignored in the game's player list: their notes are
        // dropped like a blocked player's.
        public Func<ulong, bool> Muted = _ => false;

        // True for your Steam friends and Buddy Up buddies (for the FriendsAndBuddies setting, yours
        // and theirs).
        public Func<ulong, bool> IsFriend = _ => false;

        // Players whose notes you never take, and who can't be written to. Kept between sessions.
        public readonly Blocks Blocks = new Blocks();

        // Who you take notes from (the NotesFrom setting). Change it with SetSetting.
        public NotesFrom Setting { get; private set; } = NotesFrom.Anyone;

        // A note arrived.
        public event Action<Conversation, Note> Arrived;

        // A note wasn't taken: who from, and why (for the log; never the note).
        public event Action<ulong, string> Dropped;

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
                    _net.Broadcast(Wire.HereLine(Setting));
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
                _net.Broadcast(Wire.HelloLine(Setting));
            }
        }

        // Who you take notes from. A change is told to the others with a HERE.
        public void SetSetting(NotesFrom setting)
        {
            if (setting == Setting)
            {
                return;
            }
            Setting = setting;
            if (_net.InLobby && _hereAt < 0)
            {
                // Soon, but never closer to the last HERE than the usual gap, so clicking through
                // the choices sends one or two lines, not one per click.
                _hereAt = Math.Max(_now + 0.5, _lastHere + HereGap);
            }
        }

        // A HELLO or HERE from someone in the session, with who they take notes from.
        public void Broadcasted(ulong sender, string kind, NotesFrom theirSetting)
        {
            if (!_net.InLobby || sender == _net.Me || !_net.IsMember(sender))
            {
                return;
            }
            Known(sender).TheirSetting = theirSetting;
            if (kind == Wire.Hello && _hereAt < 0)
            {
                // A moment later, so a room full of players doesn't answer in the same instant, and
                // one answer covers everyone who arrived together.
                double at = _now + 0.3 + 0.9 * _random.NextDouble();
                _hereAt = Math.Max(at, _lastHere + HereGap);
            }
        }

        // Would a note from this player be taken right now? (See the top of the class.)
        public bool Takes(ulong sender)
        {
            return WhyNotTaken(sender) == null;
        }

        // Null if a note from this player would be taken, else why not (for the log).
        private string WhyNotTaken(ulong sender)
        {
            if (Blocks.Has(sender))
            {
                return "blocked";
            }
            if (Muted(sender))
            {
                return "muted or ignored in the game's player list";
            }
            Conversation c = With(sender);
            if (Setting == NotesFrom.Anyone || (c != null && c.WroteTo))
            {
                return null;
            }
            if (Setting == NotesFrom.FriendsAndBuddies)
            {
                return IsFriend(sender) ? null : "not a Steam friend or buddy";
            }
            return "taking notes from nobody";
        }

        // Their notes stop reaching you and you can't write to them, from now until you unblock them,
        // in every session. They aren't told. Name is how to show them in the list of blocked players.
        public void Block(ulong player, string name)
        {
            if (player == 0 || player == _net.Me)
            {
                return;
            }
            Blocks.Add(player, name);
            Conversation c = With(player);
            if (c != null)
            {
                c.Unread = 0;
            }
        }

        public void Unblock(ulong player)
        {
            Blocks.Remove(player);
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

            string refused = WhyNotTaken(sender);
            if (refused != null)
            {
                Dropped?.Invoke(sender, refused);
                return;
            }
            // Sending a note says "I have the mod" as well as any hello.
            Conversation c = Known(sender);
            if (!c.Incoming.Allow(_now))
            {
                Dropped?.Invoke(sender, "too many notes at once");
                return;
            }
            var note = new Note { Mine = false, Id = id, Text = text, State = NoteState.Delivered, At = _now };
            Add(c, note);
            c.Unread++;
            c.WroteMe = true;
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
            // Their game forgets everything when they leave, so if they come back, neither of you
            // has written to the other yet, and their setting comes with their hello.
            c.WroteTo = false;
            c.WroteMe = false;
            c.TheirSetting = NotesFrom.Anyone;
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
            if (c == null || !_net.InLobby)
            {
                return SendResult.Gone;
            }
            switch (c.Why)
            {
                case CantSend.Left:
                case CantSend.NoMod:
                    return SendResult.Gone;
                case CantSend.Blocked:
                    return SendResult.Blocked;
                case CantSend.FriendsOnly:
                case CantSend.Nobody:
                    return SendResult.Closed;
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
            // They can answer now, whatever your setting says.
            c.WroteTo = true;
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
                c = new Conversation(player, _nextOrder++, this);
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
