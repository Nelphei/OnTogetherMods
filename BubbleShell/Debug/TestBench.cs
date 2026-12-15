using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace BubbleShell
{
    // Something to try in the game, from tests.txt.
    internal sealed class TestCheck
    {
        public int Number;       // its place in the list, from 1
        public string Section;   // the "# Room Hop 0.1.2" line above it
        public string Text;
    }

    // How a check went, saved in test-results.json.
    internal sealed class TestResult
    {
        public string Section;
        public string Check;
        public string Result;    // pass, fail or skip
        public string Note;
        public string When;
        public List<string> Errors = new List<string>();   // errors that happened while trying it
    }

    // A checklist to go through in the game. The list is tests.txt in the console's folder:
    //
    //   # Room Hop 0.1.2             a heading: what's being tested, with its version
    //   - Type rooms. A list shows.  a check
    //     More about it.             (indented lines belong to the check above)
    //   // a comment
    //
    // Results go in test-results.json beside it, one per check. They belong to a heading and a text, so a
    // heading with a new version in it starts fresh.
    // No Unity in here, so it can be tested outside the game.
    internal sealed class TestBench
    {
        public const string ListFile = "tests.txt";
        public const string ResultsFile = "test-results.json";
        public const string Pass = "pass";
        public const string Fail = "fail";
        public const string Skip = "skip";

        private readonly string _folder;
        private List<TestCheck> _checks = new List<TestCheck>();
        private List<TestResult> _results = new List<TestResult>();
        private DateTime _listRead;
        private bool _resultsRead;
        private string _picked;        // the key of the check picked by number, until it's marked
        private string _shown;         // the key of the check shown last: only that one can be marked
        private long _errorsBefore;
        private string _last;          // the key of the one marked last, for back

        // How many errors there have been, and what happened since then (the game fills these in).
        public Func<long> ErrorMark = () => 0;
        public Func<long, List<string>> ErrorsSince = since => new List<string>();
        public Func<DateTime> Now = () => DateTime.Now;

        public TestBench(string folder)
        {
            _folder = folder;
        }

        public IReadOnlyList<TestCheck> Checks => _checks;
        public string ListPath => Path.Combine(_folder, ListFile);
        public string ResultsPath => Path.Combine(_folder, ResultsFile);

        // Reads the list again if the file has changed, and the results the first time.
        // Returns a warning, or null.
        public string Load()
        {
            string warning = null;
            DateTime changed = File.Exists(ListPath) ? File.GetLastWriteTimeUtc(ListPath) : DateTime.MinValue;
            if (changed != _listRead)
            {
                _checks = changed == DateTime.MinValue ? new List<TestCheck>() : Parse(File.ReadAllText(ListPath));
                _listRead = changed;
            }
            if (!_resultsRead)
            {
                _resultsRead = true;
                if (File.Exists(ResultsPath))
                {
                    try
                    {
                        _results = JsonConvert.DeserializeObject<List<TestResult>>(File.ReadAllText(ResultsPath)) ?? new List<TestResult>();
                        _results.RemoveAll(r => r == null || r.Check == null);
                    }
                    catch (JsonException)
                    {
                        // Keep it for a look, and start a new one.
                        string aside = ResultsPath + ".broken";
                        File.Copy(ResultsPath, aside, true);
                        warning = $"Couldn't read {ResultsFile}, so it starts empty. The old one is now {ResultsFile}.broken.";
                    }
                }
            }
            return warning;
        }

        internal static List<TestCheck> Parse(string text)
        {
            var checks = new List<TestCheck>();
            string section = "";
            TestCheck open = null;
            foreach (string raw in (text ?? "").Replace("\r", "").Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("//", StringComparison.Ordinal))
                {
                    continue;
                }
                if (line[0] == '#')
                {
                    section = line.TrimStart('#').Trim();
                    open = null;
                }
                else if (line.StartsWith("- ", StringComparison.Ordinal))
                {
                    open = new TestCheck { Number = checks.Count + 1, Section = section, Text = line.Substring(2).Trim() };
                    checks.Add(open);
                }
                else if (open != null && char.IsWhiteSpace(raw[0]))
                {
                    open.Text += " " + line;
                }
            }
            return checks;
        }

        // The check to try now: the one picked by number, else the first without a result. Null when
        // everything has one.
        public TestCheck Current()
        {
            TestCheck picked = _picked != null ? _checks.FirstOrDefault(c => Key(c) == _picked) : null;
            return picked ?? _checks.FirstOrDefault(c => ResultOf(c) == null);
        }

        public bool Pick(int number)
        {
            TestCheck check = _checks.FirstOrDefault(c => c.Number == number);
            if (check == null)
            {
                return false;
            }
            _picked = Key(check);
            return true;
        }

        // Call when a check is put on screen: errors from here on count as happening during it.
        public void Showing(TestCheck check)
        {
            string key = Key(check);
            if (key != _shown)
            {
                _shown = key;
                _errorsBefore = ErrorMark();
            }
        }

        // True if this check has been on screen, so marking it is no accident.
        public bool WasShown(TestCheck check) => Key(check) == _shown;

        public TestResult Mark(TestCheck check, string result, string note)
        {
            var entry = new TestResult
            {
                Section = check.Section,
                Check = check.Text,
                Result = result,
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
                When = Now().ToString("yyyy-MM-dd HH:mm"),
                Errors = ErrorsSince(_errorsBefore),
            };
            _results.RemoveAll(r => Key(r) == Key(check));
            _results.Add(entry);
            _last = Key(check);
            _picked = null;
            _shown = null;
            Save();
            return entry;
        }

        // Takes the last mark back. Returns its check, or null if there's nothing to take back.
        public TestCheck Back()
        {
            TestCheck check = _last != null ? _checks.FirstOrDefault(c => Key(c) == _last) : null;
            if (check == null)
            {
                return null;
            }
            _results.RemoveAll(r => Key(r) == _last);
            _picked = _last;
            _last = null;
            _shown = null;
            Save();
            return check;
        }

        public TestResult ResultOf(TestCheck check) => _results.LastOrDefault(r => Key(r) == Key(check));

        public int Count(string result) => _checks.Count(c => ResultOf(c)?.Result == result);

        public int Left => _checks.Count(c => ResultOf(c) == null);

        private void Save()
        {
            Shell.WriteAtomically(ResultsPath, JsonConvert.SerializeObject(_results, Formatting.Indented));
        }

        private static string Key(TestCheck check) => check.Section + "\n" + check.Text;
        private static string Key(TestResult result) => result.Section + "\n" + result.Check;
    }
}
