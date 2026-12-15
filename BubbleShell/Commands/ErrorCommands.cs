using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace BubbleShell
{
    // errors: what went wrong since the game started, and whose it probably is.
    // No Unity in here (tested outside the game).
    internal static class ErrorCommands
    {
        public const string Group = "Debug";
        private const int Listed = 12;
        private const int DetailLines = 30;

        // Puts text on the clipboard (the game fills this in).
        public static Action<string> Copy;

        public static void Register(Shell shell, ErrorBook book)
        {
            shell.Register(new Command
            {
                Name = "errors",
                Group = Group,
                Usage = "errors [number|copy [number]|clear]",
                Help = "Errors since the game started, with a guess at which mod each came from. The same error " +
                       "counts up (x12) instead of filling the list. errors 3 shows all of number 3, errors copy 3 " +
                       "puts it on the clipboard (errors copy takes them all), errors clear forgets them.",
                Run = (s, a) =>
                {
                    Errors(s, a, book);
                    return null;
                },
                Complete = (s, a, i) => i == 0 ? new[] { "copy", "clear" } : null,
            });
        }

        private static void Errors(Shell shell, Args args, ErrorBook book)
        {
            if (args.Count == 0)
            {
                List(shell, book);
            }
            else if (args.Is(0, "clear"))
            {
                book.Clear();
                shell.Print("Forgot every error so far.");
            }
            else if (args.Is(0, "copy"))
            {
                List<ErrorEntry> errors = book.List();
                if (args.Count > 1)
                {
                    errors = int.TryParse(args[1], out int id) ? errors.Where(e => e.Id == id).ToList() : new List<ErrorEntry>();
                }
                if (errors.Count == 0)
                {
                    shell.Warn(args.Count > 1 ? $"There's no error {args[1]}. errors lists them." : "No errors to copy. Nice.");
                    return;
                }
                Copy?.Invoke(string.Join("\n\n", errors.Select(e => Header(e, book) + "\n" + e.Full)) + "\n");
                shell.Print(errors.Count == 1 ? $"Error {errors[0].Id} is on the clipboard." : $"{errors.Count} errors are on the clipboard.");
            }
            else if (int.TryParse(args[0], out int number))
            {
                ErrorEntry error = book.Find(number);
                if (error == null)
                {
                    shell.Warn($"There's no error {number}. errors lists them.");
                    return;
                }
                shell.Print(Header(error, book));
                string[] lines = error.Full.Split('\n');
                foreach (string line in lines.Take(DetailLines))
                {
                    shell.Print("  " + line.TrimEnd(), LineKind.Error);
                }
                if (lines.Length > DetailLines)
                {
                    shell.Hint($"  ...and {lines.Length - DetailLines} more lines (errors copy {number} takes them all)");
                }
            }
            else
            {
                shell.Warn("Usage: errors [number|copy [number]|clear]");
            }
        }

        private static string Header(ErrorEntry error, ErrorBook book)
        {
            string where = ErrorBook.Where(error);
            return $"Error {error.Id}, from {book.Blame(error)}" + (where != null ? $", at {where}" : "") +
                   $": {Times(error.Count)}, last at {error.Last:HH:mm:ss}";
        }

        private static string Times(int count) => count == 1 ? "once" : $"{count} times";

        private static void List(Shell shell, ErrorBook book)
        {
            List<ErrorEntry> errors = book.List();
            if (errors.Count == 0)
            {
                shell.Print("No errors. Nice.");
                return;
            }
            if (errors.Count > Listed)
            {
                shell.Hint($"(the newest {Listed} of {errors.Count} kinds)");
            }
            foreach (ErrorEntry error in errors.Skip(Math.Max(0, errors.Count - Listed)))
            {
                string start = $"{error.Id,3}  {"x" + error.Count,-5} {Ago(DateTime.Now - error.Last),-8} ";
                shell.PrintRich(Shell.Colored(Shell.DimColor, Shell.Escape(start)) +
                                Shell.Colored(Shell.WarnColor, Shell.Escape(book.Blame(error))));
                shell.Print("       " + Cut(error.Message, Math.Max(20, shell.Columns - 8)), LineKind.Error);
            }
            shell.Hint("Newest last. errors <number> shows all of one, errors copy <number> copies it.");
        }

        private static string Cut(string text, int length) => text.Length <= length ? text : text.Substring(0, length - 3) + "...";

        private static string Ago(TimeSpan time)
        {
            return time.TotalSeconds < 60 ? $"{Math.Max(0, time.TotalSeconds):0} s"
                : time.TotalMinutes < 60 ? $"{time.TotalMinutes:0} min"
                : $"{time.TotalHours:0} h";
        }

        // One line for each kind of error after `since`, for the test bench's results.
        public static List<string> Since(ErrorBook book, long since)
        {
            return book.List(since)
                .Select(e => $"{book.Blame(e)}: {e.Message}" + (ErrorBook.Where(e) is string where ? $" (at {where})" : ""))
                .ToList();
        }
    }
}
