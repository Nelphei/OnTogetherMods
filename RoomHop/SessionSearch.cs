using System;
using System.Collections.Generic;
using System.Linq;
using Steamworks;
using UnityEngine;

namespace RoomHop
{
    // One session in the list.
    internal sealed class SessionInfo
    {
        public ulong Id;
        // As its host typed it (rich text tags and all), unfiltered.
        public string Name = "";
        public int Members;
        // Steam's member limit. The game keeps one place spare: a session counts as full at Limit - 1
        // members, and its list shows "Members/(Limit - 1)".
        public int Limit;
        public bool Ask;
        public bool Voice;
        // In the public list. A session that isn't can still be joined by its host's Steam friends,
        // by invite and by code.
        public bool Public;
        // The host's Steam ID (0 if the session doesn't say).
        public ulong Owner;
        public readonly bool[] Tags = new bool[Game.TagKeys.Length];
        // 1 nearest (same region), 2 near, 3 anywhere. Shown as 3, 2 or 1 bars, like the game's list.
        // 0 when the session didn't come from a search.
        public int Band;
        public string Version = "";

        public int Places => Math.Max(0, Limit - 1);
        public bool Full => Members >= Places;

        // The name as the window shows it (Game.StyledName) and without its tags (for searching and
        // sorting). Worked out once: the bad word filter isn't free.
        public string StyledName => _styled ?? (_styled = Game.StyledName(Name));
        public string PlainName => _plain ?? (_plain = Game.PlainName(Name));
        private string _styled;
        private string _plain;

        // Reads a session's Steam lobby data. Works for sessions in a search result, and for any
        // session once SteamMatchmaking.RequestLobbyData has answered.
        public static SessionInfo Read(CSteamID lobby, int band)
        {
            var info = new SessionInfo
            {
                Id = lobby.m_SteamID,
                Name = SteamMatchmaking.GetLobbyData(lobby, "Name") ?? "",
                Members = SteamMatchmaking.GetNumLobbyMembers(lobby),
                Limit = SteamMatchmaking.GetLobbyMemberLimit(lobby),
                Ask = Data(lobby, "request") == "t",
                Voice = Data(lobby, "voice") == "t",
                Public = Data(lobby, "public") == "t",
                Band = band,
                Version = Data(lobby, "version"),
            };
            ulong.TryParse(Data(lobby, "owner"), out info.Owner);
            for (int i = 0; i < Game.TagKeys.Length; i++)
            {
                info.Tags[i] = Data(lobby, Game.TagKeys[i]) == "t";
            }
            return info;
        }

        private static string Data(CSteamID lobby, string key)
        {
            return (SteamMatchmaking.GetLobbyData(lobby, key) ?? "").Trim().ToLowerInvariant();
        }
    }

    // Finds the public sessions the game's own list would show (MultiplayerManager.RefreshSessionList
    // and PurrLobby's SteamLobbyProvider.SearchLobbiesAsync, which it calls): Steam lobbies marked
    // public, of this game version, not "Started", searched nearest first in three widening circles,
    // at most 50 each. The game's list calls the main menu's UI, so this asks Steam itself, with the
    // same filters.
    //
    // When the widest circle comes back full (so there may be more sessions than it showed), it
    // also asks for the public session of each host in WantedOwners that it hasn't found: the
    // favourite hosts.
    internal sealed class SessionSearch
    {
        private const int PerBand = 50;
        private const float AnswerSeconds = 15f;
        private const int MaxOwnerLookups = 5;

        // The game's distances, in the order it searches them: 0 same region, 1 near, 3 anywhere.
        private static readonly ELobbyDistanceFilter[] Bands =
        {
            ELobbyDistanceFilter.k_ELobbyDistanceFilterClose,
            ELobbyDistanceFilter.k_ELobbyDistanceFilterDefault,
            ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide,
        };

        // The request Steam is answering. A new one for every request, like PurrLobby: Steamworks.NET
        // forgets a CallResult's request right after calling it (SetUnregistered), so one that asks
        // again from inside its own answer never hears the second answer.
        private CallResult<LobbyMatchList_t> _call;
        private readonly List<SessionInfo> _found = new List<SessionInfo>();
        private readonly HashSet<ulong> _seen = new HashSet<ulong>();
        // The band being searched, or -1 between searches.
        private int _band = -1;
        private float _answerBy;
        // True when the band's answer is in and the next request goes out on the next Update.
        private bool _askNext;
        // The hosts still to look up after the bands, and the one being looked up (0 for none).
        private readonly Queue<ulong> _owners = new Queue<ulong>();
        private ulong _owner;

        // True for a few seconds after a search asks Steam something. Steam may follow a list with
        // news about each session in it, which the game's invite check mustn't take for its own
        // answer (see InviteCheckPatch).
        public static bool JustAsked => Time.unscaledTime - _askedAt < 5f;
        private static float _askedAt = -1000f;

        // Hosts whose public session should be found even when the list is too long to hold it.
        public List<ulong> WantedOwners { get; set; } = new List<ulong>();

        // The last finished search, nearest first (each band as Steam sent it).
        public List<SessionInfo> Results { get; private set; } = new List<SessionInfo>();
        public bool Searching => _band >= 0;
        public bool HasSearched { get; private set; }
        public bool Failed { get; private set; }
        // Time.unscaledTime when the last search finished.
        public float FinishedAt { get; private set; } = -1000f;

