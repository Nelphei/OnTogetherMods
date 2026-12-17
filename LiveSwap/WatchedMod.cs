using System;
using System.IO;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Bootstrap;

namespace LiveSwap
{
    // One of our mods, and whether its DLL on disk is still the one that's running. Looked at once a
    // second. A mod that can be swapped has its new build read and checked as soon as it has settled.
    internal sealed class WatchedMod
    {
        private struct Stamp : IEquatable<Stamp>
        {
            public long Written;
            public long Length;

            public static Stamp Of(string path)
            {
                var file = new FileInfo(path);
                return file.Exists ? new Stamp { Written = file.LastWriteTimeUtc.Ticks, Length = file.Length } : default;
            }

            public bool Missing => Length == 0;
            public bool Equals(Stamp other) => Written == other.Written && Length == other.Length;
        }

        public readonly string Guid;
        // Its id in the icon row (Shared/IconBar.cs).
        public readonly string IconId;
        // What ends when it's swapped, for the window, or null.
        public readonly string Ends;

        // The last version that came out before this mod cleaned up after itself, or null if it always has.
        private readonly Version _lastWithout;
        private readonly bool _swappable;
        private readonly string _path;
        private Stamp _running;
        private Stamp _seen;
        private Stamp _looked;
        private Task<ModBuild> _reading;

        public WatchedMod(PluginInfo info, bool swappable, string lastWithout, string ends)
        {
            Guid = info.Metadata.GUID;
            Ends = ends;
            _swappable = swappable;
            _lastWithout = lastWithout != null ? new Version(lastWithout) : null;
            _path = info.Location;
            IconId = Path.GetFileNameWithoutExtension(_path);
            _running = _seen = Stamp.Of(_path);
            TooOld = swappable && IsTooOld(info.Metadata.Version, File.Exists(Path.ChangeExtension(_path, ".pdb")));
        }

        // The running copy is from before this mod cleaned up after itself. Taken out, it would leave
        // parts of itself running, so its new build waits for a restart.
        public bool TooOld { get; }
        public bool CanSwap => _swappable && !TooOld;

        // Builds straight from the repo have their .pdb with them, and downloads don't. Those all clean
        // up, also the ones made before their version went up.
        private bool IsTooOld(Version version, bool hasSymbols) =>
            _lastWithout != null && !hasSymbols && version <= _lastWithout;

        public PluginInfo Info => Chainloader.PluginInfos.TryGetValue(Guid, out PluginInfo info) ? info : null;

        public string Name => Info?.Metadata.Name ?? Guid;
        public string Version => Info?.Metadata.Version.ToString() ?? "";

        // A new build on disk that can't be swapped in: it starts with the game's next start.
        public bool WaitsForRestart { get; private set; }
        // A new build, checked and ready to swap in.
        public ModBuild Ready { get; private set; }
        public DateTime ReadyWritten { get; private set; }
        public bool Reading => _reading != null;
        public bool Swapping { get; set; }
        // What went wrong with the last build or swap.
        public string Problem { get; set; }

        public int Swaps { get; private set; }
        public DateTime SwappedAt { get; private set; }

        // True when a new build has just become ready.
        public bool Look()
        {
            if (Swapping)
            {
                return false;
            }
            if (_reading != null)
            {
                return _reading.IsCompleted && TakeReading();
            }
            Stamp now;
            try
            {
                now = Stamp.Of(_path);
            }
            catch (IOException)
            {
                return false;
            }
            // Missing for a moment while a new build is put in its place.
            if (now.Missing)
            {
                return false;
            }
            if (!now.Equals(_seen))
            {
                // Perhaps still being written, so it has to look the same a second later.
                _seen = now;
                Ready = null;
                return false;
            }
            if (now.Equals(_running))
            {
                Ready = null;
                WaitsForRestart = false;
                return false;
            }
            if (!CanSwap)
            {
                WaitsForRestart = true;
                return false;
            }
            if (!now.Equals(_looked))
            {
                _looked = now;
                Problem = null;
                WaitsForRestart = false;
                _reading = Task.Run(() => ModBuild.Read(_path, Guid));
            }
            return false;
        }

        private bool TakeReading()
        {
            Task<ModBuild> done = _reading;
            _reading = null;
            if (done.IsFaulted)
            {
                Exception e = done.Exception.GetBaseException();
                // A DLL that's cut short gives an error without a message.
                Problem = "The new version can't be used: " + (string.IsNullOrEmpty(e.Message) ? "the file is broken." : e.Message);
                Plugin.Log.LogError($"{Name}: the new build can't be used: {e}");
                return false;
            }
            // An older version put back. It also wouldn't know how to start in the middle of a game.
            Version version = done.Result.Info.Metadata.Version;
            if (IsTooOld(version, done.Result.Copy.Symbols != null))
            {
                WaitsForRestart = true;
                Plugin.Log.LogInfo($"{Name}: {version} is too old to swap in, so it waits for a restart.");
                return false;
            }
            Ready = done.Result;
            ReadyWritten = new DateTime(_looked.Written, DateTimeKind.Utc).ToLocalTime();
            return true;
        }

        // The ready build is running now, or at least took the old one's place.
        public void Swapped()
        {
            _running = _looked;
            Ready = null;
            Swaps++;
            SwappedAt = DateTime.Now;
        }

        // The ready build couldn't be loaded. The old one is still running.
        public void Refused(string problem)
        {
            Ready = null;
            Problem = problem;
        }
    }
}
