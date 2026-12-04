using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using OnTogetherMods.Shared;

namespace RoomHop
{
    // Room Hop's commands in Bubble Shell's console, if it's installed (see Shared/ShellLink.cs):
    // rooms, hop, back and follow. They work on the same lists as the window, and a hop from the
    // console is checked and asked about the same way (HopWindow.Shell.cs).
    internal static class ShellCommands
    {
        private const int MaxLines = 20;
        private const int NameWidth = 28;

        // The sessions the last rooms command printed, by their numbers (hop 3).
        private static List<ulong> _listed = new List<ulong>();
        private static List<string> _listedNames = new List<string>();

        public static void Register()
        {
            string mod = Plugin.PluginName;
            ShellLink.Add("rooms", mod, "rooms [friends | <text>]",
                "Lists the open sessions, nearest first. rooms friends lists the ones your Steam friends are in, and " +
                "rooms cozy the ones with cozy in their name. hop <number> hops to one.",
                Rooms, (args, i) => i == 0 ? new[] { "friends" } : null);
            ShellLink.Add("hop", mod, "hop <number | name | session code>, then hop yes | no",
                "Hops to another session without leaving the game: a number from the last rooms list, part of a " +
                "session's name, or a session code. The session is looked at first and the Room Hop window asks " +
                "before you go: hop yes goes (or asks its host to let you in), hop no stays.",
                Hop, (args, i) => i == 0 ? new[] { "yes", "no" }.Concat(Known().Values).Distinct().ToArray() : null);
            ShellLink.Add("back", mod, "back",
                "Hops back to the session you were in before this one, after the same check and hop yes.",
                args => Window(out string why)?.ShellBack() ?? why);
            ShellLink.Add("follow", mod, "follow [name]",
                "Takes up Room Hop's newest note, like its Follow (or Join) button: follow goes where the last player " +
                "hopped, follow mika where Mika did. Then the same check and hop yes.",
                args => Window(out string why)?.ShellFollow(string.Join(" ", args)) ?? why,
                (args, i) => i == 0 ? HopWindow.Instance?.ShellNotes().Select(n => n.who).Where(n => n.Length > 0).Distinct().ToArray() : null);
        }

        // The window, if you're in a session; otherwise null and why not.
        private static HopWindow Window(out string why)
        {
            HopWindow window = HopWindow.Instance;
            why = window == null || !Game.InWorld ? "! Join a session first." : null;
            return why == null ? window : null;
        }

        private static Dictionary<ulong, string> Known()
        {
            HopWindow window = HopWindow.Instance;
            return window != null && Game.InWorld ? window.ShellKnownSessions() : new Dictionary<ulong, string>();
        }

        private static string Rooms(string[] args)
        {
            HopWindow window = Window(out string why);
            if (window == null)
            {
                return why;
            }
            if (!Game.SteamReady)
            {
                return "! Steam isn't ready yet.";
            }
            if (args.Length == 1 && string.Equals(args[0], "friends", StringComparison.OrdinalIgnoreCase))
            {
                return FriendRooms(window);
            }

            string needle = string.Join(" ", args).Trim();
            List<SessionInfo> sessions = window.ShellSessions(out bool looking, out float seconds);
            if (needle.Length > 0)
            {
                sessions = sessions.Where(s => s.PlainName.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0).ToList();
            }
            if (sessions.Count == 0)
            {
                return looking ? "~ Looking for sessions. Type rooms again in a moment."
                    : window.ShellSearchFailed ? "! Steam didn't answer. Type rooms again in a moment."
                    : needle.Length > 0 ? $"~ No session has {needle} in its name."
                    : "~ No public sessions right now.";
            }

            var text = new StringBuilder(needle.Length > 0 ? $"Sessions with {needle} in their name:" : "Sessions:");
            Remember(sessions.Take(MaxLines).Select(s => (s.Id, s.PlainName)));
            for (int i = 0; i < sessions.Count && i < MaxLines; i++)
            {
                text.Append('\n').Append(Line(i + 1, sessions[i], null));
            }
            if (sessions.Count > MaxLines)
            {
                text.Append($"\n~ {sessions.Count - MaxLines} more. rooms <text> narrows the list.");
            }
            text.Append(looking ? "\n~ Looking again: rooms shows the newer list in a moment."
                : $"\n~ As of {(seconds < 5f ? "just now" : $"{(int)seconds} s ago")}. hop <number> hops to one.");
            return text.ToString();
        }