        public void Start()
        {
            if (Searching || !Game.SteamReady)
            {
                return;
            }
            _found.Clear();
            _seen.Clear();
            _owners.Clear();
            _owner = 0;
            _band = 0;
            _askNext = false;
            Request();
        }

        // Asks for the next band once the last one has answered, and gives up on a request Steam
        // never answers, so the list can try again.
        public void Update()
        {
            if (!Searching)
            {
                return;
            }
            try
            {
                if (_askNext)
                {
                    _askNext = false;
                    Request();
                }
                else if (Time.unscaledTime > _answerBy)
                {
                    string step = _band < Bands.Length ? $"band {_band + 1} of {Bands.Length}" : "a favourite host";
                    Plugin.Log.LogWarning($"Steam didn't answer the session search ({step}, {_found.Count} found so far).");
                    // The nearer bands' sessions are still worth showing.
                    Finish(failed: _found.Count == 0);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
                Finish(failed: true);
            }
        }

        // The mod is being taken out: the answer that's still on its way isn't waited for.
        public void Stop()
        {
            _call?.Dispose();
            _call = null;
        }

        private void Request()
        {
            // The filters only hold for the next RequestLobbyList, so they're added each time.
            SteamMatchmaking.AddRequestLobbyListStringFilter("public", "t", ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListStringFilter("version", Game.Version, ELobbyComparison.k_ELobbyComparisonEqual);
            SteamMatchmaking.AddRequestLobbyListStringFilter("Started", "False", ELobbyComparison.k_ELobbyComparisonEqual);
            if (_band < Bands.Length)
            {
                SteamMatchmaking.AddRequestLobbyListResultCountFilter(PerBand);
                SteamMatchmaking.AddRequestLobbyListDistanceFilter(Bands[_band]);
            }
            else
            {
                // One host's session, wherever it is. Still only if it's in the public list.
                _owner = _owners.Dequeue();
                SteamMatchmaking.AddRequestLobbyListStringFilter("owner", _owner.ToString(), ELobbyComparison.k_ELobbyComparisonEqual);
                SteamMatchmaking.AddRequestLobbyListResultCountFilter(1);
                SteamMatchmaking.AddRequestLobbyListDistanceFilter(ELobbyDistanceFilter.k_ELobbyDistanceFilterWorldwide);
            }
            int band = _band;
            CallResult<LobbyMatchList_t> call = null;
            call = CallResult<LobbyMatchList_t>.Create((result, ioFailure) => OnList(call, band, result, ioFailure));
            _call = call;
            call.Set(SteamMatchmaking.RequestLobbyList());
            _askedAt = Time.unscaledTime;
            _answerBy = Time.unscaledTime + AnswerSeconds;
        }

        private void OnList(CallResult<LobbyMatchList_t> call, int band, LobbyMatchList_t result, bool ioFailure)
        {
            // An answer to a request this search gave up on.
            if (!Searching || call != _call || band != _band)
            {
                return;
            }
            try
            {
                if (ioFailure)
                {
                    Plugin.Log.LogWarning("Steam couldn't run the session search.");
                    Finish(failed: _found.Count == 0);
                    return;
                }
                int count = (int)result.m_nLobbiesMatching;
                for (int i = 0; i < count; i++)
                {
                    CSteamID lobby = SteamMatchmaking.GetLobbyByIndex(i);
                    // A wider circle finds the nearer sessions again: each keeps its nearest band.
                    if (lobby.m_SteamID == 0 || !_seen.Add(lobby.m_SteamID))
                    {
                        continue;
                    }
                    _found.Add(SessionInfo.Read(lobby, Math.Min(_band + 1, Bands.Length)));
                }
                if (Plugin.Settings.DebugLog.Value)
                {
                    string step = _band < Bands.Length ? $"Band {_band + 1}" : $"Host {_owner}";
                    Plugin.Log.LogInfo($"{step}: Steam sent {count} sessions, {_found.Count} in all.");
                }
                if (_band == Bands.Length - 1 && count >= PerBand)
                {
                    // The widest circle is full, so a favourite's session may be past its end.
                    foreach (ulong owner in WantedOwners.Where(o => o != 0 && _found.All(s => s.Owner != o)).Distinct().Take(MaxOwnerLookups))
                    {
                        _owners.Enqueue(owner);
                    }
                }
                if (_band < Bands.Length)
                {
                    _band++;
                }
                if (_band < Bands.Length || _owners.Count > 0)
                {
                    // Asked for from Update, not from inside Steam's answer.
                    _askNext = true;
                    _answerBy = Time.unscaledTime + AnswerSeconds;
                }
                else
                {
                    Finish(failed: false);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError(e);
                Finish(failed: true);
            }
        }

        private void Finish(bool failed)
        {
            _band = -1;
            _askNext = false;
            _call = null;
            _owner = 0;
            _owners.Clear();
            Failed = failed;
            FinishedAt = Time.unscaledTime;
            if (!failed)
            {
                Results = new List<SessionInfo>(_found);
                HasSearched = true;
                if (Plugin.Settings.DebugLog.Value)
                {
                    Plugin.Log.LogInfo($"Found {Results.Count} sessions.");
                }
            }
        }
    }
}
