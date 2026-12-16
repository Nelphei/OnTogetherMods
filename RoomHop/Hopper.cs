using System;
using System.Text;
using Steamworks;
using UnityEngine;

namespace RoomHop
{
    internal enum HopStage
    {
        None,
        Checking,    // asked Steam for the session's latest details
        Confirming,  // the window asks "Hop to ...?"
        Asking,      // sent its host a join request, waiting for the answer (you keep playing)
        Joining,     // the game is moving you there
    }

    // Moving to another session from inside the world. Every hop looks the session up again first
    // (it may have closed, filled up or started asking to join since the list was made), then the
    // window asks you, then either the game joins it (Game.JoinFromWorld) or its host is asked
    // (Game.AskToJoin) and Room Hop reads the answer itself (ReadAnswer).
    internal static class Hopper
    {
        private const float CheckSeconds = 10f;
        private const float JoinSeconds = 60f;
        // How long the game gets to start leaving before Room Hop decides it said no (its own panels
        // say why: another version, full).
        private const float StartSeconds = 3f;

        public static HopStage Stage { get; private set; }
        // The session being hopped to, as Steam last described it.
        public static SessionInfo Target { get; private set; }
        // Its name from the list (or empty for a code), until Steam's details arrive.
        public static string TargetName { get; private set; } = "";

        // A line for the window's status row: what happened, with session names styled for
        // TextMeshPro. The window also shows it at the top of the screen while it's closed.
        public static event Action<string> Said;

        private static ulong _lobby;
        private static ulong _from;
        private static CSteamID _host = CSteamID.Nil;
        // Joining waits for fresh lobby details first: the game's join reads them, and with none it
        // leaves your session before giving up (MultiplayerManager.JoinByCode).
        private static bool _joinWhenData;
        // When the game was told to join (0 until then).
        private static float _started;
        private static float _until;
        private static Callback<LobbyDataUpdate_t> _dataCallback;

        private static bool Debug => Plugin.Settings.DebugLog.Value;

        // True while a hop waits for Steam's details of its session, or the game is moving you.
        public static bool Busy => Stage == HopStage.Checking || Stage == HopStage.Joining;

        // True for the session whose details a hop is waiting for right now.
        public static bool IsWaitingFor(ulong lobby)
        {
            return lobby == _lobby && (Stage == HopStage.Checking || (Stage == HopStage.Joining && _joinWhenData));
        }

        // Starts a hop: looks the session up. Not while a request is waiting or the game is moving you.
        public static void Check(ulong lobby, string name)
        {
            if (Stage == HopStage.Asking || Stage == HopStage.Joining)
            {
                return;
            }
            if (!Game.SteamReady)
            {
                Say("Steam isn't ready yet");
                return;
            }
            if (lobby == Game.Lobby.m_SteamID)
            {
                Say("You're already in that session");
                return;
            }
            if (_dataCallback == null)
            {
                _dataCallback = Callback<LobbyDataUpdate_t>.Create(OnLobbyData);
            }
            Stage = HopStage.None;
            Target = null;
            TargetName = name ?? "";
            if (!SteamMatchmaking.RequestLobbyData(new CSteamID(lobby)))
            {
                Say("That isn't a session code");
                return;
            }
            _lobby = lobby;
            _until = Time.unscaledTime + CheckSeconds;
            Stage = HopStage.Checking;
            Log($"Checking session {lobby}.");
        }

