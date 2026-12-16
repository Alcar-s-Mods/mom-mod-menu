# Mod Menu for Mind Over Magic

**Change your mods' settings in game: Mod Menu adds a Mods tab to the game's Settings window, so you never have to edit a `.cfg` file again.**

Download: [GitHub Releases](../../releases) · [Nexus Mods](https://www.nexusmods.com/mindovermagic/mods/8)

![The Mods tab in Mind Over Magic's Settings window](docs/images/mod-menu-settings.png)

## What it does

In the normal game, the only way to change a BepInEx mod's settings is to quit, find its `.cfg` file in the `BepInEx\config` folder, edit it in a text editor and start the game again.

With Mod Menu:

- **A Mods tab in the game's own Settings window**, from the main menu and from the pause menu, built from the game's own buttons, sliders and checkboxes so it looks like part of the game.
- **Every BepInEx mod's settings appear automatically.** Mods don't need to support Mod Menu; those that do (all of Alcar's mods) also give their settings plain names, helpful tooltips and readable choices.
- **The right control for each setting:** checkboxes for on/off, dropdowns for choices, sliders for numbers with a range, text fields for anything else, and a "press a key" button for key bindings.
- **Changes are saved straight away**, to the same `.cfg` file you would otherwise edit.
- **Reset to defaults** for each mod, after a confirmation.
- Settings that only take effect after a restart say "(restart required)".
- **Update checks:** when a newer version of one of your mods is out, its entry in the Mods tab says so, with buttons that open its download page. Works for Alcar's mods and any other mod that supports it. Nothing is downloaded or installed for you.

## How to use it

Open **Settings** from the main menu or the pause menu and pick the **Mods** tab (after Misc).

- **Pick a mod** in the list on the left to see its settings on the right, grouped by category. Mod Menu itself is first; the other mods follow in alphabetical order. The tab remembers which mod you picked until you quit the game.
- **Hover a setting** to see what it does.
- **Key bindings:** click the button, then press the key (hold Ctrl, Shift or Alt for a combination). Esc cancels, Backspace clears the binding.
- **Show advanced settings** appears on mods that have settings their author marked as advanced. It shows them for that mod only.
- **Reset to defaults** (beside a mod's name) puts all the settings of that mod you can see back to their defaults.
- Prefer one long page? Set Mod Menu's **Layout** to "One scrolling page" (see [Settings](#settings)).

### When the game updates

Mod Menu only adds a tab; it changes nothing else in the game. Still, **it switches itself off on any game version it hasn't been tested on**, and shows a short notice at the top of the screen saying so. The Settings window is then the game's own until an updated Mod Menu is released. Your other mods keep working; you just change their settings in their `.cfg` files in the meantime.

### Your saves

Mod Menu doesn't add anything to your save files. You can add or remove it at any time.

## How to install

**You need:**
- **Mind Over Magic** on Steam, version **v1.0.546** (shown in the game's log as `v1.0.546-1462-fnf-steam`).
- **BepInEx 5**, the free mod loader most Unity game mods use. Version 5.4.23.6 has been tested.

**Steps:**
<!-- shared:install-bepinex -->
1. **Find your game folder.** In Steam, right-click Mind Over Magic → *Manage* → *Browse local files*. The folder that opens is your game folder.
2. **Install BepInEx 5** (skip this if you already have it). Go to the [BepInEx releases page](https://github.com/BepInEx/BepInEx/releases), find the latest **5.4.x** release (not 6), and download the file ending in **win_x64.zip**. Unzip everything into your game folder, so that `winhttp.dll` and a `BepInEx` folder sit next to `mindovermagic.exe`.
3. **Start the game once**, wait for the main menu, then quit. This lets BepInEx set itself up.
<!-- /shared:install-bepinex -->

4. **Install Mod Menu.** Download `ModMenu-<version>.zip` from the [Releases](../../releases) page or from the mod's [Nexus Mods page](https://www.nexusmods.com/mindovermagic/mods/8), and unzip it into your game folder. It puts the mod at `BepInEx\plugins\ModMenu\ModMenu.dll`.
5. **Play!** Open Settings: there is now a **Mods** tab after Misc.

**To uninstall:** delete the folder `<game folder>\BepInEx\plugins\ModMenu`. Your other mods' settings stay in their `.cfg` files.

## Settings

Mod Menu has its own settings, shown first in the Mods tab:

**General**
- **Layout**: how the tab lists your mods. *Mod list on the left* (default) shows one mod at a time; *One scrolling page* shows every mod's settings one after another, each with its own header, Reset to defaults and Show advanced settings.
- **Check for updates** (on by default): each time the game starts, looks up the latest version of every installed mod that supports it (Alcar's mods, and other mods whose authors added the [one-line opt-in](#update-checks)). A mod with a newer version gets "Update available" in the mod list, and its page says "Version X is available" with **GitHub** (or **Download page**) and **Nexus Mods** buttons that open the page in your browser. See the [FAQ](#faq) for exactly what it does.

**Advanced** (tick Show advanced settings to see it)
- **Run on untested game version** (off by default): lets Mod Menu run on a game version it hasn't been tested on, at your own risk. Takes effect after restarting the game.

**Without the menu:** the same settings are in `<game folder>\BepInEx\config\com.alcar.mom.modmenu.cfg` (`Layout = ModList` or `SinglePage`; `CheckForUpdates = true` or `false`; `RunOnUntestedGameVersion = true` or `false`).

## FAQ

**Do my other mods need to support Mod Menu?**
No. Every BepInEx mod that has settings shows up. Mods that support it simply read better: plain names, tooltips written for the menu and readable choices.

**A mod's setting shows as plain text I can't change. Why?**
That mod draws its own custom control for ConfigurationManager, which can't run inside the game's menu, or uses a type Mod Menu can't edit yet. Change it in the mod's `.cfg` file instead.

**What does the update check send, and how do I turn it off?**
Nothing about you. Each time the game starts, Mod Menu reads the public release page of each installed mod that supports update checks (usually its GitHub releases; a mod author can name their own file instead) and compares the version with the one you have. It sends no ID, no list of your mods and no game details, and counts nothing. Mods that don't support it are never looked up. If a page can't be reached (for example, offline), Mod Menu shows what it found last time. To turn it off, untick **Check for updates** on Mod Menu's page, or set `CheckForUpdates = false` in its `.cfg` file.

<!-- shared:reporting-a-bug -->
## Reporting a bug

Found a problem? Please let me know, either on the [Issues](../../issues) page here on GitHub or in the Bugs tab of the mod's Nexus Mods page. Include:

- your game version and your Mod Menu version,
- what happened, and what you expected to happen,
- the file `<game folder>\BepInEx\LogOutput.log` from the session where it happened (drag it into the issue or attach it to your post).
<!-- /shared:reporting-a-bug -->

## Notes for modders

You don't need to reference this mod. Bind your settings with BepInEx's normal `Config.Bind`, and they appear in the Mods tab.

### Menu text vs .cfg text
Players read your settings in two places: in the `.cfg` file, if they edit it by hand, and in the Mods tab. Each can have its own wording:

| What | Where you write it | Shown in | Example |
|---|---|---|---|
| Description for file editors | the `ConfigDescription` text, as usual | `.cfg` file (and the tooltip, if you give no menu text) | "Set to true to keep fully rested mages in bed..." |
| Menu tooltip | the `Description` field of your `ConfigurationManagerAttributes` | Mods tab tooltip | "Tick to keep fully rested mages in bed..." |
| Menu name | the `DispName` field | Mods tab row label | "Stay in bed until sleep ends" |
| Choice labels | `[Description("...")]` on each enum member | Mods tab dropdown | "Stay in the same room" |

The menu tooltip uses the standard `Description` field, so players using BepInEx.ConfigurationManager see the same text.

Without these hints the tab turns your keys, sections and enum values into words (`IdleMode` becomes "Idle mode", `GameDefault` becomes "Game default"). That is only a fallback; names you choose read better.

```csharp
using System.ComponentModel;
using BepInEx.Configuration;

public enum IdleMode
{
    [Description("Game default")] GameDefault,
    [Description("Stay in the same room")] SameArea,
    [Description("Go to their bedroom")] Bedroom,
}

// A copy of this class goes in your mod; only declare the fields you use.
internal sealed class ConfigurationManagerAttributes
{
    public string DispName;
    public string Description;
    public int? Order;
    public bool? IsAdvanced;
}

// In your plugin's Awake():
StayInBed = Config.Bind("Sleep", "StayInBedUntilSleepEnds", true, new ConfigDescription(
    "Set to true to keep fully rested mages in bed until the Sleeping hours end. Player orders still wake them.",
    null, new ConfigurationManagerAttributes
    {
        DispName = "Stay in bed until sleep ends",
        Description = "Tick to keep fully rested mages in bed until the Sleeping hours end. Player orders still wake them.",
    }));

Idle = Config.Bind("Idle", "IdleMode", IdleMode.SameArea, new ConfigDescription(
    "Where a mage waits when a blocked hour leaves them nothing to do: GameDefault, SameArea or Bedroom.",
    null, new ConfigurationManagerAttributes
    {
        DispName = "Where idle mages wait",
        Description = "Where a mage waits when a blocked hour leaves them nothing to do.",
        Order = 10,
    }));
```

### Everything the tab understands
- **Ranges and lists:** `AcceptableValueRange<int/float/double>` gives a slider (whole numbers snap to steps). `AcceptableValueList<T>` gives a dropdown. Enum dropdowns use each member's `[Description]` when it has one.
- **Types:** `bool`, enums (not `[Flags]` enums yet, which show read-only), `KeyboardShortcut`, and anything `TomlTypeConverter` can convert. Any other type is shown read-only.
- **Display hints:** copy a `ConfigurationManagerAttributes` class into your mod (the [BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager) convention) and pass an instance as a tag in `ConfigDescription`. It is found by class name and read by reflection, and you only need to declare the fields you use:
  - `Browsable` (`false` hides the setting)
  - `ReadOnly`
  - `IsAdvanced`
  - `Order` (higher first within a category)
  - `Category` (overrides the section)
  - `DispName`
  - `Description` (the tooltip; the `.cfg` keeps the `ConfigDescription` text)
  - `DefaultValue` (what Reset to defaults uses)
  - `HideDefaultButton` (Reset to defaults leaves the setting alone)
  - `ShowRangeAsPercent`
  - `ObjToStr`
  - `CustomDrawer` (IMGUI drawers can't run in the game's UI, so the value is shown read-only)

  A plain `"Advanced"` string tag also marks a setting as advanced.
- **Restart note:** shown when the description contains "restart", or when a tag has a `bool` field or property named `RestartRequired`, `IsRestartRequired`, `RequiresRestart`, `RequireRestart` or `NeedsRestart` set to true.
- **Saving:** values are written through `ConfigEntryBase.BoxedValue`, so your `SettingChanged` handlers fire. If you set `SaveOnConfigSet = false`, the file is saved after each change anyway.
- **Threads:** `SettingChanged` fires on Unity's main thread when the player changes something in the tab. Move the work to the simulation thread yourself if your handler touches simulation state.

### Update checks
Mod Menu can tell players when your mod has a newer version. Add one line to your mod (no reference to Mod Menu needed; without Mod Menu it does nothing):

```csharp
[assembly: AssemblyMetadata("ModMenu.UpdateUrl", "https://github.com/you/your-mod")]
// Optional: a Nexus Mods button.
[assembly: AssemblyMetadata("ModMenu.NexusUrl", "https://www.nexusmods.com/mindovermagic/mods/123")]
```

Or in your csproj: `<ItemGroup><AssemblyMetadata Include="ModMenu.UpdateUrl" Value="https://github.com/you/your-mod" /></ItemGroup>`.

- **A GitHub repository** (`https://github.com/owner/repo`): Mod Menu reads its latest release (not drafts or pre-releases). Tag your releases with the version, such as `v1.2.0` or `1.2.0`; anything after `-` or `+` is ignored.
- **Your own file** (any `https` address) containing `{ "version": "1.2.0", "url": "https://your download page" }`.

The version is compared with your `BepInPlugin` version. Only `https` addresses are used, and only the version number and the links are taken from the answer. Mod Menu looks each mod up once per game launch, with one plain request.

### Code layout
`src/ModMenu/`:
- `Plugin.cs`: entry point, game version check, applies the patch.
- `Settings.cs`, `ConfigurationManagerAttributes.cs`: this mod's own options (Layout, CheckForUpdates, RunOnUntestedGameVersion).
- `Updates/UpdateChecker.cs`: the update check: reads each mod's `ModMenu.UpdateUrl`, looks it up once per launch in a coroutine and keeps the last results in `BepInEx\cache` for offline launches.
- `VersionNotice.cs`: on-screen notice on an untested game version.
- `Patches/SettingsMenuPatches.cs`: postfixes on `View.SettingsWindowOptions.Init` (adds the tab button and page; seven tabs share the row the game sized for six) and `Update` (shows the page when the Mods tab is selected).
- `UI/ModsTabPage.cs`: the tab page in either layout. It is built when the tab opens, then refreshes only the rows whose setting changed.
- `UI/ModSection.cs`: one mod's part of the page: name header, Reset to defaults (with the game's own OK/Cancel dialog, `PopupScreen2`), Show advanced settings, its rows by category.
- `UI/EntryRowFactory.cs`, `UI/EntryRow.cs`: one row per setting, from the game's `KleiWidgets` and its `SettingsWindowOptions.CreateLabeledWidget` / `CreateSliderWidget` builders.
- `UI/KeybindCapture.cs`: key capture for `KeyboardShortcut` settings.
- `UI/ScrollAnchor.cs`: keeps a scroll list in place while its content changes.
- `UI/UiStyle.cs`: shared colours, sizes and small layout helpers.
- `Config/ModConfig.cs`: the loaded plugins that have settings.
- `Config/EntryInfo.cs`: reads `ConfigurationManagerAttributes` by reflection (cached per type).
- `Config/ConfigValues.cs`: formatting, parsing and writing values; readable names for keys, sections and enum values.
- `Config/ConfigWatcher.cs`: collects `SettingChanged` events from any thread for the page.

### Building
```
dotnet build src/ModMenu -c Release
```
The game path defaults to `C:\Program Files (x86)\Steam\steamapps\common\MindOverMagic`. To use a different path, pass `-p:GameDir=...` or create `src/ModMenu/GameDir.props` (git-ignored). `tools\package.ps1` builds a release zip in `dist\` and refuses a DLL that contains local paths or names. A build never writes into the game folder unless you pass `-p:CopyToGame=true`.

<!-- shared:ai-disclosure -->
## AI disclosure

I have coding experience, and I use AI (Anthropic's Claude) extensively when creating my mods. All of the code is ultimately reviewed by me and tested extensively in game before I release it to the public.

— Alcar
<!-- /shared:ai-disclosure -->

<!-- shared:other-mods -->
## Other mods by Alcar

All of my Mind Over Magic mods work together and are designed to be changed in game through Mod Menu.

- **[Emergency Task Priority](https://github.com/Alcar-s-Mods/mom-emergency-task-priority)** ([Nexus Mods](https://www.nexusmods.com/mindovermagic/mods/11)): adds Emergency (!!) to Task Priority, so any task can be rushed without waking sleeping mages.
- **[Storage Manager](https://github.com/Alcar-s-Mods/mom-storage-manager)** ([Nexus Mods](https://www.nexusmods.com/mindovermagic/mods/10)): name your chests, see which are full or overallocated, and manage every chest and item from one Storage window.
- **[Schedule Fix](https://github.com/Alcar-s-Mods/mom-schedule-fix)** ([Nexus Mods](https://www.nexusmods.com/mindovermagic/mods/9)): mages stay close to home during their Sleep, Eating and Recreation blocks instead of running off to do chores.
<!-- /shared:other-mods -->

<!-- shared:credits-license -->
## Credits and license

Made by **Alcar**. Mod Menu is released under the MIT license; see [LICENSE](LICENSE).

This is an unofficial fan mod. It is not made, endorsed or supported by Sparkypants or Klei, and is not affiliated with them. Mind Over Magic belongs to its owners. This repository contains no game files.
<!-- /shared:credits-license -->
