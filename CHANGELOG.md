# Changelog

## 1.1.0

For Mind Over Magic v1.0.546.

- **Check for updates** (new setting, on by default): each time the game starts, Mod Menu looks up the latest version of every installed mod that supports it. A mod with a newer version shows "Update available" in the mod list, and its page shows the new version with buttons to its download page and Nexus Mods page. Only the mods' public release pages are read; nothing about you or your game is sent. Untick the setting to turn it off.
- **For modders:** one line in your mod (`AssemblyMetadata("ModMenu.UpdateUrl", ...)`, no dependency on Mod Menu) turns on update checks for it, from your GitHub releases or your own file. See "Update checks" in the README.

## 1.0.0 (first release)

For Mind Over Magic v1.0.546.

- Adds a **Mods** tab to the game's own Settings window, from the main menu and the pause menu.
- Every installed BepInEx mod's settings appear there automatically, with a matching control for each: checkbox, dropdown, slider, text field or key binding button.
- Changes are saved straight away to the mod's `.cfg` file.
- Pick a mod from the list on the left, or switch the Layout setting to see every mod on one scrolling page.
- Reset to defaults for each mod, Show advanced settings for mods that have them, and "(restart required)" on settings that need a restart.
- Mods that support Mod Menu (all of Alcar's mods) show plain names, menu tooltips and readable choices.
- The mod switches itself off, with an on-screen notice, after a game update it hasn't been tested on.
