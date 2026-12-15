using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PassNotes
{
    // Who may pass you notes: your NotesFrom setting, which HELLO and HERE tell the others.
    internal enum NotesFrom
    {
        Anyone,             // everyone in the session who has the mod
        FriendsAndBuddies,  // your Steam friends and your Buddy Up buddies
        Nobody,
    }

    // What Pass Notes sends, as text. No Unity or Steam in here, so it can be checked outside the game.
    //
    // To everyone in the session with the mod (Steam lobby chat, ASCII):
    //   OTPN1 HELLO <version> <from>   "I've just arrived and have Pass Notes"; everyone with it answers
    //   OTPN1 HERE <version> <from>    "so do I", and again whenever <from> changes
    // <from> says who may pass you notes: anyone, friends or nobody. Version 1 didn't send it, and
    // a missing or unknown word counts as anyone. It only spares the others writing notes that
    // won't arrive: each game decides for itself which notes it takes.
    //
    // To one player (Steam's player-to-player messages, UTF-8), which nobody else gets:
    //   OTPN1 MSG <id> <text>     a note; the id counts up per sender
    //   OTPN1 ACK <id>            "your note <id> arrived and is on my screen"
    internal static class Wire
    {
        public const string Tag = "OTPN1";
        public const int Version = 2;

        // A note's longest text, in letters (the game's chat stops at 250). There has to be some
        // limit, since any player with the mod can pass you a note and their game can't be trusted.
        public const int MaxLetters = 1000;
        // No honest packet is bigger: the header plus MaxLetters letters of up to 4 bytes each.
        public const int MaxPacketBytes = 32 + 4 * MaxLetters;

        public const string Hello = "HELLO";
        public const string Here = "HERE";
        public const string Msg = "MSG";
        public const string Ack = "ACK";

        private const string FromAnyone = "anyone";
        private const string FromFriends = "friends";
        private const string FromNobody = "nobody";

        public static string HelloLine(NotesFrom from) => $"{Tag} {Hello} {Version} {Word(from)}";

        public static string HereLine(NotesFrom from) => $"{Tag} {Here} {Version} {Word(from)}";

        private static string Word(NotesFrom from)
        {
            return from == NotesFrom.FriendsAndBuddies ? FromFriends : from == NotesFrom.Nobody ? FromNobody : FromAnyone;
        }

        public static byte[] MsgPacket(int id, string text)
        {
            return Encoding.UTF8.GetBytes($"{Tag} {Msg} {id.ToString(CultureInfo.InvariantCulture)} {text}");
        }

        public static byte[] AckPacket(int id)
        {
            return Encoding.UTF8.GetBytes($"{Tag} {Ack} {id.ToString(CultureInfo.InvariantCulture)}");
        }

        // A lobby chat line of ours: HELLO or HERE. False for anything else.
        public static bool TryReadBroadcast(byte[] bytes, int length, out string kind)
        {
            return TryReadBroadcast(bytes, length, out kind, out _);
        }

        // The same, with who the sender takes notes from (anyone, if they didn't say).
        public static bool TryReadBroadcast(byte[] bytes, int length, out string kind, out NotesFrom from)
        {
            kind = null;
            from = NotesFrom.Anyone;
            if (bytes == null || length <= 0 || length > 64)
            {
                return false;
            }
            string[] words = Encoding.ASCII.GetString(bytes, 0, length).TrimEnd('\0').Split(' ');
            if (words.Length < 2 || words[0] != Tag || (words[1] != Hello && words[1] != Here))
            {
                return false;
            }
            kind = words[1];
            if (words.Length >= 4)
            {
                from = words[3] == FromFriends ? NotesFrom.FriendsAndBuddies
                    : words[3] == FromNobody ? NotesFrom.Nobody
                    : NotesFrom.Anyone;
            }
            return true;
        }

        // A packet from one player: MSG (id and cleaned text) or ACK (id). False for anything else,
        // so other mods' packets and nonsense are dropped.
        public static bool TryReadPacket(byte[] bytes, int length, out string kind, out int id, out string text)
        {
            kind = null;
            id = 0;
            text = null;
            if (bytes == null || length <= 0 || length > MaxPacketBytes || length > bytes.Length)
            {
                return false;
            }
            // Bytes that aren't UTF-8 come out as the "unknown letter" mark, never as an error.
            string[] words = Encoding.UTF8.GetString(bytes, 0, length).Split(new[] { ' ' }, 4);
            if (words.Length < 3 || words[0] != Tag ||
                !int.TryParse(words[2], NumberStyles.None, CultureInfo.InvariantCulture, out id) || id <= 0)
            {
                return false;
            }
            if (words[1] == Ack)
            {
                kind = Ack;
                return words.Length == 3;
            }
            if (words[1] != Msg || words.Length < 4)
            {
                return false;
            }
            text = Clean(words[3]);
            kind = Msg;
            return text.Length > 0;
        }

        // The invisible marks that flip the writing direction of the rest of a line
        // (U+202A to U+202E and U+2066 to U+2069).
        private static bool IsDirectionMark(char c)
        {
            return (c >= 0x202A && c <= 0x202E) || (c >= 0x2066 && c <= 0x2069);
        }

        // A note's text as it's sent and shown: one line, no control characters, no spaces at the
        // ends, and never longer than MaxLetters (without cutting a two-part letter in half).
        public static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "";
            }
            var clean = new StringBuilder(Math.Min(text.Length, MaxLetters));
            foreach (char c in text)
            {
                // Line breaks and tabs become spaces. Other control characters, and the marks that
                // flip the writing direction of the rest of a line, are left out.
                if (c == '\n' || c == '\r' || c == '\t')
                {
                    clean.Append(' ');
                }
                else if (!char.IsControl(c) && !IsDirectionMark(c))
                {
                    clean.Append(c);
                }
            }
            string trimmed = clean.ToString().Trim();
            if (trimmed.Length > MaxLetters)
            {
                int cut = MaxLetters;
                if (char.IsHighSurrogate(trimmed[cut - 1]))
                {
                    cut--;
                }
                trimmed = trimmed.Substring(0, cut).TrimEnd();
            }
            return trimmed;
        }
    }

    // "No more than this many in this many seconds", for notes sent and notes taken from one player.
    internal sealed class RateLimit
    {
        private readonly int _count;
        private readonly double _seconds;
        private readonly Queue<double> _times = new Queue<double>();

        public RateLimit(int count, double seconds)
        {
            _count = count;
            _seconds = seconds;
        }

        // True, and counted, if one more is allowed now.
        public bool Allow(double now)
        {
            while (_times.Count > 0 && now - _times.Peek() >= _seconds)
            {
                _times.Dequeue();
            }
            if (_times.Count >= _count)
            {
                return false;
            }
            _times.Enqueue(now);
            return true;
        }

        // How long until one more is allowed (0 if it is now).
        public double Wait(double now)
        {
            while (_times.Count > 0 && now - _times.Peek() >= _seconds)
            {
                _times.Dequeue();
            }
            return _times.Count < _count ? 0 : _seconds - (now - _times.Peek());
        }
    }
}