        private static string FriendRooms(HopWindow window)
        {
            List<FriendSession> sessions = window.ShellFriendSessions(out bool looking);
            if (sessions.Count == 0)
            {
                return looking ? "~ Looking for your friends. Type rooms friends again in a moment."
                    : "~ None of your Steam friends are in a session right now.";
            }
            var text = new StringBuilder("Sessions your Steam friends are in:");
            Remember(sessions.Take(MaxLines).Select(s => (s.Lobby, s.Info.PlainName)));
            for (int i = 0; i < sessions.Count && i < MaxLines; i++)
            {
                FriendSession session = sessions[i];
                string friends = string.Join(", ", session.Friends.Select(f => f.Id == session.Info.Owner ? f.Name + " (host)" : f.Name));
                if (session.Lobby == window.ShellHere)
                {
                    friends += "   (you're here)";
                }
                text.Append('\n').Append(Line(i + 1, session.Info, friends));
            }
            text.Append(looking ? "\n~ Still looking: rooms friends again in a moment shows the rest."
                : "\n~ hop <number> hops to one.");
            return text.ToString();
        }

        //  "  3  Cozy Study Room              12/16  ask voice focus chill"
        private static string Line(int number, SessionInfo s, string extra)
        {
            string name = s.PlainName.Length > 0 ? s.PlainName : "(no name)";
            if (name.Length > NameWidth)
            {
                name = name.Substring(0, NameWidth - 2) + "..";
            }
            var words = new List<string>();
            if (s.Full)
            {
                words.Add("full");
            }
            if (s.Ask)
            {
                words.Add("ask");
            }
            if (s.Voice)
            {
                words.Add("voice");
            }
            words.AddRange(Game.TagNames.Where((tag, i) => s.Tags[i]));
            string players = $"{s.Members}/{s.Places}";
            string line = $"  {number,2}  {name.PadRight(NameWidth)}  {players,5}  {string.Join(" ", words)}".TrimEnd();
            return string.IsNullOrEmpty(extra) ? line : $"{line}   {extra}";
        }

        private static void Remember(IEnumerable<(ulong id, string name)> sessions)
        {
            _listed = new List<ulong>();
            _listedNames = new List<string>();
            foreach ((ulong id, string name) in sessions)
            {
                _listed.Add(id);
                _listedNames.Add(name);
            }
        }

        private static string Hop(string[] args)
        {
            HopWindow window = Window(out string why);
            if (window == null)
            {
                return why;
            }
            string typed = string.Join(" ", args).Trim();
            if (typed.Length == 0)
            {
                return "! Usage: hop <number | name | session code>. rooms lists the sessions.";
            }
            switch (typed.ToLowerInvariant())
            {
                case "yes":
                case "y":
                    return window.ShellAnswer(true);
                case "no":
                case "n":
                case "cancel":
                    return window.ShellAnswer(false);
            }

            // A number from the last list, or a session code (a much longer number).
            bool isNumber = ulong.TryParse(typed, out ulong number);
            if (isNumber && typed.Length >= 12)
            {
                return window.ShellHop(number, "");
            }
            if (isNumber && number >= 1 && number <= (ulong)_listed.Count)
            {
                return window.ShellHop(_listed[(int)number - 1], _listedNames[(int)number - 1]);
            }

            Dictionary<ulong, string> known = window.ShellKnownSessions();
            foreach (Func<string, bool> rule in new Func<string, bool>[]
                     {
                         name => string.Equals(name, typed, StringComparison.OrdinalIgnoreCase),
                         name => name.StartsWith(typed, StringComparison.OrdinalIgnoreCase),
                         name => name.IndexOf(typed, StringComparison.OrdinalIgnoreCase) >= 0,
                     })
            {
                List<KeyValuePair<ulong, string>> found = known.Where(k => rule(k.Value)).ToList();
                if (found.Count == 1)
                {
                    return window.ShellHop(found[0].Key, found[0].Value);
                }
                if (found.Count > 1)
                {
                    return $"! {found.Count} sessions match {typed}: {string.Join(", ", found.Take(5).Select(f => f.Value))}. Type more, or use its number.";
                }
            }
            if (isNumber)
            {
                return _listed.Count == 0 ? "! rooms lists the sessions first, then hop <number>."
                    : $"! Pick a session from 1 to {_listed.Count} (rooms lists them).";
            }
            return $"! No session called {typed}. rooms lists them.";
        }
    }
}
