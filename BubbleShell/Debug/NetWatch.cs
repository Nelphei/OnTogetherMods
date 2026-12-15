using System;
using System.Collections.Generic;
using HarmonyLib;
using PurrNet;
using PurrNet.Modules;
using PurrNet.Packing;
using PurrNet.Steam;
using PurrNet.Transports;
using Steamworks;
using NetConnection = PurrNet.Transports.Connection;

namespace BubbleShell
{
    // Looks on at the game's network traffic for netgraph and netlog. It only counts: nothing is sent,
    // changed or held back, and the contents of messages are never read.
    //
    // PurrNet has a profiler class of its own (PurrNet.Profiler.Statistics), but the calls that fill it
    // were left out of the game's build. It also has an event for incoming calls
    // (RPCModule.onPostProcessRpc), which mustn't be used: with a listener, PostProcessRpc hands the game
    // a copied packet that hasn't been wound back to its start.
    internal static class NetWatch
    {
        // outgoing, the call's name, who sent it (0 = you), bytes
        public delegate void CallSeen(bool outgoing, string name, ulong sender, int bytes);

        // ---- Calls (RPCs), through two Harmony patches that are only there while somebody listens ----

        private static readonly Harmony Patcher = new Harmony(Plugin.PluginGuid + ".netlog");
        private static CallSeen _calls;

        public static void StartCalls(CallSeen seen)
        {
            if (_calls == null)
            {
                Patcher.Patch(AccessTools.Method(typeof(RPCModule), nameof(RPCModule.PostProcessRpc)),
                    prefix: new HarmonyMethod(typeof(NetWatch), nameof(Incoming)));
                Patcher.Patch(AccessTools.Method(typeof(RPCModule), nameof(RPCModule.PreProcessRpc)),
                    prefix: new HarmonyMethod(typeof(NetWatch), nameof(Outgoing)));
            }
            _calls += seen;
        }

        public static void StopCalls(CallSeen seen)
        {
            bool listening = _calls != null;
            _calls -= seen;
            if (listening && _calls == null)
            {
                Patcher.UnpatchSelf();
            }
        }

        private static void Incoming(RPCInfo info, BitData data)
        {
            try
            {
                _calls?.Invoke(false, info.compileTimeSignature.rpcName, info.sender.id, data.byteLength);
            }
            catch (Exception)
            {
                // Counting must never get in the way of the game's messages.
            }
        }

        private static void Outgoing(RPCSignature signature, BitPacker packer)
        {
            try
            {
                _calls?.Invoke(true, signature.rpcName, 0, packer != null ? packer.positionInBytes : 0);
            }
            catch (Exception)
            {
                // As above.
            }
        }

        // ---- All traffic, from the transport's own events ----

        public static long BytesIn { get; private set; }
        public static long BytesOut { get; private set; }
        public static long PacketsIn { get; private set; }
        public static long PacketsOut { get; private set; }

        private static int _listeners;
        private static ITransport _transport;
        // The host's own game is connected to itself, and that loop isn't internet traffic.
        private static NetConnection? _loop;

        public static void StartTraffic()
        {
            _listeners++;
            FollowTransport();
        }

        public static void StopTraffic()
        {
            _listeners = Math.Max(0, _listeners - 1);
            FollowTransport();
        }

        // Every frame while somebody listens: a new session can come with another transport.
        public static void FollowTransport()
        {
            NetworkManager nm = NetworkManager.main;
            ITransport now = _listeners > 0 && nm != null && nm.transport != null ? nm.transport.transport : null;
            if (!ReferenceEquals(now, _transport))
            {
                if (_transport != null)
                {
                    _transport.onDataReceived -= Received;
                    _transport.onDataSent -= Sent;
                }
                _transport = now;
                if (_transport != null)
                {
                    _transport.onDataReceived += Received;
                    _transport.onDataSent += Sent;
                }
            }
            _loop = null;
            if (now != null && nm.isServer && nm.isLocalPlayerReady &&
                nm.TryGetModule(true, out PlayersManager players) && players.TryGetConnection(nm.localPlayer, out NetConnection own))
            {
                _loop = own;
            }
        }

