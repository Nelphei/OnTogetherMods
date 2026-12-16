using System;
using System.Collections.Generic;
using System.Linq;
using Steamworks;
using UnityEngine;

namespace RoomHop
{
    // What Steam says about sessions you aren't in (friends' sessions, the session someone hopped
    // to): asked for with SteamMatchmaking.RequestLobbyData, remembered, and asked for again when
    // it gets old. The session list (SessionSearch) and a hop's own checks (Hopper) don't use this.
    internal static class LobbyData
    {
        internal sealed class Entry
        {
            // Null until Steam has described the session.
            public SessionInfo Info;
            // Closed, or not an On-Together session.
            public bool Gone;
            public float AskedAt = -1000f;
            public float AnsweredAt = -1000f;
            public float UsedAt;

            // Asked, and Steam hasn't said anything yet.
            public bool Waiting => Info == null && !Gone && Time.unscaledTime - AskedAt < WaitSeconds;
        }

        // Never asks about one session more often than this.
        private const float MinGap = 3f;
        private const float WaitSeconds = 5f;
        private const float ForgetAfter = 600f;
        // How long after asking an answer still counts as Room Hop's own (see InviteCheckPatch).
        private const float OursSeconds = 15f;

        private static readonly Dictionary<ulong, Entry> Entries = new Dictionary<ulong, Entry>();
        private static Callback<LobbyDataUpdate_t> _callback;
        private static float _nextPrune;

        // No asking while a hop is being checked or the game is joining a session: the game's own
        // invite check acts on the next answer about any session (SteamLobbyManager.OnLobbyDataUpdated).
        public static bool Paused => Hopper.Busy || Game.GameIsJoining;

        // The session's details as last heard, asking Steam again if that's older than maxAge
        // seconds. Info stays null until the first answer.
        public static Entry Get(ulong lobby, float maxAge)
        {
            float now = Time.unscaledTime;
            if (!Entries.TryGetValue(lobby, out Entry entry))
            {
                entry = new Entry();
                Entries[lobby] = entry;
            }
            entry.UsedAt = now;
            if (now - entry.AskedAt >= Mathf.Max(maxAge, MinGap) && Game.SteamReady && !Paused)
            {
                if (_callback == null)
                {
                    _callback = Callback<LobbyDataUpdate_t>.Create(OnData);
                }
                entry.AskedAt = now;
                if (!SteamMatchmaking.RequestLobbyData(new CSteamID(lobby)))
                {
                    entry.Gone = true;
                    entry.Info = null;
                    entry.AnsweredAt = now;
                }
            }
            Prune(now);
            return entry;
        }

        // True for a session Room Hop asked Steam about a moment ago.
        public static bool IsOurs(ulong lobby)
        {
            return Entries.TryGetValue(lobby, out Entry entry) && Time.unscaledTime - entry.AskedAt < OursSeconds;
        }

        // The mod is being taken out: Steam's answers stop coming here.
        public static void Stop()
        {
            _callback?.Dispose();
            _callback = null;
        }

        private static void OnData(LobbyDataUpdate_t data)
        {
            if (!Entries.TryGetValue(data.m_ulSteamIDLobby, out Entry entry))
            {
                return;
            }
            try
            {
                entry.AnsweredAt = Time.unscaledTime;
                if (data.m_bSuccess == 0)
                {
                    entry.Gone = true;
                    entry.Info = null;
                    return;
                }
                SessionInfo info = SessionInfo.Read(new CSteamID(data.m_ulSteamIDLobby), 0);
                // The game's own test for an On-Together session (MultiplayerManager.JoinByCode).
                entry.Gone = !info.Version.Contains("v");
                entry.Info = entry.Gone ? null : info;
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
            }
        }

        private static void Prune(float now)
        {
            if (now < _nextPrune)
            {
                return;
            }
            _nextPrune = now + 60f;
            foreach (ulong lobby in Entries.Where(e => now - e.Value.UsedAt > ForgetAfter).Select(e => e.Key).ToList())
            {
                Entries.Remove(lobby);
            }
        }
    }
}
