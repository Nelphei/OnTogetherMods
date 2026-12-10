using BepInEx.Configuration;
using UnityEngine;

namespace OutfitSlots
{
    // Everything here shows up in BepInEx\config\nelphei.ontogether.outfitslots.cfg after the first launch.
    // The extra slots themselves are saved in BepInEx\config\OutfitSlots.json.
    internal sealed class Settings
    {
        public readonly ConfigEntry<int> SlotCount;
        public readonly ConfigEntry<KeyCode> ToggleKey;
        public readonly ConfigEntry<bool> CloseAfterSwap;
        public readonly ConfigEntry<bool> ShowIcon;
        public readonly ConfigEntry<bool> DebugLog;

        public Settings(ConfigFile config)
        {
            SlotCount = config.Bind("Slots", "Count", Slots.Most, new ConfigDescription(
                "How many outfit slots you have in all, from 4 to 30. The game's own 3 are counted, so 9 means " +
                "slots 1-9. Restart the game after changing it. If you lower it, the outfits in the slots above " +
                "it stay in OutfitSlots.json and are back when you raise it again.",
                new AcceptableValueRange<int>(Slots.GameSlots + 1, Slots.Most)));

            ToggleKey = config.Bind("Keys", "ToggleKey", KeyCode.F2,
                "Opens and closes the quick-swap window.");

            CloseAfterSwap = config.Bind("Display", "CloseAfterSwap", false,
                "Close the quick-swap window after you pick an outfit.");
            ShowIcon = config.Bind("Display", "ShowIcon", true,
                "Show a shirt icon in the row of mod icons at the bottom-right (in a world). Clicking it opens " +
                "and closes the quick-swap window, and right-clicking it puts on your next outfit.");

            DebugLog = config.Bind("Debug", "DebugLog", false,
                "Write the layout of the outfit screen's style list to the BepInEx log the first time it opens, " +
                "for fixing where the extra rows go.");
        }
    }
}
