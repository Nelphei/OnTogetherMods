using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using OnTogetherMods.Shared;
using UnityEngine;

namespace RoomHop
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "nelphei.ontogether.roomhop";
        public const string PluginName = "Room Hop";
        public const string PluginVersion = "0.1.1";

        internal static ManualLogSource Log;
        internal static Settings Settings;

        private GameObject _host;

        private void Awake()
        {
            Log = Logger;
            Settings = new Settings(Config);

            new Harmony(PluginGuid).PatchAll();
            // Stops clicks on the row of mod icons reaching the game. Done once, by whichever
            // mod loads first.
            IconBar.Patch();

            // Runs on its own object so it survives scene loads (hopping reloads the world).
            _host = new GameObject("RoomHop");
            _host.hideFlags = HideFlags.HideAndDontSave;
            DontDestroyOnLoad(_host);
            _host.AddComponent<HopWindow>();

            // rooms, hop, back and follow in Bubble Shell's console, if it's installed.
            ShellCommands.Register();

            string key = Settings.WindowKey.Value == KeyCode.None ? "" : $" (or press {Settings.WindowKey.Value})";
            Log.LogInfo($"{PluginName} {PluginVersion} loaded. Click the bunny icon{key} in a session.");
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
