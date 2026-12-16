using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using ModMenu.Updates;

namespace ModMenu.Config
{
    /// <summary>A loaded plugin with at least one setting to show (advanced or not).</summary>
    internal sealed class ModConfig
    {
        public PluginInfo Plugin { get; }
        public List<EntryInfo> Entries { get; }
        public bool HasAdvanced { get; }
        public bool OnlyAdvanced { get; }
        public string Guid => Plugin.Metadata.GUID;
        public string Name => Plugin.Metadata.Name;
        public Version Version => Plugin.Metadata.Version;

        /// <summary>A newer version listed by the update check, or null.</summary>
        public AvailableUpdate Update => UpdateChecker.Find(Guid, Version);

        private ModConfig(PluginInfo plugin, List<EntryInfo> entries)
        {
            Plugin = plugin;
            Entries = entries;
            HasAdvanced = entries.Any(e => e.IsAdvanced);
            OnlyAdvanced = entries.All(e => e.IsAdvanced);
        }

        /// <summary>
        /// Every loaded plugin with settings: this mod first, then the rest by name. Starts watching
        /// their config files. A plugin whose settings can't be read is logged and left out.
        /// </summary>
        public static List<ModConfig> ReadAll()
        {
            var mods = new List<ModConfig>();
            IEnumerable<PluginInfo> plugins = Chainloader.PluginInfos.Values
                .OrderBy(p => p.Metadata.GUID != ModMenu.Plugin.Guid)
                .ThenBy(p => p.Metadata.Name, StringComparer.OrdinalIgnoreCase);
            foreach (PluginInfo plugin in plugins)
            {
                try
                {
                    ModConfig mod = Read(plugin);
                    if (mod != null)
                        mods.Add(mod);
                }
                catch (Exception e)
                {
                    // Skips a plugin whose settings can't be read.
                    ModMenu.Plugin.Log.LogError($"Could not read the settings of {plugin.Metadata.Name}: {e}");
                }
            }
            return mods;
        }

        private static ModConfig Read(PluginInfo plugin)
        {
            ConfigFile config = plugin.Instance?.Config;
            if (config == null)
                return null;
            // The plugin's entries, usually in the order they were bound.
            List<EntryInfo> entries = ((IEnumerable<KeyValuePair<ConfigDefinition, ConfigEntryBase>>)config)
                .Select(pair => EntryInfo.Read(pair.Value))
                .Where(e => e.Browsable)
                .ToList();
            if (entries.Count == 0)
                return null;
            ConfigWatcher.Watch(config);
            return new ModConfig(plugin, entries);
        }
    }
}
