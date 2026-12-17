using BepInEx.Configuration;

namespace LiveSwap
{
    // Everything here shows up in BepInEx\config\nelphei.ontogether.liveswap.cfg after the first launch.
    internal sealed class Settings
    {
        public readonly ConfigEntry<bool> OpenOnNewBuild;
        public readonly ConfigEntry<bool> ShowIcon;

        public Settings(ConfigFile config)
        {
            OpenOnNewBuild = config.Bind("Display", "OpenOnNewBuild", true,
                "Open the window by itself when a new version of a mod is ready to swap in. Off: the icon only gets a green dot.");
            ShowIcon = config.Bind("Display", "ShowIcon", true,
                "Show an icon in the row of mod icons at the bottom-right. Clicking it opens and closes the window.");
        }
    }
}
