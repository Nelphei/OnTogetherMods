using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using OnTogetherMods.Shared;
using UnityEngine;

namespace PassNotes
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "nelphei.ontogether.passnotes";
        public const string PluginName = "Pass Notes";
        public const string PluginVersion = "0.2.0";

        internal static ManualLogSource Log;
        internal static Settings Settings;

        private GameObject _host;

        private void Awake()
        {
            Log = Logger;
            Settings = new Settings(Config);

            var harmony = new Harmony(PluginGuid);
            harmony.PatchAll();
            // For the Notes tab in the game's chat box. Without them only that layout is lost.
            TabPatches.Apply(harmony);
            // Stops clicks on the row of mod icons reaching the game. Done once, by whichever
            // mod loads first.
            IconBar.Patch();

            // Runs on its own object so it survives scene loads.
            _host = new GameObject("PassNotes");
            _host.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(_host);
            _host.AddComponent<NotesHost>();

            string key = Settings.WindowKey.Value == KeyCode.None ? "" : $" (or press {Settings.WindowKey.Value})";
            Log.LogInfo($"{PluginName} {PluginVersion} loaded. Click the note button or the folded note icon{key} in a session.");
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
