using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Logging;
using HarmonyLib;

namespace BubbleShell
{
    // Listens to the BepInEx log and notes every error in the ErrorBook. BepInEx passes the game's and
    // Unity's own errors through the same log (its UnityLogListening setting, on unless changed), also
    // when they're left out of LogOutput.log (WriteUnityLog, off unless changed).
    internal sealed class ErrorLog : ILogListener
    {
        public static readonly ErrorBook Book = new ErrorBook { ModOf = ModOf, ChangedBy = ChangedBy };

        private static ErrorLog _listener;

        // Namespace (or class without one) -> the mod's name. Null where two mods share it.
        private static Dictionary<string, string> _owners;
        private static int _pluginsSeen;

        public static void Start()
        {
            if (_listener == null)
            {
                _listener = new ErrorLog();
                Logger.Listeners.Add(_listener);
            }
        }

        public static void Stop()
        {
            if (_listener != null)
            {
                Logger.Listeners.Remove(_listener);
                _listener = null;
            }
        }

        public void LogEvent(object sender, LogEventArgs args)
        {
            if ((args.Level & (LogLevel.Error | LogLevel.Fatal)) == 0)
            {
                return;
            }
            try
            {
                Book.Add(args.Source?.SourceName, args.Data?.ToString(), DateTime.Now);
            }
            catch (Exception)
            {
                // Never log from inside the log.
            }
        }

        public void Dispose()
        {
        }

        // ---- Which mod ----

        private static string ModOf(string type)
        {
            Dictionary<string, string> owners = Owners();
            // "PhotoMode.FreeCamera/Nested" -> "PhotoMode.FreeCamera", then "PhotoMode", then up.
            string name = type;
            int nested = name.IndexOfAny(new[] { '/', '+' });
            if (nested > 0)
            {
                name = name.Substring(0, nested);
            }
            while (true)
            {
                if (owners.TryGetValue(name, out string mod))
                {
                    return mod;
                }
                int dot = name.LastIndexOf('.');
                if (dot <= 0)
                {
                    return null;
                }
                name = name.Substring(0, dot);
            }
        }

        private static Dictionary<string, string> Owners()
        {
            if (_owners != null && _pluginsSeen == Chainloader.PluginInfos.Count)
            {
                return _owners;
            }
            _pluginsSeen = Chainloader.PluginInfos.Count;
            _owners = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (PluginInfo plugin in Chainloader.PluginInfos.Values)
            {
                if (plugin.Instance == null)
                {
                    continue;
                }
                foreach (string name in TypesIn(plugin.Instance.GetType().Assembly).Select(t => t.Namespace ?? t.FullName).Distinct())
                {
                    // Code compiled into several mods, and helpers the compiler puts under System.
                    if (name.StartsWith("OnTogetherMods.Shared", StringComparison.Ordinal) || name == "System" ||
                        name.StartsWith("System.", StringComparison.Ordinal) || name.StartsWith("Microsoft.", StringComparison.Ordinal) ||
                        name[0] == '<')
                    {
                        continue;
                    }
                    _owners[name] = _owners.TryGetValue(name, out string other) && other != plugin.Metadata.Name ? null : plugin.Metadata.Name;
                }
            }
            return _owners;
        }

        private static IEnumerable<Type> TypesIn(Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (ReflectionTypeLoadException e)
            {
                return e.Types.Where(t => t != null);
            }
        }

        // The mods with a Harmony patch on this method.
        private static IEnumerable<string> ChangedBy(string type, string method)
        {
            var mods = new List<string>();
            foreach (MethodBase patched in Harmony.GetAllPatchedMethods().ToList())
            {
                if (patched.Name != method || patched.DeclaringType == null || patched.DeclaringType.FullName != type)
                {
                    continue;
                }
                Patches patches = Harmony.GetPatchInfo(patched);
                if (patches == null)
                {
                    continue;
                }
                foreach (string owner in patches.Owners)
                {
                    mods.Add(ModWithId(owner));
                }
            }
            return mods;
        }

        // A Harmony id is usually the mod's own id, sometimes with something on the end.
        private static string ModWithId(string id)
        {
            foreach (PluginInfo plugin in Chainloader.PluginInfos.Values)
            {
                if (id == plugin.Metadata.GUID || id.StartsWith(plugin.Metadata.GUID + ".", StringComparison.Ordinal))
                {
                    return plugin.Metadata.Name;
                }
            }
            return id;
        }
    }
}
