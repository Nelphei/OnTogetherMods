using BepInEx.Configuration;
using UnityEngine;

namespace RoomHop
{
    internal enum SortOrder
    {
        Nearest,
        MostPlayers,
        Name,
    }

    internal enum VoiceFilter
    {
        All,
        On,
        Off,
    }

    // Everything here shows up in BepInEx\config\nelphei.ontogether.roomhop.cfg after the first launch.
    // The list's filters are remembered here too, as you change them in the window.
    internal sealed class Settings
    {
        public readonly ConfigEntry<KeyCode> WindowKey;
        public readonly ConfigEntry<SortOrder> Sort;
        public readonly ConfigEntry<VoiceFilter> Voice;
        public readonly ConfigEntry<bool> HideFull;
        public readonly ConfigEntry<bool> HideAsk;
        public readonly ConfigEntry<int> RefreshSeconds;
        public readonly ConfigEntry<bool> FollowNotes;
        public readonly ConfigEntry<bool> TellOthers;
        public readonly ConfigEntry<int> NoteSeconds;
        public readonly ConfigEntry<int> WatchSeconds;
        public readonly ConfigEntry<bool> ShowIcon;
        public readonly ConfigEntry<bool> DebugLog;

        public Settings(ConfigFile config)
        {
            WindowKey = config.Bind("Keys", "WindowKey", KeyCode.None,
                "Shows or hides the Room Hop window. None by default (every F key is taken by other mods): " +
                "click the bunny icon instead.");

            Sort = config.Bind("List", "Sort", SortOrder.Nearest,
                "How the session list is sorted: Nearest (like the game's list: nearest first, then most " +
                "players), MostPlayers or Name. Also the Sort button in the window.");
            Voice = config.Bind("List", "Voice", VoiceFilter.All,
                "Which sessions the list shows by voice chat: All, On (voice chat on) or Off. Also a button in " +
                "the window.");
            HideFull = config.Bind("List", "HideFull", false, "Leave full sessions out of the list.");
            HideAsk = config.Bind("List", "HideAsk", false,
                "Leave sessions that ask to join out of the list (their host has to let you in).");
            RefreshSeconds = config.Bind("List", "RefreshSeconds", 30,
                new ConfigDescription("How often the list looks for sessions again while the window is open.",
                    new AcceptableValueRange<int>(10, 600)));

            FollowNotes = config.Bind("Follow", "FollowNotes", true,
                "Show a note with a Follow button when someone you were with hops to another session: a Steam " +
                "friend who was in your session, or anyone here who has Room Hop. Also a tick on the Friends tab.");
            TellOthers = config.Bind("Follow", "TellOthers", true,
                "When you hop, tell the players you're leaving who have Room Hop where you went, so they can " +
                "follow. Only for sessions in the public list. Also a tick on the Friends tab.");
            NoteSeconds = config.Bind("Follow", "NoteSeconds", 20,
                new ConfigDescription("How long a note stays (\"hopped to\", \"opened\", \"there's room in\").",
                    new AcceptableValueRange<int>(5, 120)));
            WatchSeconds = config.Bind("Saved", "WatchSeconds", 60,
                new ConfigDescription("While the window is closed and a favourite host's bell is on, how often Room Hop " +
                    "looks at the session list to see if they've opened a session.",
                    new AcceptableValueRange<int>(30, 600)));

            ShowIcon = config.Bind("Display", "ShowIcon", true,
                "Show a bunny icon in the row of mod icons at the bottom-right. Clicking it opens and closes the " +
                "window.");

            DebugLog = config.Bind("Debug", "DebugLog", false,
                "Write each session search and every step of a hop to the BepInEx log.");
        }
    }
}
