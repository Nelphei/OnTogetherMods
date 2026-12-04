using System;
using System.Collections.Generic;
using HarmonyLib;
using OnTogetherMods.Shared;
using Steamworks;
using UnityEngine.SceneManagement;

namespace RoomHop
{
    // Shortcuts into the game's code. See reference/Assembly-CSharp/MultiplayerManager.cs,
    // SteamLobbyManager.cs, LobbyRequestManager.cs and TextChannelManager.cs.
    internal static class Game
    {
        // The game's scenes by build index: 1 is the main menu, 2 is the world.
        private const int WorldScene = 2;

        // The tags a session can have, as the game keeps them in its Steam lobby data
        // (MultiplayerManager._socialTagStrings), and how the window shows them.
        public static readonly string[] TagKeys = { "focus", "mature", "chill", "break", "modded" };
        public static readonly string[] TagNames = { "focus", "mature", "chill", "break", "modded" };

        // Cheap to check every frame. Singletons are only looked up in the world: on the main menu
        // MonoSingleton.I searches the whole scene each time.
        public static bool InWorld => SceneManager.GetActiveScene().buildIndex == WorldScene;

        public static bool SteamReady => SteamManager.Initialized;

        // The game's version, as sessions keep it in their lobby data. Sessions of another version
        // can't be joined, and the game's list leaves them out.
        public static string Version => (ConstData.Version ?? "").ToLowerInvariant();

        // The Steam lobby of the session you're in, or Nil. Only in the world.
        public static CSteamID Lobby
        {
            get
            {
                if (!InWorld)
                {
                    return CSteamID.Nil;
                }
                try
                {
                    MultiplayerManager multiplayer = MonoSingleton<MultiplayerManager>.I;
                    return multiplayer != null && ulong.TryParse(multiplayer.LobbyCode, out ulong id) && id != 0
                        ? new CSteamID(id)
                        : CSteamID.Nil;
                }
                catch (Exception)
                {
                    // No lobby yet.
                    return CSteamID.Nil;
                }
            }
        }

        // True while you host the session you're in: your game is its server, so leaving ends it.
        public static bool IsHost
        {
            get
            {
                if (!InWorld)
                {
                    return false;
                }
                TextChannelManager channel = NetworkSingleton<TextChannelManager>.I;
                return channel != null && channel.isHost;
            }
        }

        // True for the game a Steam friend is playing, if it's this one.
        public static bool IsThisGame(CGameID game)
        {
            return game.AppID() == SteamUtils.GetAppID();
        }

        // True while the game is checking a session after a Steam invite (SteamLobbyManager.CheckLobby).
        // That check takes Steam's next answer about any session as its own, so Room Hop asks Steam
        // nothing meanwhile (see LobbyData and InviteCheckPatch). Only in the world.
        //
        // MultiplayerManager.IsConnecting is no use for this: the game sets it when a join or a new
        // session starts and only clears it when that fails, so it stays true all session long.
        public static bool GameIsJoining
        {
            get
            {
                if (!InWorld)
                {
                    return false;
                }
                try
                {
                    SteamLobbyManager steam = SteamLobby();
                    if (steam == null || CheckingOneLobby == null || !CheckingOneLobby(steam))
                    {
                        _checkingSince = -1f;
                        return false;
                    }
                    float now = UnityEngine.Time.unscaledTime;
                    if (_checkingSince < 0f)
                    {
                        _checkingSince = now;
                    }
                    // The game leaves its flag up when the check can't even start, so it only
                    // counts for a while.
                    return now - _checkingSince < CheckSeconds;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        private const float CheckSeconds = 20f;
        private static float _checkingSince = -1f;
        private static SteamLobbyManager _steamLobby;
        private static float _nextSteamLobbyLookup;

        // Looked for at most once a second: MonoSingleton.I searches the scene while it's missing.
        private static SteamLobbyManager SteamLobby()
        {
            if (_steamLobby == null && UnityEngine.Time.unscaledTime >= _nextSteamLobbyLookup)
            {
                _nextSteamLobbyLookup = UnityEngine.Time.unscaledTime + 1f;
                _steamLobby = MonoSingleton<SteamLobbyManager>.I;
            }
            return _steamLobby;
        }

        // SteamLobbyManager._isCheckOneLobby is private. Null if a game update renames it.
        private static readonly AccessTools.FieldRef<SteamLobbyManager, bool> CheckingOneLobby = CheckingOneLobbyField();

        private static AccessTools.FieldRef<SteamLobbyManager, bool> CheckingOneLobbyField()
        {
            try
            {
                return AccessTools.FieldRefAccess<SteamLobbyManager, bool>("_isCheckOneLobby");
            }
            catch (Exception)
            {
                return null;
            }
        }

        // The name tags seen so far, by Steam ID: someone who has just left still has their name.
        private static readonly Dictionary<ulong, string> NameTags = new Dictionary<ulong, string>();

        // A player's name as their name tag shows it, ready for TextMeshPro, or their Steam name if
        // they've never been seen here. The game keeps each player's Steam ID beside their name tag
        // (PlayerPanelController). Only in the world.
        public static string PlayerName(CSteamID id)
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
                        NameTags[id.m_SteamID] = name;
                        return name;
                    }
                }
            }
            catch (Exception)
            {
                // No player list yet.
            }
            if (NameTags.TryGetValue(id.m_SteamID, out string seen))
            {
                return seen;
            }
            string steamName = SteamFriends.GetFriendPersonaName(id);
            return PlayerNames.Plain(string.IsNullOrEmpty(steamName) ? "Someone" : steamName);
        }

