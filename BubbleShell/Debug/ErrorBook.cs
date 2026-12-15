using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace BubbleShell
{
    // One kind of error: the same message from the same place counts up instead of filling the list.
    internal sealed class ErrorEntry
    {
        public int Id;          // the number shown, and typed in "errors 3"
        public long Mark;       // when it last happened, in errors (see ErrorBook.Total)
        public int Count;
        public DateTime First;
        public DateTime Last;
        public string Source;   // who logged it: a mod's name, or "Unity Log" for the game and Unity
        public string Message;  // the first line
        public string Full;     // all of it, with the stack trace if there was one
    }

    // Every error since the game started, for the errors command and the test bench. Working out which
    // mod an error came from waits until somebody asks, so noting one stays cheap.
    // No Unity in here, so it can be tested outside the game.
    internal sealed class ErrorBook
    {
        public const string UnitySource = "Unity Log";
        private const int MaxKinds = 100;
        private const int MaxText = 6000;

        private static readonly Regex Digits = new Regex(@"\d+");
        private static readonly Regex Wrapper = new Regex(@"^\(wrapper [^)]*\)\s*");
        private static readonly Regex Patched = new Regex(@"DMD<([^>]*?)::([^>]*)>");
        private static readonly Regex Generics = new Regex(@"`\d+|\[[^\]]*\]");
        // "in C:\Users\somebody\dev\Mod\File.cs:12": only the file's name is kept, so copying an error
        // never gives away a user name.
        private static readonly Regex SourcePath = new Regex(@"(?<= in )(?:[A-Za-z]:)?[\\/][^\r\n]*[\\/](?=[^\\/\r\n]+$)", RegexOptions.Multiline);

        private readonly object _lock = new object();
        private readonly Dictionary<string, ErrorEntry> _byKey = new Dictionary<string, ErrorEntry>();
        private int _lastId;

        // A class's full name -> the mod it belongs to, or null (the game fills this in).
        public Func<string, string> ModOf = type => null;
        // "Class.Method" of the game -> the mods that change it.
        public Func<string, string, IEnumerable<string>> ChangedBy = (type, method) => Enumerable.Empty<string>();

        // How many errors so far. Goes up by one each time, so "since when" is just a number.
        public long Total { get; private set; }

        public void Add(string source, string text, DateTime now)
        {
            text = SourcePath.Replace((text ?? "").Replace("\r", "").Trim(), "");
            if (text.Length == 0)
            {
                return;
            }
            if (text.Length > MaxText)
            {
                text = text.Substring(0, MaxText) + "\n...";
            }
            int end = text.IndexOf('\n');
            string message = end < 0 ? text : text.Substring(0, end).TrimEnd();
            if (message.StartsWith("System.", StringComparison.Ordinal))
            {
                message = message.Substring("System.".Length);
            }
            // Numbers in the message (positions, ids) don't make it another kind of error.
            Frame first = Frames(text).FirstOrDefault();
            string key = source + "\n" + Digits.Replace(message, "#") + "\n" + first?.Type + "." + first?.Method;

            lock (_lock)
            {
                Total++;
                if (!_byKey.TryGetValue(key, out ErrorEntry entry))
                {
                    if (_byKey.Count >= MaxKinds)
                    {
                        _byKey.Remove(_byKey.OrderBy(p => p.Value.Mark).First().Key);
                    }
                    entry = new ErrorEntry { Id = ++_lastId, First = now, Source = source ?? "" };
                    _byKey[key] = entry;
                }
                entry.Count++;
                entry.Mark = Total;
                entry.Last = now;
                entry.Message = message;
                entry.Full = text;
            }
        }

        // Every kind, the newest last. since: only those that happened after that many errors.
        public List<ErrorEntry> List(long since = 0)
        {
            lock (_lock)
            {
                return _byKey.Values.Where(e => e.Mark > since).OrderBy(e => e.Mark).ToList();
            }
        }

        public ErrorEntry Find(int id)
        {
            lock (_lock)
            {
                return _byKey.Values.FirstOrDefault(e => e.Id == id);
            }
        }

        public void Clear()
        {
            lock (_lock)
            {
                _byKey.Clear();
                _lastId = 0;
            }
        }

        // ---- Whose is it ----

        // A guess at where an error came from: the mod that logged it, else the first mod in the stack
        // trace, else the game (and which mods change the code it happened in, since they may be why).
        public string Blame(ErrorEntry entry)
        {
            if (entry.Source.Length > 0 && entry.Source != UnitySource)
            {
                return entry.Source;
            }
            List<Frame> frames = Frames(entry.Full).ToList();
            foreach (Frame frame in frames)
            {
                string mod = ModOf(frame.Type);
                if (mod != null)
                {
                    return mod;
                }
            }
            foreach (Frame frame in frames)
            {
                List<string> mods = ChangedBy(frame.Type, frame.Method).Distinct().ToList();
                if (mods.Count > 0)
                {
                    return "the game, in code changed by " + string.Join(", ", mods);
                }
            }
            return "the game";
        }

        // Where it happened, as Class.Method, or null without a stack trace.
        public static string Where(ErrorEntry entry)
        {
            Frame frame = Frames(entry.Full).FirstOrDefault(f => !IsEngine(f.Type)) ?? Frames(entry.Full).FirstOrDefault();
            return frame != null ? frame.Type + "." + frame.Method : null;
        }

        private static bool IsEngine(string type) =>
            type.StartsWith("UnityEngine.", StringComparison.Ordinal) || type.StartsWith("System.", StringComparison.Ordinal);

        internal sealed class Frame
        {
            public string Type;
            public string Method;
        }

        // The calls in a stack trace, the innermost first. Reads .NET's ("  at A.B.C (...)") and Unity's
        // ("A.B.C (...) (at <...>:0)" and "A.B:C (...)"), and methods Harmony has rebuilt
        // ("(wrapper dynamic-method) A.DMD<A::C> (A)").
        internal static IEnumerable<Frame> Frames(string text)
        {
            string[] lines = (text ?? "").Split('\n');
            for (int i = 1; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.StartsWith("at ", StringComparison.Ordinal))
                {
                    line = line.Substring(3).TrimStart();
                }
                line = Wrapper.Replace(line, "");
                int open = line.IndexOf('(');
                if (open <= 0)
                {
                    continue;
                }
                Match patched = Patched.Match(line);
                if (patched.Success)
                {
                    yield return new Frame { Type = patched.Groups[1].Value, Method = patched.Groups[2].Value };
                    continue;
                }
                string call = Generics.Replace(line.Substring(0, open), "").Trim();
                if (call.IndexOf(' ') >= 0)
                {
                    continue;   // a sentence with brackets in it, not a call
                }
                int split = call.LastIndexOf(':');
                if (split < 0)
                {
                    split = call.LastIndexOf('.');
                    // Constructors: "A.B..ctor".
                    if (split > 0 && call[split - 1] == '.')
                    {
                        split--;
                    }
                }
                if (split <= 0 || split >= call.Length - 1)
                {
                    continue;
                }
                yield return new Frame { Type = call.Substring(0, split), Method = call.Substring(split + 1) };
            }
        }
    }
}
