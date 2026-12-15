using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using BepInEx;
using Newtonsoft.Json;

namespace PassNotes
{
    // One blocked player as written in the file.
    internal sealed class SavedBlock
    {
        // Their Steam ID (kept as text: it's too long for some JSON readers' numbers).
        public string Id = "";
        public string Name = "";
        // When you blocked them (UTC, ISO 8601).
        public string Since = "";
    }

    internal sealed class SavedBlocks
    {
        public int Version = 1;
        public List<SavedBlock> Blocked = new List<SavedBlock>();
    }

    // The block list in BepInEx\config\PassNotes.json. It's the only thing Pass Notes keeps between
    // sessions: notes never are.
    internal static class BlockFile
    {
        private static string FilePath => Path.Combine(Paths.ConfigPath, "PassNotes.json");

        public static void Load(Blocks blocks)
        {
            try
            {
                if (!File.Exists(FilePath))
                {
                    return;
                }
                SavedBlocks file = JsonConvert.DeserializeObject<SavedBlocks>(File.ReadAllText(FilePath));
                if (file == null || file.Blocked == null)
                {
                    return;
                }
                var loaded = new List<BlockedPlayer>();
                foreach (SavedBlock saved in file.Blocked)
                {
                    if (saved == null || !ulong.TryParse(saved.Id, NumberStyles.None, CultureInfo.InvariantCulture, out ulong id) || id == 0)
                    {
                        continue;
                    }
                    if (!DateTime.TryParse(saved.Since, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime since))
                    {
                        since = DateTime.UtcNow;
                    }
                    loaded.Add(new BlockedPlayer { Id = id, Name = saved.Name ?? "", Since = since.ToUniversalTime() });
                }
                blocks.Load(loaded);
                if (Plugin.Settings.DebugLog.Value)
                {
                    Plugin.Log.LogInfo($"Read {blocks.Count} blocked player(s) from {FilePath}.");
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Couldn't read {FilePath}: {e.Message}");
            }
        }

        // Written to a .tmp and swapped in, so a crash mid-write can't leave half a file.
        public static void Save(Blocks blocks)
        {
            try
            {
                var file = new SavedBlocks
                {
                    Blocked = blocks.All.Select(b => new SavedBlock
                    {
                        Id = b.Id.ToString(CultureInfo.InvariantCulture),
                        Name = b.Name ?? "",
                        Since = b.Since.ToString("o", CultureInfo.InvariantCulture),
                    }).ToList(),
                };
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
    }
}
