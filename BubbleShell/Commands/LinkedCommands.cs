using System;
using System.Collections;
using OnTogetherMods.Shared;

namespace BubbleShell
{
    // Commands other mods add through Shared/ShellLink.cs (outfit, spot, swarm...). They're picked up
    // whenever something is added, since mods load in any order, and a mod that's swapped for a new
    // build adds its commands again. A name that's already a Bubble Shell command is left out.
    internal static class LinkedCommands
    {
        private static int _seen = -1;
        private static int _added = -1;

        public static void Sync(Shell shell)
        {
            Hashtable table = ShellLink.Table();
            int added = ShellLink.AddedCount;
            if (table.Count == _seen && added == _added)
            {
                return;
            }
            _seen = table.Count;
            _added = added;
            foreach (DictionaryEntry pair in table)
            {
                if (!(pair.Key is string name) || !(pair.Value is object[] entry) || entry.Length < ShellLink.Size ||
                    !(entry[ShellLink.RunIndex] is Func<string[], string>))
                {
                    continue;
                }
                Command existing = shell.Find(name);
                if (existing != null)
                {
                    if (existing.Group == (entry[ShellLink.ModIndex] as string))
                    {
                        existing.Usage = entry[ShellLink.UsageIndex] as string ?? name;
                        existing.Help = entry[ShellLink.HelpIndex] as string ?? "";
                    }
                    else
                    {
                        Plugin.Log.LogWarning($"{entry[ShellLink.ModIndex]} adds a command called {name}, but Bubble Shell has one already, so it's left out.");
                    }
                    continue;
                }
                shell.Register(new Command
                {
                    Name = name,
                    Group = entry[ShellLink.ModIndex] as string ?? "Mods",
                    Usage = entry[ShellLink.UsageIndex] as string ?? name,
                    Help = entry[ShellLink.HelpIndex] as string ?? "",
                    Run = (s, a) =>
                    {
                        // Looked up when it's used, so it's always the running copy's.
                        if (Entry(name)?[ShellLink.RunIndex] is Func<string[], string> run)
                        {
                            Show(s, run(Words(a)));
                        }
                        return null;
                    },
                    Complete = (s, a, i) => (Entry(name)?[ShellLink.CompleteIndex] as Func<string[], int, string[]>)?.Invoke(Words(a), i),
                });
            }
        }

        private static object[] Entry(string name)
        {
            return ShellLink.Table()[name] is object[] entry && entry.Length >= ShellLink.Size ? entry : null;
        }

        private static string[] Words(Args args)
        {
            var words = new string[args.Count];
            for (int i = 0; i < words.Length; i++)
            {
                words[i] = args[i];
            }
            return words;
        }

        // What the mod sent back: "! " lines are warnings, "~ " lines hints, the rest plain text.
        private static void Show(Shell shell, string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return;
            }
            foreach (string line in text.Replace("\r", "").Split('\n'))
            {
                if (line.StartsWith("! ", StringComparison.Ordinal))
                {
                    shell.Warn(line.Substring(2));
                }
                else if (line.StartsWith("~ ", StringComparison.Ordinal))
                {
                    shell.Hint(line.Substring(2));
                }
                else
                {
                    shell.Print(line);
                }
            }
        }
    }
}
