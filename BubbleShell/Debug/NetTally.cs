using System;
using System.Collections.Generic;
using System.Linq;

namespace BubbleShell
{
    // Network calls counted by name, direction and sender, for netlog. No Unity in here.
    internal sealed class NetTally
    {
        internal sealed class Line
        {
            public bool Out;
            public string Name;
            public ulong Sender;   // 0 for calls you send
            public int Calls;
            public long Bytes;
        }

        private readonly Dictionary<(bool, string, ulong), Line> _lines = new Dictionary<(bool, string, ulong), Line>();

        // Only names with this in them; null for all.
        public string Only;
        public readonly HashSet<string> Hidden = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public void Add(bool outgoing, string name, ulong sender, int bytes)
        {
            name = name ?? "?";
            if (!Wanted(name))
            {
                return;
            }
            var key = (outgoing, name, sender);
            if (!_lines.TryGetValue(key, out Line line))
            {
                line = new Line { Out = outgoing, Name = name, Sender = sender };
                _lines[key] = line;
            }
            line.Calls++;
            line.Bytes += bytes;
        }

        private bool Wanted(string name)
        {
            if (Only != null && name.IndexOf(Only, StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }
            foreach (string hidden in Hidden)
            {
                if (name.IndexOf(hidden, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return false;
                }
            }
            return true;
        }

        // Everything counted since last time, the most bytes first.
        public List<Line> Take()
        {
            List<Line> lines = _lines.Values.OrderByDescending(l => l.Bytes).ThenBy(l => l.Name, StringComparer.Ordinal).ToList();
            _lines.Clear();
            return lines;
        }

        public static string Size(double bytes)
        {
            return bytes < 1000 ? $"{bytes:0} B" : bytes < 1000000 ? $"{bytes / 1024:0.0} KB" : $"{bytes / 1048576:0.0} MB";
        }
    }
}
