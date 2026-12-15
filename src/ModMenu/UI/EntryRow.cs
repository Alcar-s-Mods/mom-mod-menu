using System;
using BepInEx.Configuration;
using KleiWidgets;
using ModMenu.Config;

namespace ModMenu.UI
{
    /// <summary>One setting's row in the Mods tab, built by <see cref="EntryRowFactory"/>.</summary>
    internal sealed class EntryRow
    {
        public EntryInfo Info;

        /// <summary>The row's top widget in the page (hidden with the advanced settings).</summary>
        public Widget Root;

        /// <summary>True if the player can change the value here (Reset to defaults only touches these).</summary>
        public bool Editable;

        /// <summary>Sets the widgets from the current config value.</summary>
        public Action Refresh = () => { };

        /// <summary>Per-frame work while the page is shown (only the integer slider needs it).</summary>
        public Action Tick;

        /// <summary>Called by the page when a key capture for this row ends (null: cancelled).</summary>
        public Action<KeyboardShortcut?> OnCaptureEnded;

        /// <summary>
        /// Runs one of the row's callbacks. A row that throws is logged and stops ticking instead
        /// of breaking the page.
        /// </summary>
        public void Run(Action action)
        {
            if (action == null)
                return;
            try
            {
                action();
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Settings row [{Info.Entry.Definition.Section}] {Info.Entry.Definition.Key} failed: {e}");
                Tick = null;
            }
        }
    }
}
