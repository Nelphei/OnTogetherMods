using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx;
using Newtonsoft.Json;

namespace RoomHop
{
    // A host you've starred. Hosts are kept by Steam account, so whatever session they open next
    // shows up too.
    internal sealed class FavouriteHost
    {
        // Their Steam ID (kept as text: it's too long for some JSON readers' numbers).
        public string Id = "";
        // Their Steam name, once Steam has told us (empty until then).
        public string Name = "";
        // The session they hosted when you starred them, as its host typed it.
        public string Session = "";
        // A note when they open a session.
        public bool Bell = true;

        [JsonIgnore] public ulong SteamId;
        // The session they're hosting (or, for a Steam friend, are in) right now. 0 for none.
        [JsonIgnore] public ulong Lobby;
        [JsonIgnore] public SessionInfo Info;
        // Found through your Steam friends list, not the public session list.
        [JsonIgnore] public bool ViaFriend;
        // Looked for at least once, so "now has a session" means they've just opened it.
        [JsonIgnore] public bool Known;
        [JsonIgnore] public bool AskedSteamForName;
        // Their name as the window shows it. Null = work it out again.
        [JsonIgnore] public string Label;
    }

    // A session you've been in.
    internal sealed class RecentSession
    {
        public string Lobby = "";
        public string Name = "";
        public string Host = "";
        // When you were last in it (UTC, ISO 8601).
        public string Seen = "";

        [JsonIgnore] public ulong LobbyId;
        [JsonIgnore] public ulong HostId;
        [JsonIgnore] public DateTime SeenUtc;
        // The name as the window shows it. Null = work it out again.
        [JsonIgnore] public string Styled;
    }

    internal sealed class SavedFile
    {
        public int Version = 1;
        public List<FavouriteHost> Favourites = new List<FavouriteHost>();
        public List<RecentSession> Recent = new List<RecentSession>();
    }

    // Favourite hosts and recent sessions, kept in BepInEx\config\RoomHop.json.
    internal sealed class Saved
    {
        public const int MaxFavourites = 40;
        private const int MaxRecent = 12;
        private const int RecentDays = 7;

        public List<FavouriteHost> Favourites { get; private set; } = new List<FavouriteHost>();
        public List<RecentSession> Recent { get; private set; } = new List<RecentSession>();

        // Something changed since the file was last written.
        public bool Dirty { get; set; }

        private static string FilePath => Path.Combine(Paths.ConfigPath, "RoomHop.json");

        public void Load()
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    return;
                }
                SavedFile file = JsonConvert.DeserializeObject<SavedFile>(File.ReadAllText(FilePath));
                if (file == null)
                {
                    return;
                }
                foreach (FavouriteHost favourite in file.Favourites ?? new List<FavouriteHost>())
                {
                    if (favourite != null && ulong.TryParse(favourite.Id, out favourite.SteamId) && favourite.SteamId != 0 &&
                        Favourites.All(f => f.SteamId != favourite.SteamId))
                    {
                        favourite.Name = favourite.Name ?? "";
                        favourite.Session = favourite.Session ?? "";
                        Favourites.Add(favourite);
                    }
                }
                DateTime oldest = DateTime.UtcNow.AddDays(-RecentDays);
                foreach (RecentSession recent in file.Recent ?? new List<RecentSession>())
                {
                    if (recent == null || !ulong.TryParse(recent.Lobby, out recent.LobbyId) || recent.LobbyId == 0)
                    {
                        continue;
                    }
                    ulong.TryParse(recent.Host, out recent.HostId);
                    recent.Name = recent.Name ?? "";
                    if (!DateTime.TryParse(recent.Seen, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out recent.SeenUtc))
                    {
                        recent.SeenUtc = DateTime.UtcNow;
                    }
                    // A session's Steam lobby never comes back once it has closed.
                    if (recent.SeenUtc >= oldest && Recent.All(r => r.LobbyId != recent.LobbyId))
                    {
                        Recent.Add(recent);
                    }
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Couldn't read {FilePath}: {e.Message}");
            }
        }

        // Written to a .tmp and swapped in, so a crash mid-write can't leave half a file.
        public void Save()
        {
            Dirty = false;
            try
            {
                foreach (RecentSession recent in Recent)
                {
                    recent.Seen = recent.SeenUtc.ToString("o", CultureInfo.InvariantCulture);
                }
                var file = new SavedFile { Favourites = Favourites, Recent = Recent };
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, JsonConvert.SerializeObject(file, Formatting.Indented));
                if (File.Exists(FilePath))
                {
                    File.Delete(FilePath);
                }
                File.Move(temp, FilePath);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Couldn't save {FilePath}: {e.Message}");
            }
        }

        public FavouriteHost Find(ulong host)
        {
            return host == 0 ? null : Favourites.FirstOrDefault(f => f.SteamId == host);
        }

        // Stars a host, or takes the star away. Returns the new favourite, or null when it was
        // taken away or there's no room for more.
        public FavouriteHost Toggle(ulong host, string sessionName)
        {
            FavouriteHost favourite = Find(host);
            if (favourite != null)
            {
                Favourites.Remove(favourite);
                Dirty = true;
                return null;
            }
            if (host == 0 || Favourites.Count >= MaxFavourites)
            {
                return null;
            }
            favourite = new FavouriteHost
            {
                Id = host.ToString(CultureInfo.InvariantCulture),
                SteamId = host,
                Session = sessionName ?? "",
            };
            Favourites.Add(favourite);
            Dirty = true;
            return favourite;
        }

        // Notes the session you're in: new ones go to the top of the recent list.
        public void Visit(SessionInfo here)
        {
            RecentSession recent = Recent.FirstOrDefault(r => r.LobbyId == here.Id);
            if (recent == null)
            {
                recent = new RecentSession
                {
                    Lobby = here.Id.ToString(CultureInfo.InvariantCulture),
                    LobbyId = here.Id,
                };
                Recent.Insert(0, recent);
                while (Recent.Count > MaxRecent)
                {
                    Recent.RemoveAt(Recent.Count - 1);
                }
                Dirty = true;
            }
            else if (Recent[0] != recent)
            {
                Recent.Remove(recent);
                Recent.Insert(0, recent);
                Dirty = true;
            }
            if (recent.Name != here.Name || recent.HostId != here.Owner)
            {
                recent.Name = here.Name;
                recent.Styled = null;
                recent.HostId = here.Owner;
                recent.Host = here.Owner.ToString(CultureInfo.InvariantCulture);
                Dirty = true;
            }
            recent.SeenUtc = DateTime.UtcNow;
        }
    }
}
