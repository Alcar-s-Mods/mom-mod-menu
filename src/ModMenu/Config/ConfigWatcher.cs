using System;
using System.Collections.Generic;
using BepInEx.Configuration;

namespace ModMenu.Config
{
    /// <summary>
    /// Records which entries changed in every config file the Mods tab has shown, for the page to
    /// collect on the main thread with <see cref="Drain"/>.
    /// </summary>
    internal static class ConfigWatcher
    {
        private static readonly HashSet<ConfigFile> Watched = new HashSet<ConfigFile>();
        private static readonly HashSet<ConfigEntryBase> Changed = new HashSet<ConfigEntryBase>();
        private static readonly List<ConfigEntryBase> Buffer = new List<ConfigEntryBase>();

        public static void Watch(ConfigFile file)
        {
            if (Watched.Add(file))
                file.SettingChanged += OnSettingChanged;
        }

        private static void OnSettingChanged(object sender, SettingChangedEventArgs args)
        {
            if (args?.ChangedSetting == null)
                return;
            lock (Changed)
                Changed.Add(args.ChangedSetting);
        }

        /// <summary>Calls <paramref name="handle"/> for each entry changed since the last call.</summary>
        public static void Drain(Action<ConfigEntryBase> handle)
        {
            lock (Changed)
            {
                if (Changed.Count == 0)
                    return;
                Buffer.AddRange(Changed);
                Changed.Clear();
            }
            try
            {
                foreach (ConfigEntryBase entry in Buffer)
                    handle(entry);
            }
            finally
            {
                Buffer.Clear();
            }
        }

        /// <summary>Stops listening to every file (the mod is being unloaded).</summary>
        public static void UnwatchAll()
        {
            foreach (ConfigFile file in Watched)
                file.SettingChanged -= OnSettingChanged;
            Watched.Clear();
            Clear();
        }

        /// <summary>Forgets pending changes (the page is about to rebuild from current values).</summary>
        public static void Clear()
        {
            lock (Changed)
                Changed.Clear();
        }
    }
}