        // The window's Hop (or Ask) button.
        public static void Confirm()
        {
            if (Stage != HopStage.Confirming || Target == null)
            {
                return;
            }
            try
            {
                _from = Game.Lobby.m_SteamID;
                if (Target.Ask)
                {
                    string owner = SteamMatchmaking.GetLobbyData(new CSteamID(Target.Id), "owner");
                    if (!ulong.TryParse(owner, out ulong host) || host == 0)
                    {
                        Stop("Couldn't find that session's host");
                        return;
                    }
                    _host = new CSteamID(host);
                    Stage = HopStage.Asking;
                    Game.AskToJoin(Target.Id);
                    Log($"Asked {host} to join session {Target.Id}.");
                }
                else
                {
                    Log($"Hopping to session {Target.Id}.");
                    JoinWhenData();
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
                Stop("Something went wrong. See the BepInEx log.");
            }
        }

        // Cancel on the confirm box, the check, or the request.
        public static void Cancel()
        {
            switch (Stage)
            {
                case HopStage.Asking:
                    Game.CancelAsk();
                    Stop("Request cancelled");
                    break;
                case HopStage.Checking:
                case HopStage.Confirming:
                    Stop(null);
                    break;
            }
        }

        // The mod is being taken out: a request that's waiting is cancelled (its answer is read by this
        // copy's patch), and Steam's answers stop coming here.
        public static void Close()
        {
            if (Stage == HopStage.Asking)
            {
                Game.CancelAsk();
            }
            Stop(null);
            _dataCallback?.Dispose();
            _dataCallback = null;
        }

        // Every frame, from the window's Update.
        public static void Update()
        {
            switch (Stage)
            {
                case HopStage.Checking:
                    if (Time.unscaledTime > _until)
                    {
                        Stop("Couldn't reach that session");
                    }
                    break;

                case HopStage.Asking:
                    // Left the world some other way: the request goes with it.
                    if (!Game.InWorld)
                    {
                        Game.CancelAsk();
                        Stop(null);
                    }
                    break;

                case HopStage.Joining:
                    if (_joinWhenData)
                    {
                        if (Time.unscaledTime > _until)
                        {
                            Stop("Couldn't reach that session");
                        }
                        break;
                    }
                    if (Game.InWorld)
                    {
                        ulong lobby = Game.Lobby.m_SteamID;
                        if (lobby == _lobby)
                        {
                            Log("Arrived.");
                            Stop(null);
                        }
                        else if (lobby == _from && lobby != 0 && Time.unscaledTime > _started + StartSeconds &&
                                 !MonoSingleton<MultiplayerManager>.I.IsConnecting)
                        {
                            // The game checked again and didn't go (its own panel says why).
                            Stop("The game didn't join that session");
                        }
                    }
                    if (Stage == HopStage.Joining && Time.unscaledTime > _until)
                    {
                        Stop(null);
                    }
                    break;
            }
        }

        // Asks Steam for the session's details once more, then joins (OnLobbyData).
        private static void JoinWhenData()
        {
            Stage = HopStage.Joining;
            _joinWhenData = true;
            _until = Time.unscaledTime + CheckSeconds;
            if (!SteamMatchmaking.RequestLobbyData(new CSteamID(_lobby)))
            {
                Stop("Couldn't reach that session");
            }
        }

        // Steam's answer to RequestLobbyData.
        private static void OnLobbyData(LobbyDataUpdate_t data)
        {
            if (data.m_ulSteamIDLobby != _lobby)
            {
                return;
            }
            if (Stage == HopStage.Joining && _joinWhenData)
            {
                Join(data);
                return;
            }
            if (Stage != HopStage.Checking)
            {
                return;
            }
            try
            {
                if (data.m_bSuccess == 0)
                {
                    Stop("That session has closed");
                    return;
                }
                SessionInfo info = SessionInfo.Read(new CSteamID(_lobby), 0);
                string name = Game.StyledName(info.Name);
                // The game's own test for an On-Together session (MultiplayerManager.JoinByCode). Its
                // join would also leave your session before giving up on one without it, so this
                // stops it first.
                if (!info.Version.Contains("v"))
                {
                    Stop("That isn't an open On-Together session");
                    return;
                }
                if (info.Version != Game.Version)
                {
                    Stop($"{name} runs another version of the game");
                    return;
                }
                if (info.Members > 0 && info.Full)
                {
                    Stop($"{name} is full");
                    return;
                }
                Target = info;
                TargetName = info.Name;
                Stage = HopStage.Confirming;
                Log($"Session {_lobby}: {info.Members}/{info.Places}, ask to join {info.Ask}.");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
                Stop("Something went wrong. See the BepInEx log.");
            }
        }

        // Fresh details arrived: hand over to the game, unless the session has gone meanwhile. The
        // game checks the room again itself, and says so with its own panel without leaving.
        private static void Join(LobbyDataUpdate_t data)
        {
            _joinWhenData = false;
            try
            {
                string version = (SteamMatchmaking.GetLobbyData(new CSteamID(_lobby), "version") ?? "").Trim().ToLowerInvariant();
                if (data.m_bSuccess == 0 || !version.Contains("v"))
                {
                    Stop("That session has closed");
                    return;
                }
                if (version != Game.Version)
                {
                    Stop("That session runs another version of the game");
                    return;
                }
                _started = Time.unscaledTime;
                _until = Time.unscaledTime + JoinSeconds;
                Log($"Joining session {_lobby}.");
                TellOthers();
                Game.JoinFromWorld(_lobby);
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
                Stop("Something went wrong. See the BepInEx log.");
            }
        }

        // Tells the players you're leaving where you're going, so the ones with Room Hop get a
        // "hopped to ... [Follow]" note. Only for sessions in the public list, which anyone can find
        // anyway, and only if the setting is on.
        private static void TellOthers()
        {
            try
            {
                if (!Plugin.Settings.TellOthers.Value || _from == 0 || _from == _lobby)
                {
                    return;
                }
                var from = new CSteamID(_from);
                string isPublic = (SteamMatchmaking.GetLobbyData(new CSteamID(_lobby), "public") ?? "").Trim().ToLowerInvariant();
                if (isPublic != "t" || SteamMatchmaking.GetNumLobbyMembers(from) < 2)
                {
                    return;
                }
                bool sent = HopChannel.SendHop(from, _lobby);
                Log(sent ? "Told the others here where you're hopping." : "Steam didn't send the note to the others.");
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
        }

        // The host's answer to a join request, read before the game's LobbyRequestManager.Update
        // (Patches.cs) while one of ours waits. The game's own answer code opens main menu panels,
        // which don't exist in the world: a "no" would break it and leave its waiting screen up.
        // An "ACCEPT" is handled the way the game does: join, then close the request.
        public static void ReadAnswer()
        {
            if (Stage != HopStage.Asking || !Game.InWorld || !Game.SteamReady)
            {
                return;
            }
            if (!SteamNetworking.IsP2PPacketAvailable(out uint size, 1) || size == 0)
            {
                return;
            }
            var buffer = new byte[size];
            if (!SteamNetworking.ReadP2PPacket(buffer, size, out uint read, out CSteamID from, 1))
            {
                return;
            }
            if (from != _host)
            {
                return;
            }
            string text = Encoding.UTF8.GetString(buffer, 0, (int)read);
            string name = Game.StyledName(TargetName);
            Log($"The host answered: {text}");
            if (text.StartsWith("ACCEPT", StringComparison.Ordinal))
            {
                Game.CancelAsk();
                Say($"Let in! Hopping to {name}");
                JoinWhenData();
                return;
            }
            if (text.StartsWith("REJECT", StringComparison.Ordinal))
            {
                Game.CancelAsk();
                string[] parts = text.Split(' ');
                RejectReason reason = RejectReason.HostLeft;
                if (parts.Length > 1 && Enum.TryParse(parts[1].Trim(), out RejectReason parsed))
                {
                    reason = parsed;
                }
                switch (reason)
                {
                    case RejectReason.Ban:
                        Stop($"You're banned from {name}");
                        break;
                    case RejectReason.HostDecision:
                        Stop($"{name}'s host said no");
                        break;
                    default:
                        Stop($"{name}'s host isn't there anymore");
                        break;
                }
            }
        }

        private static void Stop(string message)
        {
            Stage = HopStage.None;
            Target = null;
            _host = CSteamID.Nil;
            _joinWhenData = false;
            if (message != null)
            {
                Say(message);
            }
        }

        private static void Say(string message)
        {
            Log(message);
            Said?.Invoke(message);
        }

        private static void Log(string message)
        {
            if (Debug)
            {
                Plugin.Log.LogInfo(message);
            }
        }
    }
}
