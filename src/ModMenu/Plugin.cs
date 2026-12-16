using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using ModMenu.Config;
using ModMenu.Patches;
using ModMenu.Updates;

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
        /// </summary>
        private static readonly string[] TestedGameVersions = { "v1.0.546-1462-fnf-steam" };

        internal static ManualLogSource Log;
        private Harmony _harmony;
        private bool _quitting;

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
                Settings.CheckForUpdates.SettingChanged += OnCheckForUpdatesChanged;
                UpdateChecker.StartIfEnabled(this);
                // Attaches to a Settings window that is already open.
                SettingsMenuPatches.AttachToOpenWindow();
            }
            catch (Exception e)
            {
                // Removes any patches that did apply.
                _harmony.UnpatchSelf();
                Log.LogError($"{Name} could not patch the Settings window and is disabled. " +
                             $"The game has probably changed. {e.GetBaseException().Message}");
            }
        }

        // Starts the check when turned on; hides its results when turned off.
        private void OnCheckForUpdatesChanged(object sender, EventArgs args)
        {
            if (Settings.CheckForUpdates.Value)
                UpdateChecker.StartIfEnabled(this);
            UpdateChecker.MarkChanged();
        }

        private void OnApplicationQuit()
        {
            _quitting = true;
        }

        /// <summary>
        /// Removes everything the mod added (hot reload). At game exit only the patches are removed.
        /// </summary>
        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
            if (_quitting)
                return;
            if (Settings.CheckForUpdates != null)
                Settings.CheckForUpdates.SettingChanged -= OnCheckForUpdatesChanged;
            SettingsMenuPatches.DetachAll();
            ConfigWatcher.UnwatchAll();
            UpdateChecker.Reset();
            VersionNotice.Hide();
            Log.LogInfo($"{Name} unloaded.");
        }

        /// <summary>
        /// True if the game version is tested, or the player opted in with
        /// Settings.RunOnUntestedGameVersion.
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
