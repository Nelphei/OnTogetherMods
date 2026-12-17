using System;
using System.IO;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using OnTogetherMods.Shared;
using UnityEngine;

namespace LiveSwap
{
    // Swaps a new version of one of our mods in while the game runs, so updating one doesn't mean
    // leaving your session. It never downloads anything: it only looks at files that something else
    // (a mod manager, an unzip, a deploy) put in the plugins folder.
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "nelphei.ontogether.liveswap";
        public const string PluginName = "Live Swap";
        public const string PluginVersion = "0.1.0";

        internal static ManualLogSource Log;
        internal static Settings Settings;

        private GameObject _host;

        private void Awake()
        {
            Log = Logger;
            Settings = new Settings(Config);

            ClearReplaced();

            new Harmony(PluginGuid).PatchAll();
            // Stops clicks on the row of mod icons reaching the game. Done once, by whichever mod loads first.
            IconBar.Patch();

            // Runs on its own object so it survives scene loads.
            _host = new GameObject("LiveSwap");
            _host.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(_host);
            _host.AddComponent<SwapWindow>();

            Log.LogInfo($"{PluginName} {PluginVersion} loaded.");
        }

        // The files that deploys moved aside while the game ran (Directory.Build.targets). Only safe to
        // delete now: later on this game may be running some of them.
        private static void ClearReplaced()
        {
            string folder = Path.Combine(Paths.CachePath, "replaced");
            if (!Directory.Exists(folder))
            {
                return;
            }
            foreach (string file in Directory.GetFiles(folder, "*.old"))
            {
                try
                {
                    File.Delete(file);
                }
                catch (Exception e)
                {
                    Log.LogWarning($"Couldn't clear away {Path.GetFileName(file)}: {e.Message}");
                }
            }
        }

        private void OnDestroy()
        {
            if (_host != null)
            {
                Destroy(_host);
            }
        }
    }
}