        // Your own Steam ID (0 until Steam is ready).
        public static ulong Me => SteamReady ? SteamUser.GetSteamID().m_SteamID : 0;

        // Someone's Steam name, or null while Steam doesn't know it (it only knows friends and
        // players it has seen with you until asked: see RequestSteamName).
        public static string SteamName(ulong id)
        {
            string name = SteamFriends.GetFriendPersonaName(new CSteamID(id));
            return string.IsNullOrWhiteSpace(name) || name == "[unknown]" ? null : name;
        }

        // Asks Steam to look someone's name up. SteamName has it a moment later.
        public static void RequestSteamName(ulong id)
        {
            SteamFriends.RequestUserInformation(new CSteamID(id), true);
        }

        // True while the chat box is open (only looked up on key press).
        public static bool IsTyping()
        {
            TaskManager tasks = MonoSingleton<TaskManager>.I;
            return tasks != null && tasks.IsWriting;
        }

        // A session name as the game's list shows it: through its bad word filter, ready for
        // TextMeshPro (tags it leaves open are closed).
        public static string StyledName(string name)
        {
            string filtered = Filter(name);
            return string.IsNullOrWhiteSpace(PlayerNames.WithoutTags(filtered))
                ? "<alpha=#99>(no name)<alpha=#FF>"
                : PlayerNames.ForText(filtered.Trim());
        }

        // The words of a session name, without its tags.
        public static string PlainName(string name)
        {
            return PlayerNames.WithoutTags(Filter(name)).Trim();
        }

        private static string Filter(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "";
            }
            BadWordFilterManager filter = MonoSingleton<BadWordFilterManager>.I;
            return filter != null ? filter.FilterString(name) ?? "" : name;
        }

        // ---- Hopping (see Hopper.cs) ----

        // The game's own way of moving to another session from inside a world: it's what happens when
        // you accept a Steam invite during a session (SteamLobbyManager.CheckLobby). It checks the
        // session's version and room again, leaves the session you're in, joins the new one and
        // loads the world again, behind its connecting screen.
        public static void JoinFromWorld(ulong lobby)
        {
            MonoSingleton<MultiplayerManager>.I.JoinByCode(lobby.ToString(), isChangeLobby: true);
        }

        // Sends the session's host the game's join request ("JOIN-name" over Steam P2P). The game then
        // shows its waiting screen, which hides the world; Room Hop takes it away again, so you keep
        // playing while you wait (the answer shows in the window).
        public static void AskToJoin(ulong lobby)
        {
            MonoSingleton<LobbyRequestManager>.I.RequestToJoin(lobby.ToString());
            LoadingScreenManager loading = MonoSingleton<LoadingScreenManager>.I;
            if (loading != null)
            {
                loading.SetRequestWaitingPanel(status: false);
            }
        }

        // Stops waiting for an answer: forgets the request and closes the line to that host.
        public static void CancelAsk()
        {
            LobbyRequestManager requests = MonoSingleton<LobbyRequestManager>.I;
            if (requests != null)
            {
                requests.CancelJoinRequest();
            }
        }
    }
}
