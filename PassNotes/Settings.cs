using BepInEx.Configuration;
using UnityEngine;

namespace PassNotes
{
    // Where the notes show.
    internal enum NotesLayout
    {
        Separate,   // a box of their own, made like the game's chat box
        Stacked,    // a Notes tab inside the game's chat box
        Window,     // the plain mod window
    }

    // Everything here shows up in BepInEx\config\nelphei.ontogether.passnotes.cfg after the first launch.
    // Notes themselves are never written anywhere. The block list is in PassNotes.json (BlockFile).
    internal sealed class Settings
    {
        public readonly ConfigEntry<NotesFrom> From;
        public readonly ConfigEntry<KeyCode> WindowKey;
        public readonly ConfigEntry<NotesLayout> Layout;
        public readonly ConfigEntry<float> BoxX;
        public readonly ConfigEntry<float> BoxY;
        public readonly ConfigEntry<bool> AlertWhenHidden;
        public readonly ConfigEntry<bool> ShowNotice;
        public readonly ConfigEntry<bool> ShowIcon;
        public readonly ConfigEntry<bool> DebugLog;

        public Settings(ConfigFile config)
        {
            From = config.Bind("Privacy", "NotesFrom", NotesFrom.Anyone,
                "Who can pass you notes. Anyone: everyone in your session who has Pass Notes. FriendsAndBuddies: only " +
                "your Steam friends and your Buddy Up buddies. Nobody: no one. Whichever you pick, someone you've passed " +
                "a note to can answer it, and players you've blocked never get through (the block list is kept in " +
                "BepInEx\\config\\PassNotes.json). Clicking \"Who can pass you notes\" in the list of people changes this too.");

            WindowKey = config.Bind("Keys", "WindowKey", KeyCode.None,
                "Shows or hides your notes. None by default (every F key is taken by other mods): " +
                "click the note button at the left edge of the screen, or the folded note icon.");

            Layout = config.Bind("Display", "Layout", NotesLayout.Separate,
                "Where your notes show. Separate: a box of their own that looks and works like the game's chat box " +
                "(drag it by its handle, shrink it to a small button). Stacked: a Notes tab inside the game's chat box. " +
                "Window: the plain mod window, which is also used if the game's chat box can't be found after a game " +
                "update. Right-clicking the folded note icon switches between Separate and Stacked, and so does the " +
                "last line of the box's list of people.");
            BoxX = config.Bind("Display", "BoxX", -1f,
                "Where the Separate box sits, in the game's own screen units (3840 across). -1 puts it beside the " +
                "chat box. Dragging the box changes this.");
            BoxY = config.Bind("Display", "BoxY", -1f,
                "See BoxX.");
            AlertWhenHidden = config.Bind("Display", "AlertWhenHidden", true,
                "In mini mode with the game's UI hidden completely, the chat's own button only shows while the mouse " +
                "is on the mini picture. With this on, the note button stays in view while a note is unread. Off is " +
                "\"do not disturb\": the note button stays away like the chat's, and its count waits for you. The line " +
                "\"In mini mode with the UI hidden completely\" in the notes box's list of people changes this too.");
            ShowNotice = config.Bind("Display", "ShowNotice", true,
                "Only for the Window layout: show \"Note from ...\" at the top of the screen for a few seconds when " +
                "a note arrives and you aren't looking at that conversation. It never shows what the note says.");
            ShowIcon = config.Bind("Display", "ShowIcon", true,
                "Show a folded note icon in the row of mod icons at the bottom-right. Clicking it shows and hides " +
                "your notes, right-clicking it moves them into the chat box or back out, and it gets a dot while " +
                "a note is unread.");

            DebugLog = config.Bind("Debug", "DebugLog", false,
                "Write to the BepInEx log who has the mod and when packets come and go. Never what a note says.");
        }
    }
}