        private static bool Counts(NetConnection connection, bool asServer)
        {
            NetworkManager nm = NetworkManager.main;
            if (nm == null || !nm.isServer)
            {
                return true;
            }
            return asServer && (_loop == null || connection.connectionId != _loop.Value.connectionId);
        }

        private static void Received(NetConnection connection, ByteData data, bool asServer)
        {
            if (Counts(connection, asServer))
            {
                BytesIn += data.length;
                PacketsIn++;
            }
        }

        private static void Sent(NetConnection connection, ByteData data, bool asServer)
        {
            if (Counts(connection, asServer))
            {
                BytesOut += data.length;
                PacketsOut++;
            }
        }

        // ---- Ping and quality, from Steam ----

        // ping: milliseconds to the host, or for the host to the guest with the slowest line; -1 if
        // unknown. quality: the part of packets that arrive, 0 to 1 (the worst line for a host), or -1.
        // lines: how many connections that was.
        public static void Quality(out int ping, out float quality, out int lines)
        {
            ping = -1;
            quality = -1f;
            lines = 0;
            NetworkManager nm = NetworkManager.main;
            if (nm == null)
            {
                return;
            }
            try
            {
                foreach (HSteamNetConnection line in SteamLines.Of(nm))
                {
                    var status = new SteamNetConnectionRealTimeStatus_t();
                    var lanes = new SteamNetConnectionRealTimeLaneStatus_t();
                    if (SteamNetworkingSockets.GetConnectionRealTimeStatus(line, ref status, 0, ref lanes) != EResult.k_EResultOK)
                    {
                        continue;
                    }
                    lines++;
                    ping = Math.Max(ping, status.m_nPing);
                    if (status.m_flConnectionQualityLocal >= 0f)
                    {
                        quality = quality < 0f ? status.m_flConnectionQualityLocal : Math.Min(quality, status.m_flConnectionQualityLocal);
                    }
                }
            }
            catch (Exception e)
            {
                if (!_warned)
                {
                    _warned = true;
                    Plugin.Log.LogWarning($"Couldn't read Steam's connection numbers: {e.Message}");
                }
            }
            if (ping < 0 && !nm.isServer && nm.isClient && nm.tickModule != null && nm.tickModule.rtt > 0)
            {
                ping = (int)Math.Round(nm.tickModule.rtt * 1000);
            }
        }

        private static bool _warned;

        // The Steam connections behind PurrNet's transport. On their own so a renamed field after a game
        // update only loses these numbers.
        private static class SteamLines
        {
            private static readonly AccessTools.FieldRef<SteamTransport, PurrNet.Steam.SteamClient> Client =
                AccessTools.FieldRefAccess<SteamTransport, PurrNet.Steam.SteamClient>("_client");

            private static readonly AccessTools.FieldRef<SteamTransport, SteamServer> Server =
                AccessTools.FieldRefAccess<SteamTransport, SteamServer>("_server");

            private static readonly AccessTools.FieldRef<PurrNet.Steam.SteamClient, HSteamNetConnection> Line =
                AccessTools.FieldRefAccess<PurrNet.Steam.SteamClient, HSteamNetConnection>("_connection");

            private static readonly AccessTools.FieldRef<SteamServer, Dictionary<int, HSteamNetConnection>> Lines =
                AccessTools.FieldRefAccess<SteamServer, Dictionary<int, HSteamNetConnection>>("_connectionById");

            public static List<HSteamNetConnection> Of(NetworkManager nm)
            {
                var found = new List<HSteamNetConnection>();
                if (!(nm.transport is SteamTransport steam))
                {
                    return found;
                }
                if (nm.isServer)
                {
                    SteamServer server = Server(steam);
                    if (server != null)
                    {
                        foreach (KeyValuePair<int, HSteamNetConnection> guest in Lines(server))
                        {
                            if (_loop == null || guest.Key != _loop.Value.connectionId)
                            {
                                found.Add(guest.Value);
                            }
                        }
                    }
                    return found;
                }
                PurrNet.Steam.SteamClient client = Client(steam);
                if (client != null)
                {
                    found.Add(Line(client));
                }
                return found;
            }
        }
    }
}
