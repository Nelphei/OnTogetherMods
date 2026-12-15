using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace BubbleShell
{
    // test: goes through a checklist of things to try (see TestBench). No Unity in here (tested outside
    // the game).
    internal static class TestCommands
    {
        public static void Register(Shell shell, TestBench bench)
        {
            shell.Register(new Command
            {
                Name = "test",
                Group = ErrorCommands.Group,
                Usage = "test [pass|fail|skip [note]|back|list [word]|number]",
                Help = "Goes through a checklist of things to try. test shows the next one; test pass, test fail <what " +
                       "happened> or test skip marks it and shows the one after. test back takes the last one back, test " +
                       "list shows them all, test 7 goes to number 7. The list is tests.txt in BepInEx/config/BubbleShell " +
                       "(# for a heading, - for a check), and the results go in test-results.json beside it, with any " +
                       "errors that happened meanwhile.",
                Run = (s, a) =>
                {
                    Test(s, a, bench);
                    return null;
                },
                Complete = (s, a, i) => i == 0 ? new[] { "pass", "fail", "skip", "back", "list" } : null,
            });
        }

        private static void Test(Shell shell, Args args, TestBench bench)
        {
            string warning = bench.Load();
            if (warning != null)
            {
                shell.Warn(warning);
            }
            if (bench.Checks.Count == 0)
            {
                shell.Print("There's no checklist yet.");
                shell.Hint($"Put one in {TestBench.ListFile} in BepInEx/config/BubbleShell: a line starting with # is a heading, one starting with - is something to try.");
                return;
            }

            if (args.Count == 0)
            {
                ShowNext(shell, bench);
            }
            else if (args.Is(0, "pass", "ok", "yes"))
            {
                Mark(shell, args, bench, TestBench.Pass);
            }
            else if (args.Is(0, "fail", "no"))
            {
                Mark(shell, args, bench, TestBench.Fail);
            }
            else if (args.Is(0, "skip"))
            {
                Mark(shell, args, bench, TestBench.Skip);
            }
            else if (args.Is(0, "back", "undo"))
            {
                if (bench.Back() == null)
                {
                    shell.Warn("There's nothing to take back.");
                    return;
                }
                shell.Print("Took the last one back.");
                ShowNext(shell, bench);
            }
            else if (args.Is(0, "list"))
            {
                List(shell, args.Rest(1), bench);
            }
            else if (int.TryParse(args[0], out int number))
            {
                if (bench.Pick(number))
                {
                    ShowNext(shell, bench);
                }
                else
                {
                    shell.Warn($"There's no check {number}. The list goes from 1 to {bench.Checks.Count}.");
                }
            }
            else
            {
                shell.Warn("Usage: test [pass|fail|skip [note]|back|list [word]|number]");
            }
        }

        private static void ShowNext(Shell shell, TestBench bench)
        {
            TestCheck check = bench.Current();
            if (check == null)
            {
                int failed = bench.Count(TestBench.Fail);
                int skipped = bench.Count(TestBench.Skip);
                shell.PrintRich(Shell.Colored(Shell.BrightColor, "That's all of them!"));
                shell.Print($"{bench.Count(TestBench.Pass)} passed, {failed} failed, {skipped} skipped.");
                shell.Hint($"The results are in {TestBench.ResultsFile}. test list shows them here.");
                return;
            }
            bench.Showing(check);
            string left = bench.Left == 1 ? "the last one" : $"{bench.Left} left";
            if (bench.ResultOf(check) is TestResult before)
            {
                left = $"marked {before.Result} before";
            }
            shell.PrintRich(Shell.Colored(Shell.BrightColor, Shell.Escape($"{check.Number}. {check.Section}")) +
                            Shell.Colored(Shell.DimColor, $"  ({left})"));
            shell.Print("   " + check.Text);
            shell.Hint("   test pass, test fail <what happened>, or test skip");
        }

        private static void Mark(Shell shell, Args args, TestBench bench, string result)
        {
            TestCheck check = bench.Current();
            if (check == null || !bench.WasShown(check))
            {
                // Nothing to mark, or it hasn't been on screen yet: show it, so nothing gets marked unseen.
                ShowNext(shell, bench);
                return;
            }
            TestResult marked = bench.Mark(check, result, args.Rest(1));
            string word = result == TestBench.Pass ? "passed" : result == TestBench.Fail ? "failed" : "skipped";
            shell.Print($"{check.Number} {word}.", result == TestBench.Fail ? LineKind.Warn : LineKind.Normal);
            if (marked.Errors.Count > 0)
            {
                shell.Warn(marked.Errors.Count == 1
                    ? "An error happened meanwhile. It's noted with the result (errors shows it)."
                    : $"{marked.Errors.Count} kinds of error happened meanwhile. They're noted with the result (errors shows them).");
            }
            ShowNext(shell, bench);
        }

        private static void List(Shell shell, string word, TestBench bench)
        {
            List<TestCheck> checks = bench.Checks
                .Where(c => word.Length == 0 || (c.Section + " " + c.Text).IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)
                .ToList();
            if (checks.Count == 0)
            {
                shell.Warn($"No check has {word} in it.");
                return;
            }
            string section = null;
            foreach (TestCheck check in checks)
            {
                if (check.Section != section)
                {
                    section = check.Section;
                    shell.PrintRich(Shell.Colored(Shell.BrightColor, Shell.Escape(section)));
                }
                TestResult result = bench.ResultOf(check);
                string note = result?.Note != null ? $"  ({result.Note})" : "";
                shell.Print($"{check.Number,3}  {result?.Result ?? "",-4}  {check.Text}{note}",
                    result == null ? LineKind.Normal : result.Result == TestBench.Fail ? LineKind.Warn : LineKind.Hint);
            }
            shell.Hint($"{bench.Count(TestBench.Pass)} passed, {bench.Count(TestBench.Fail)} failed, " +
                       $"{bench.Count(TestBench.Skip)} skipped, {bench.Left} left.");
        }
    }
}
