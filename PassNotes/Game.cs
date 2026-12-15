using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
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

        private static readonly Dictionary<ulong, string> ChatNames = new Dictionary<ulong, string>();

        // A player's name the way the game's chat writes it in front of a message. Tags the name
        // leaves open are closed after it, all but colours: the game's chat lets those run on into
        // the colon and the message (TextChannelManager.AddMessageUI writes
        // "<color>name:</color> text"), which is how Name Designer colours a player's colon and
        // chat text. Only in the world.
        public static string ChatName(ulong id)
        {
            try
            {
                PlayerPanelController panel = NetworkSingleton<PlayerPanelController>.I;
                if (panel != null && panel.PlayerSteamIDs != null && panel.PlayerControllers != null)
                {
                    int i = panel.PlayerSteamIDs.IndexOf(id.ToString());
                    PlayerController player = i >= 0 && i < panel.PlayerControllers.Count ? panel.PlayerControllers[i] : null;
                    string tag = player != null && player.PlayerNameText != null ? player.PlayerNameText.text : null;
                    if (!string.IsNullOrWhiteSpace(tag))
                    {
                        tag = tag.Trim();
                        // ForText only ever adds closing tags at the end.
                        string closers = PlayerNames.ForText(tag).Substring(tag.Length).Replace("</color>", "");
                        ChatNames[id] = tag + closers;
                        return tag + closers;
                    }
                }
            }
            catch (Exception)
            {
                // No player list yet.
            }
            return ChatNames.TryGetValue(id, out string seen) ? seen : PlayerName(id);
        }

        // Names are forgotten with the session's notes.
        public static void ForgetNames()
        {
            NameTags.Clear();
            ChatNames.Clear();
        }

        // True while Photo Mode is on (the mod, if it's installed). Photo Mode hides the row of mod
        // icons every frame it's on, and leaves this note for the icon row (Shared/IconBar.cs, HideRow).
        public static bool PhotoModeOn =>
            AppDomain.CurrentDomain.GetData("OnTogetherMods.IconBar.HiddenUntil") is int until && UnityEngine.Time.frameCount <= until;

        // The colour the game's chat gives this player's name (GameSettings.MessageOthersColors, by
        // their place in the player list), as six hex digits. Only in the world.
        public static string ChatColour(ulong id)
        {
            try
            {
                PlayerPanelController panel = NetworkSingleton<PlayerPanelController>.I;
                List<string> colours = ScriptableSingleton<GameSettings>.I.MessageOthersColors;
                int i = panel != null && panel.PlayerSteamIDs != null ? panel.PlayerSteamIDs.IndexOf(id.ToString()) : -1;
                if (i >= 0 && colours != null && colours.Count > 0)
                {
                    string colour = colours[i % colours.Count];
                    if (!string.IsNullOrEmpty(colour) && colour.Length == 6)
                    {
                        return colour;
                    }
                }
            }
            catch (Exception)
            {
                // No player list yet.
            }
            return "F0A8B8";
        }

        // True while the chat box is open (only looked up on a key press).
        public static bool IsTyping()
        {
            TaskManager tasks = MonoSingleton<TaskManager>.I;
            return tasks != null && tasks.IsWriting;
        }

        // True for a Steam friend of yours, or a Buddy Up buddy (if that mod is installed). Both
        // go both ways, so the other player's game comes to the same answer about you.
        public static bool IsFriendOrBuddy(ulong id)
        {
            try
            {
                if (SteamFriends.HasFriend(new CSteamID(id), EFriendFlags.k_EFriendFlagImmediate))
                {
                    return true;
                }
            }
            catch (Exception)
            {
                // Steam has gone away.
            }
            return IsBuddy(id);
        }

        private static bool _buddyUpLooked;
        private static PropertyInfo _buddyInstance;
        private static PropertyInfo _buddyList;
        private static MethodInfo _isBuddy;

        // Buddy Up's buddies: BuddyController.Instance.BuddyList.IsBuddy(id), found by name so
        // Pass Notes works without it.
        private static bool IsBuddy(ulong id)
        {
            if (!_buddyUpLooked)
            {
                _buddyUpLooked = true;
                Type controller = AccessTools.TypeByName("BuddyUp.BuddyController");
                Type buddies = AccessTools.TypeByName("BuddyUp.Buddies");
                if (controller != null && buddies != null)
                {
                    _buddyInstance = AccessTools.Property(controller, "Instance");
                    _buddyList = AccessTools.Property(controller, "BuddyList");
                    _isBuddy = AccessTools.Method(buddies, "IsBuddy", new[] { typeof(ulong) });
                }
            }
            if (_buddyInstance == null || _buddyList == null || _isBuddy == null)
            {
                return false;
            }
            try
            {
                object instance = _buddyInstance.GetValue(null);
                object list = instance != null ? _buddyList.GetValue(instance) : null;
                return list != null && (bool)_isBuddy.Invoke(list, new object[] { id });
            }
            catch (Exception)
            {
                return false;
            }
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
