using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BubbleShell
{
    // netgraph, netlog: the network traffic as a graph, and as a list of calls.
    internal static class NetCommands
    {
        private const string Group = ErrorCommands.Group;
        private const float FeedSeconds = 0.5f;
        private const int FeedLines = 8;
        private const int TopLines = 15;

        private static bool _feeding;
        private static readonly NetTally Feed = new NetTally();

        public static void Register(Shell shell)
        {
            shell.Register(new Command
            {
                Name = "netgraph",
                Group = Group,
                Usage = "netgraph [on|off]",
                Help = "A little graph in the top-left corner: ping, connection quality, and the data coming in (teal, up) " +
                       "and going out (lilac, down) over the last 30 seconds. The peach line is ping.",
                Run = Graph,
                Complete = (s, a, i) => i == 0 ? new[] { "on", "off" } : null,
            });
            shell.Register(new Command
            {
                Name = "netlog",
                Group = Group,
                Usage = "netlog [on|off|top [seconds]|only <word>|hide <word>|all]",
                Help = "Shows the game's network calls as they come and go: name, who sent it, how many, how big. Never " +
                       "what's in them. Ctrl+C or netlog off stops it. netlog top counts for 5 seconds and shows the biggest. " +
                       "netlog only chat keeps the names with that word, netlog hide anim drops them, netlog all shows " +
                       "everything again.",
                Run = Log,
                Complete = (s, a, i) => i == 0 ? new[] { "on", "off", "top", "only", "hide", "all" } : null,
            });
        }

        private static IEnumerator Graph(Shell shell, Args args)
        {
            bool on = args.Count == 0 ? !NetGraph.On : args.Is(0, "on", "1", "true", "yes");
            NetGraph.Set(on);
            shell.Print(on ? "The network graph is on (top-left)." : "The network graph is off.");
            return null;
        }

        private static IEnumerator Log(Shell shell, Args args)
        {
            if (args.Is(0, "only", "hide") && args.Count < 2)
            {
                shell.Warn($"Which word? netlog {args[0]} <word>");
                return null;
            }
            if (args.Is(0, "only"))
            {
                Feed.Only = args.Rest(1);
                shell.Print($"netlog shows only names with {Feed.Only} in them.");
                return null;
            }
            if (args.Is(0, "hide"))
            {
                Feed.Hidden.Add(args.Rest(1));
                shell.Print($"netlog hides names with {string.Join(" or ", Feed.Hidden)} in them.");
                return null;
            }
            if (args.Is(0, "all"))
            {
                Feed.Only = null;
                Feed.Hidden.Clear();
                shell.Print("netlog shows every name again.");
                return null;
            }
            if (args.Is(0, "top"))
            {
                float seconds = 5f;
                if (args.Count > 1 && (!float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out seconds) ||
                                       seconds < 1f || seconds > 60f))
                {
                    shell.Warn("How long? From 1 to 60 seconds: netlog top 10");
                    return null;
                }
                return Connected(shell) ? Top(shell, seconds) : null;
            }
            bool on = args.Count == 0 ? !_feeding : args.Is(0, "on", "1", "true", "yes");
            if (!on && args.Count > 0 && !args.Is(0, "off", "0", "false", "no"))
            {
                shell.Warn("Usage: netlog [on|off|top [seconds]|only <word>|hide <word>|all]");
                return null;
            }
            if (!on)
            {
                shell.Print(_feeding ? "netlog is off." : "netlog is already off.");
                _feeding = false;
                return null;
            }
            if (_feeding)
            {
                shell.Hint("netlog is already on.");
                return null;
            }
            return Connected(shell) ? RunFeed(shell) : null;
        }

        private static bool Connected(Shell shell)
        {
            if (Game.Ticks != null && Game.InWorld)
            {
                return true;
            }
            shell.Warn("You're not in a session.");
            return false;
        }

        // Runs until netlog off, Ctrl+C or leaving the world. Stopping it any way ends in the finally.
        private static IEnumerator RunFeed(Shell shell)
        {
            void Count(bool outgoing, string name, ulong sender, int bytes) => Feed.Add(outgoing, name, sender, bytes);

            Feed.Take();
            _feeding = true;
            NetWatch.StartCalls(Count);
            try
            {
                shell.Print("netlog is on. Ctrl+C or netlog off stops it.");
                while (_feeding && Game.InWorld)
                {
                    yield return FeedSeconds;
                    List<NetTally.Line> lines = Feed.Take();
                    if (!_feeding)
                    {
                        break;
                    }
                    Dictionary<ulong, string> names = lines.Count > 0 ? Game.NamesByNetId() : null;
                    foreach (NetTally.Line line in lines.Take(FeedLines))
                    {
                        PrintLine(shell, line, names, null);
                    }
                    if (lines.Count > FeedLines)
                    {
                        shell.Hint($"     ...and {lines.Count - FeedLines} smaller ones");
                    }
                }
            }
            finally
            {
                NetWatch.StopCalls(Count);
                _feeding = false;
            }
        }

        private static IEnumerator Top(Shell shell, float seconds)
        {
            var tally = new NetTally();
            void Count(bool outgoing, string name, ulong sender, int bytes) => tally.Add(outgoing, name, 0, bytes);

            NetWatch.StartCalls(Count);
            NetWatch.StartTraffic();
            long before = NetWatch.BytesIn + NetWatch.BytesOut;
            try
            {
                shell.Hint($"Counting for {seconds:0} seconds...");
                yield return seconds;
            }
            finally
            {
                NetWatch.StopCalls(Count);
                NetWatch.StopTraffic();
            }
            long all = NetWatch.BytesIn + NetWatch.BytesOut - before;
            List<NetTally.Line> lines = tally.Take();
            if (lines.Count == 0)
            {
                shell.Print("No calls at all.");
            }
            foreach (NetTally.Line line in lines.Take(TopLines))
            {
                PrintLine(shell, line, null, seconds);
            }
            if (lines.Count > TopLines)
            {
                shell.Hint($"     ...and {lines.Count - TopLines} smaller ones");
            }
            shell.Hint($"All traffic: {NetTally.Size(all / seconds)} a second, calls {NetTally.Size(lines.Sum(l => l.Bytes) / seconds)} of it. " +
                       "The rest is movement, joining and the shared clock.");
        }

        // names: who sent it, for the feed. seconds: for rates instead of counts.
        private static void PrintLine(Shell shell, NetTally.Line line, Dictionary<ulong, string> names, float? seconds)
        {
            string count = seconds != null ? $"{line.Calls / seconds.Value:0.0}/s" : $"x{line.Calls}";
            string size = NetTally.Size(seconds != null ? line.Bytes / seconds.Value : line.Bytes) + (seconds != null ? "/s" : "");
            string text = Shell.Colored(line.Out ? Shell.DimColor : Shell.BrightColor, line.Out ? "out  " : "in   ") +
                          Shell.Colored(Shell.TextColor, Shell.Escape($"{line.Name,-34} {count,7} {size,10}"));
            if (!line.Out && names != null)
            {
                text += "  " + (line.Sender == 0 ? Shell.Colored(Shell.DimColor, "the host's game")
                    : names.TryGetValue(line.Sender, out string name) ? name
                    : Shell.Colored(Shell.DimColor, $"player {line.Sender}"));
            }
            shell.PrintRich(text);
        }
    }
}
