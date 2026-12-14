using System;
using System.Collections.Generic;
using OnTogetherMods.Shared;
using Steamworks;
using UnityEngine.SceneManagement;

namespace PassNotes
{
    // Shortcuts into the game's code. See reference/Assembly-CSharp/PlayerPanelController.cs,
    // TextChannelManager.cs and BanData.cs.
    internal static class Game
    {
        // The game's scenes by build index: 1 is the main menu, 2 is the world.
        private const int WorldScene = 2;

        // Cheap to check every frame. Singletons are only looked up in the world: on the main menu
        // MonoSingleton.I searches the whole scene each time.
        public static bool InWorld => SceneManager.GetActiveScene().buildIndex == WorldScene;

        public static bool SteamReady => SteamManager.Initialized;

        // The name tags seen so far, by Steam ID: someone who has just left still has their name.
        private static readonly Dictionary<ulong, string> NameTags = new Dictionary<ulong, string>();

        // A player's name as their name tag shows it, ready for TextMeshPro, or their Steam name if
        // they've never been seen here. The game keeps each player's Steam ID beside their name tag
        // (PlayerPanelController). Only in the world.
        public static string PlayerName(ulong id)
        {
            try
            {
                PlayerPanelController panel = NetworkSingleton<PlayerPanelController>.I;
                if (panel != null && panel.PlayerSteamIDs != null && panel.PlayerControllers != null)
                {
                    int i = panel.PlayerSteamIDs.IndexOf(id.ToString());
                    string name = i >= 0 && i < panel.PlayerControllers.Count ? PlayerNames.Of(panel.PlayerControllers[i]) : null;
                    if (name != null)
                    {
                        NameTags[id] = name;
                        return name;
                    }
                }
            }
            catch (Exception)
            {
                // No player list yet.
            }
            if (NameTags.TryGetValue(id, out string seen))
            {
                return seen;
            }
            string steamName = SteamFriends.GetFriendPersonaName(new CSteamID(id));
            return PlayerNames.Plain(string.IsNullOrEmpty(steamName) ? "Someone" : steamName);
        }

        // Names are forgotten with the session's notes.
        public static void ForgetNames()
        {
            NameTags.Clear();
        }

        // True while the chat box is open (only looked up on a key press).
        public static bool IsTyping()
        {
            TaskManager tasks = MonoSingleton<TaskManager>.I;
            return tasks != null && tasks.IsWriting;
        }

        // True if you've muted this player's chat or ignored them in the game's player list
        // (BanData.MutedPlayers / IgnorePlayers, both by Steam ID). The game's chat drops their
        // messages on your side; Pass Notes drops their notes the same way. Only in the world.
        public static bool MutedOrIgnored(ulong id)
        {
            try
            {
                DataManager data = MonoSingleton<DataManager>.I;
                BanData bans = data != null ? data.BanData : null;
                if (bans == null)
                {
                    return false;
                }
                string text = id.ToString();
                return (bans.MutedPlayers != null && bans.MutedPlayers.Contains(text)) ||
                       (bans.IgnorePlayers != null && bans.IgnorePlayers.Contains(text));
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
