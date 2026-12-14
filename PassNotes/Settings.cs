using BepInEx.Configuration;
using UnityEngine;

namespace PassNotes
{
    // Everything here shows up in BepInEx\config\nelphei.ontogether.passnotes.cfg after the first launch.
    // Notes themselves are never written anywhere.
    internal sealed class Settings
    {
        public readonly ConfigEntry<KeyCode> WindowKey;
        public readonly ConfigEntry<bool> ShowNotice;
        public readonly ConfigEntry<bool> ShowIcon;
        public readonly ConfigEntry<bool> DebugLog;

        public Settings(ConfigFile config)
        {
            WindowKey = config.Bind("Keys", "WindowKey", KeyCode.None,
                "Shows or hides the Pass Notes window. None by default (every F key is taken by other mods): " +
                "click the folded note icon instead.");

            ShowNotice = config.Bind("Display", "ShowNotice", true,
                "Show \"Note from ...\" at the top of the screen for a few seconds when a note arrives and you " +
                "aren't looking at that conversation. It never shows what the note says. The icon gets a dot " +
                "either way.");
            ShowIcon = config.Bind("Display", "ShowIcon", true,
                "Show a folded note icon in the row of mod icons at the bottom-right. Clicking it opens and " +
                "closes the window, and it gets a dot while a note is unread.");

            DebugLog = config.Bind("Debug", "DebugLog", false,
                "Write to the BepInEx log who has the mod and when packets come and go. Never what a note says.");
        }
    }
}
