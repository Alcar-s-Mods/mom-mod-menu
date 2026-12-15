using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using ModMenu.Patches;

namespace ModMenu
{
    /// <summary>
    /// Adds a "Mods" tab to the game's own Settings window that lists every BepInEx plugin's
    /// config entries and lets the player change them in game.
    /// </summary>
    [BepInPlugin(Guid, Name, Version)]
    public class Plugin : BaseUnityPlugin
    {
        /// <summary>BepInEx plugin GUID; also the name of the .cfg file.</summary>
        public const string Guid = "com.alcar.mom.modmenu";

        /// <summary>Display name.</summary>
        public const string Name = "Mod Menu";

        /// <summary>Mod version, generated from &lt;Version&gt; in the csproj.</summary>
        public const string Version = BuildInfo.Version;

        /// <summary>
        /// Game versions (Unity Application.version) the patches have been checked against.
        /// Add a version here after testing it, then release a new build of the mod.
        /// </summary>
        private static readonly string[] TestedGameVersions = { "v1.0.546-1462-fnf-steam" };

        internal static ManualLogSource Log;
        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;
            Settings.Bind(Config);
            if (!GameVersionAllowed())
                return;

            _harmony = new Harmony(Guid);
            try
            {
                _harmony.CreateClassProcessor(typeof(SettingsMenuPatches)).Patch();
                Log.LogInfo($"{Name} {Version}: Mods tab added to the Settings window.");
            }
            catch (Exception e)
            {
                // Harmony patches a class's methods one by one; undo any that did apply so the
                // game's menu is left exactly as it was.
                _harmony.UnpatchSelf();
                Log.LogError($"{Name} could not patch the Settings window and is disabled. " +
                             $"The game has probably changed. {e.GetBaseException().Message}");
            }
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
        }

        /// <summary>
        /// The mod stays off on a game version it has not been tested on, unless the player opts in
        /// with Settings.RunOnUntestedGameVersion.
        /// </summary>
        private static bool GameVersionAllowed()
        {
            string version = UnityEngine.Application.version;
            if (Array.IndexOf(TestedGameVersions, version) >= 0)
            {
                Log.LogInfo($"Game version {version} (tested).");
                return true;
            }

            string tested = string.Join(", ", TestedGameVersions);
            if (Settings.RunOnUntestedGameVersion.Value)
            {
                Log.LogWarning($"Game version {version} has not been tested (tested: {tested}). " +
                               "Running anyway because RunOnUntestedGameVersion is true.");
                VersionNotice.ShowIfNeeded(version,
                    $"<b>{Name} {Version}</b> has not been tested on game version {version} (tested: {tested}). " +
                    "It is running anyway because RunOnUntestedGameVersion is on. " +
                    "If the Settings window misbehaves, turn that setting off and check for a mod update.");
                return true;
            }

            Log.LogWarning($"{Name} is OFF: game version {version} has not been tested (tested: {tested}). " +
                           "Wait for an updated mod, or set RunOnUntestedGameVersion = true in the config to try it anyway.");
            VersionNotice.ShowIfNeeded(version,
                $"<b>{Name} is OFF.</b> It hasn't been updated for game version {version} yet (tested: {tested}). " +
                "The game is running normally without it. Check for a mod update.");
            return false;
        }
    }
}
