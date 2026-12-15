using System;
using System.Runtime.CompilerServices;
using HarmonyLib;
using KleiWidgets;
using ModMenu.UI;
using View;

namespace ModMenu.Patches
{
    /// <summary>
    /// Adds the "Mods" tab to the game's options page (<see cref="SettingsWindowOptions"/>), which
    /// both the main menu and the in-game pause menu open. The game picks the visible page by
    /// comparing each tab button's context value with <c>_currentTab</c>; our button uses a value
    /// past the game's six, so the game hides all of its own pages when it is selected.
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

        // One page per options widget; a new one is built with every scene.
        private static readonly ConditionalWeakTable<SettingsWindowOptions, ModsTabPage> Pages =
            new ConditionalWeakTable<SettingsWindowOptions, ModsTabPage>();

        [HarmonyPostfix]
        [HarmonyPatch("Init")]
        private static void InitPostfix(SettingsWindowOptions __instance,
            WidgetCache<ImageTextButtonWidget> ____tabsCache, SettingsWindowOptions_Audio ____audioTab)
        {
            try
            {
                ____tabsCache.GetWidget().SetText("Mods").SetContextData(ModsTab);

                // Seven tabs share the row the game sized for six.
                int count = ____tabsCache.Widgets.Count;
                float width = (TabRowWidth - (count - 1) * TabSpacing) / count;
                foreach (ImageTextButtonWidget tab in ____tabsCache.Widgets)
                    tab.SetWidth(width);

                Widget frame = ____audioTab.Parent;
                Pages.Remove(__instance);
                Pages.Add(__instance, frame.AddChild(new ModsTabPage()));
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Could not add the Mods tab: {e}");
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(nameof(SettingsWindowOptions.Update))]
        private static void UpdatePostfix(SettingsWindowOptions __instance, ref SettingsWindowOptionsTabs ____currentTab)
        {
            if (!Pages.TryGetValue(__instance, out ModsTabPage page))
                return;
            try
            {
                bool show = __instance.ActiveSelf && ____currentTab == ModsTab;
                page.Show(show);
                if (show)
                    page.Tick();
            }
            catch (Exception e)
            {
                Pages.Remove(__instance);
                ____currentTab = SettingsWindowOptionsTabs.Audio;
                Plugin.Log.LogError($"The Mods tab failed and is hidden until the menu is rebuilt: {e}");
                try
                {
                    page.SetActive(false);
                }
                catch (Exception)
                {
                    // Best effort: the page is already broken and logged; the tab switch above
                    // shows the Audio page either way.
                }
            }
        }
    }
}
