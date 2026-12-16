using System;
using System.Collections.Generic;
using HarmonyLib;
using KleiWidgets;
using ModMenu.UI;
using View;

namespace ModMenu.Patches
{
    /// <summary>
    /// Adds the "Mods" tab and its page to the game's options page (<see cref="SettingsWindowOptions"/>),
    /// in the main menu and the pause menu. The tab's value comes after the game's six tabs.
    /// </summary>
    [HarmonyPatch(typeof(SettingsWindowOptions))]
    internal static class SettingsMenuPatches
    {
        private const SettingsWindowOptionsTabs ModsTab = (SettingsWindowOptionsTabs)6;
        // The game's tab row: six 380-wide buttons with 24 between them.
        private const float GameTabWidth = 380f;
        private const int GameTabCount = 6;
        private const float TabSpacing = 24f;
        private const float TabRowWidth = GameTabWidth * GameTabCount + TabSpacing * (GameTabCount - 1);

        /// <summary>What was added to one options widget, so it can be found each frame and removed again.</summary>
        private sealed class Attachment
        {
            public SettingsWindowOptions Options;
            public WidgetCache<ImageTextButtonWidget> Tabs;
            public ImageTextButtonWidget Tab;
            public ModsTabPage Page;
        }

        // One entry per options widget; destroyed ones are dropped.
        private static readonly List<Attachment> Attached = new List<Attachment>();

        [HarmonyPostfix]
        [HarmonyPatch("Init")]
        private static void InitPostfix(SettingsWindowOptions __instance,
            WidgetCache<ImageTextButtonWidget> ____tabsCache, SettingsWindowOptions_Audio ____audioTab)
        {
            Attach(__instance, ____tabsCache, ____audioTab);
        }

        /// <summary>
        /// Adds the tab to a Settings window that already exists (after a hot reload).
        /// </summary>
        public static void AttachToOpenWindow()
        {
            SettingsWindow window = UIManager.Instance?.GetRootScreenWidget<SettingsWindow>();
            if (window == null)
                return;
            var options = Traverse.Create(window).Field<SettingsWindowOptions>("_optionsWidget").Value;
            if (options == null || options.HasFlag(Widget.Flags.IsDestroyed) || Find(options) != null)
                return;
            var fields = Traverse.Create(options);
            Attach(options, fields.Field<WidgetCache<ImageTextButtonWidget>>("_tabsCache").Value,
                fields.Field<SettingsWindowOptions_Audio>("_audioTab").Value);
        }

        private static void Attach(SettingsWindowOptions options, WidgetCache<ImageTextButtonWidget> tabs,
            SettingsWindowOptions_Audio audioTab)
        {
            try
            {
                Attached.RemoveAll(a => a.Options == options || a.Options.HasFlag(Widget.Flags.IsDestroyed));
                ImageTextButtonWidget tab = tabs.GetWidget().SetText("Mods").SetContextData(ModsTab);
                LayOutTabs(tabs);
                ModsTabPage page = audioTab.Parent.AddChild(new ModsTabPage());
                Attached.Add(new Attachment { Options = options, Tabs = tabs, Tab = tab, Page = page });
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Could not add the Mods tab: {e}");
            }
        }

        // Every tab shares the row the game sized for six.
        private static void LayOutTabs(WidgetCache<ImageTextButtonWidget> tabs)
        {
            int count = tabs.Widgets.Count;
            float width = (TabRowWidth - (count - 1) * TabSpacing) / count;
            foreach (ImageTextButtonWidget tab in tabs.Widgets)
                tab.SetWidth(width);
        }

        /// <summary>
        /// Removes the tab and its page from every live Settings window and gives the game its own
        /// six tabs back (hot reload).
        /// </summary>
        public static void DetachAll()
        {
            foreach (Attachment a in Attached)
            {
                if (a.Options.HasFlag(Widget.Flags.IsDestroyed))
                    continue;
                try
                {
                    var current = Traverse.Create(a.Options).Field<SettingsWindowOptionsTabs>("_currentTab");
                    if (current.Value == ModsTab)
                        current.Value = SettingsWindowOptionsTabs.Audio;
                    a.Page.DestroyWidget();
                    a.Tabs.Widgets.Remove(a.Tab);
                    a.Tab.DestroyWidget();
                    // Points the tab cache past the game's own tabs again.
                    Traverse.Create(a.Tabs).Property<int>("CurrentIndex").Value = a.Tabs.Widgets.Count;
                    LayOutTabs(a.Tabs);
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning($"Could not remove the Mods tab from a Settings window: {e.Message}");
                }
            }
            Attached.Clear();
        }

        // The attachment for an options widget, or null.
        private static Attachment Find(SettingsWindowOptions options)
        {
            for (int i = 0; i < Attached.Count; i++)
            {
                if (Attached[i].Options == options)
                    return Attached[i];
            }
            return null;
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(SettingsWindowOptions.Update))]
        private static void UpdatePostfix(SettingsWindowOptions __instance, ref SettingsWindowOptionsTabs ____currentTab)
        {
            Attachment attachment = Find(__instance);
            if (attachment == null)
                return;
            ModsTabPage page = attachment.Page;
            try
            {
                bool show = __instance.ActiveSelf && ____currentTab == ModsTab;
                page.Show(show);
                if (show)
                    page.Tick();
            }
            catch (Exception e)
            {
                Attached.Remove(attachment);
                ____currentTab = SettingsWindowOptionsTabs.Audio;
                Plugin.Log.LogError($"The Mods tab failed and is hidden until the menu is rebuilt: {e}");
                try
                {
                    page.SetActive(false);
                }
                catch (Exception)
                {
                    // Ignored: the error is logged and the Audio page is shown.
                }
            }
        }
    }
}
