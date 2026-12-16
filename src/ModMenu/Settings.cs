using System.ComponentModel;
using BepInEx.Configuration;

namespace ModMenu
{
    /// <summary>How the Mods tab lists mods.</summary>
    internal enum ModListLayout
    {
        /// <summary>Mods listed on the left; the picked mod's settings on the right.</summary>
        [Description("Mod list on the left")] ModList,

        /// <summary>Every mod's settings one after another on one scrolling page.</summary>
        [Description("One scrolling page")] SinglePage,
    }

    /// <summary>The mod's own options, stored in BepInEx\config\com.alcar.mom.modmenu.cfg.</summary>
    internal static class Settings
    {
        public static ConfigEntry<ModListLayout> Layout;
        public static ConfigEntry<bool> CheckForUpdates;
        public static ConfigEntry<bool> RunOnUntestedGameVersion;
        public static ConfigEntry<string> DismissedVersionWarning;

        public static void Bind(ConfigFile config)
        {
            Layout = config.Bind("General", "Layout", ModListLayout.ModList,
                new ConfigDescription(
                    "How the Mods tab in the game's Settings window lists mods. " +
                    "ModList = mods listed on the left, the picked mod's settings on the right. " +
                    "SinglePage = every mod's settings one after another on one scrolling page.",
                    null, new ConfigurationManagerAttributes
                    {
                        DispName = "Layout",
                        Description = "Choose how this tab lists mods: a list of mods on the left, " +
                                      "or every mod on one scrolling page.",
                        Order = 10,
                    }));

            CheckForUpdates = config.Bind("General", "CheckForUpdates", true,
                new ConfigDescription(
                    "Each time the game starts, look up the latest version of every installed mod that supports " +
                    "update checks (Alcar's mods, and any mod that names its GitHub page or update file for Mod Menu), " +
                    "and mark the ones with a newer version in the Mods tab. Only those public pages are read; " +
                    "nothing about you, your game or your other mods is sent, and nothing is installed. " +
                    "Set to false to never check.",
                    null, new ConfigurationManagerAttributes
                    {
                        DispName = "Check for updates",
                        Description = "Each time the game starts, look up whether your mods have newer versions " +
                                      "and show them here. Nothing about you or your game is sent, and nothing is installed.",
                        Order = 0,
                    }));

            RunOnUntestedGameVersion = config.Bind("General", "RunOnUntestedGameVersion", false,
                new ConfigDescription(
                    "The mod turns itself off after a game update it has not been tested on. " +
                    "Set to true to run it anyway (at your own risk) until an updated mod is out. " +
                    "Requires a game restart.",
                    null, new ConfigurationManagerAttributes { IsAdvanced = true }));

            DismissedVersionWarning = config.Bind("Internal", "DismissedVersionWarning", "",
                new ConfigDescription(
                    "Set by the mod when you press OK on the untested-game-version notice, so it shows " +
                    "once per game version. Clear it to see the notice again.",
                    null, new ConfigurationManagerAttributes { Browsable = false }));
        }
    }
}
