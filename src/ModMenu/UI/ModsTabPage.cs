using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using KleiWidgets;
using ModMenu.Config;
using ModMenu.Updates;
using UnityEngine;
using View;
using static ModMenu.UI.UiStyle;

namespace ModMenu.UI
{
    /// <summary>
    /// The "Mods" tab page, in one of two layouts (Mod Menu's Layout option): a list of mods on
    /// the left with the picked mod's <see cref="ModSection"/> on the right, or every mod's section
    /// on one scrolling page. Built when the tab is opened; afterwards only rows whose setting
    /// changed are refreshed.
    /// </summary>
    internal sealed class ModsTabPage : ContainerWidget
    {
        private const float SideInset = 40f;
        private const float BottomInset = 20f;
        private const float ListWidth = 440f;
        private const float PaneGap = 40f;
        private const float ModButtonHeight = 90f;

        // Remembered for the rest of the game session: the picked mod, and the mods whose advanced
        // settings are shown (each mod has its own box, off by default).
        private static string _selectedGuid;
        private static readonly HashSet<string> AdvancedShown = new HashSet<string>();

        private readonly ScrollWidget _listScroll;
        private readonly VerticalLayoutContainer _modList;
        private readonly ScrollWidget _settingsScroll;
        private readonly VerticalLayoutContainer _content;
        private readonly ScrollAnchor _listAnchor;
        private readonly ScrollAnchor _settingsAnchor;

        private List<ModConfig> _mods = new List<ModConfig>();
        private ModConfig _selected;
        private readonly Dictionary<ConfigEntryBase, (EntryRow Row, ModSection Section)> _rows =
            new Dictionary<ConfigEntryBase, (EntryRow, ModSection)>();
        private readonly List<EntryRow> _tickingRows = new List<EntryRow>();

        // Reused every frame.
        private readonly HashSet<ModSection> _changedSections = new HashSet<ModSection>();
        private readonly Action<ConfigEntryBase> _onSettingChanged;

        private bool _built;
        private bool _rebuildRequested;
        private KeybindCapture _capture;
        private int _lastShownFrame = -10;
        private int _updateRevision;

        public ModsTabPage()
        {
            SetName("ModsTabPage");
            // Same placement as the game's own tab pages.
            StretchX();
            StretchY(100f);

            // Left (list layout only): one button per mod.
            _listScroll = AddChild(new ScrollWidget()).SetName("modListScroll")
                .StretchY(0f, BottomInset)
                .SetScrollBarVisibility(ScrollbarVisibility.AutoHide)
                .PlaceAt(SideInset, ListWidth);
            _modList = _listScroll.SetContentChildWidget(new VerticalLayoutContainer(Alignment.Top, 12f, 0f))
                .SetName("modList").StretchX().Top().SetAutofit(Axis.Vertical);

            // Right, or the whole width: the mod sections.
            _settingsScroll = AddChild(new ScrollWidget()).SetName("settingsScroll")
                .StretchY(0f, BottomInset)
                .SetScrollBarVisibility(ScrollbarVisibility.Permanent);
            _content = _settingsScroll.SetContentChildWidget(new VerticalLayoutContainer(Alignment.Top, 30f, 0f))
                .SetName("settingsLayout").StretchX().Top().SetAutofit(Axis.Vertical);

            _listAnchor = new ScrollAnchor(_listScroll);
            _settingsAnchor = new ScrollAnchor(_settingsScroll);
            _onSettingChanged = OnSettingChanged;

            // Escape while waiting for a key cancels the capture instead of closing the window.
            SetOnEscapeHandler(rightClick =>
            {
                if (_capture == null || rightClick)
                    return false;
                CancelCapture();
                return true;
            });
            SetActive(false);
        }

        private static bool SinglePage => Settings.Layout.Value == ModListLayout.SinglePage;

        /// <summary>
        /// Called every frame the options page updates. Rebuilds the page from the current values
        /// when it is shown again after a gap of more than one frame (the window was reopened).
        /// </summary>
        public void Show(bool show)
        {
            int frame = Time.frameCount;
            bool reopened = frame > _lastShownFrame + 1;
            if (show)
            {
                _lastShownFrame = frame;
                if (!ActiveSelf)
                {
                    SetActive(true);
                    reopened = true;
                }
                if (reopened)
                    Rebuild();
            }
            else if (ActiveSelf)
            {
                SetActive(false);
                CancelCapture();
            }
        }

        /// <summary>Per-frame work while the tab is open: changed settings, sliders, key capture.</summary>
        public void Tick()
        {
            if (!_built)
                return;
            _listAnchor.Tick();
            _settingsAnchor.Tick();

            ConfigWatcher.Drain(_onSettingChanged);
            if (_rebuildRequested || _updateRevision != UpdateChecker.Revision)
            {
                Rebuild();
                return;
            }
            foreach (ModSection section in _changedSections)
                section.RefreshResetButton();
            _changedSections.Clear();

            // Backwards: rows that stop ticking are removed on the way.
            for (int i = _tickingRows.Count - 1; i >= 0; i--)
            {
                EntryRow row = _tickingRows[i];
                row.Run(row.Tick);
                if (row.Tick == null)
                    _tickingRows.RemoveAt(i);
            }
            if (_capture != null)
                PollCapture();
        }

        private void OnSettingChanged(ConfigEntryBase entry)
        {
            // Applies a new layout one frame after the dropdown chose it.
            if (entry == Settings.Layout)
                _rebuildRequested = true;
            if (_rows.TryGetValue(entry, out (EntryRow Row, ModSection Section) found))
            {
                found.Row.Run(found.Row.Refresh);
                _changedSections.Add(found.Section);
            }
        }

        public void StartCapture(EntryRow row)
        {
            CancelCapture();
            _capture = new KeybindCapture(row);
        }

        public void CancelCapture()
        {
            EndCapture(null);
        }

        private void PollCapture()
        {
            switch (_capture.Poll(out KeyboardShortcut shortcut))
            {
                case KeybindCapture.Result.Captured:
                    EndCapture(shortcut);
                    break;
                case KeybindCapture.Result.Cleared:
                    EndCapture(KeyboardShortcut.Empty);
                    break;
            }
        }

        private void EndCapture(KeyboardShortcut? shortcut)
        {
            if (_capture == null)
                return;
            EntryRow row = _capture.Row;
            _capture = null;
            row.Run(() => row.OnCaptureEnded?.Invoke(shortcut));
        }

        /// <summary>Reads the mods, applies the layout and builds everything.</summary>
        private void Rebuild()
        {
            _rebuildRequested = false;
            _updateRevision = UpdateChecker.Revision;
            ConfigWatcher.Clear();
            ConfigWatcher.Watch(Settings.Layout.ConfigFile);
            _mods = ModConfig.ReadAll();

            bool singlePage = SinglePage;
            _listScroll.SetActive(!singlePage);
            _settingsScroll.StretchX(singlePage ? SideInset : SideInset + ListWidth + PaneGap, SideInset);

            _listAnchor.Save();
            BuildModList(singlePage);
            _listAnchor.Restore();

            _selected = _mods.FirstOrDefault(m => m.Guid == _selectedGuid) ?? _mods.FirstOrDefault();
            BuildContent(keepScroll: true);
            _built = true;
        }

        private void BuildModList(bool singlePage)
        {
            _modList.DestroyAllChildren();
            if (singlePage)
                return;
            foreach (ModConfig mod in _mods)
            {
                string label = mod.Update == null
                    ? mod.Name
                    : $"{mod.Name}\n<size=70%><color={UpdateColorHex}>Update available</color></size>";
                _modList.AddChild(new ImageTextButtonWidget(label, UIGameStyles.MediumTextButton))
                    .SetName("modButton")
                    .StretchX()
                    .SetHeight(ModButtonHeight)
                    .SetFontSize(MinLabelFontSize, SmallFontSize)
                    .SetContextData(mod)
                    .SetTooltip($"{mod.Name} v{mod.Version}")
                    .AddOnClick(_ => Select(mod));
            }
        }

        /// <summary>Picks a mod in the list layout. Another mod starts at the top.</summary>
        private void Select(ModConfig mod)
        {
            _selected = mod;
            BuildContent(keepScroll: false);
        }

        /// <summary>
        /// Fills the settings area: the picked mod, or every mod on the single page. With
        /// <paramref name="keepScroll"/> the view stays where it was.
        /// </summary>
        private void BuildContent(bool keepScroll)
        {
            if (keepScroll)
                _settingsAnchor.Save();
            CancelCapture();
            if (_selected != null)
                _selectedGuid = _selected.Guid;
            foreach (Widget child in _modList.Children)
            {
                if (child is ImageTextButtonWidget button)
                    button.SetToggle(button.GetContextData<ModConfig>() == _selected);
            }

            _rows.Clear();
            _tickingRows.Clear();
            _changedSections.Clear();
            _content.DestroyAllChildren();
            if (_mods.Count == 0)
            {
                AddText(_content, "No mods with settings were found.", HeadingFontSize, DimTextColor, 0f);
                _settingsAnchor.ToTop();
                return;
            }

            IEnumerable<ModConfig> shown = SinglePage ? _mods : new[] { _selected };
            bool first = true;
            foreach (ModConfig mod in shown)
            {
                if (!first)
                {
                    _content.AddChild(new ImageWidget(UIResources.Instance.Settingsscreen_Separator))
                        .SetNativeSize().SetPivot(Alignment.TopCenter).CenterX();
                }
                first = false;
                AddSection(mod);
            }

            if (keepScroll)
                _settingsAnchor.Restore();
            else
                _settingsAnchor.ToTop();
        }

        private void AddSection(ModConfig mod)
        {
            try
            {
                var section = new ModSection(_content, mod, AdvancedShown.Contains(mod.Guid), this, ToggleAdvanced);
                foreach (EntryRow row in section.Rows)
                {
                    _rows[row.Info.Entry] = (row, section);
                    if (row.Tick != null)
                        _tickingRows.Add(row);
                }
            }
            catch (Exception e)
            {
                Plugin.Log.LogError($"Could not show the settings of {mod.Name}: {e}");
            }
        }

        private void ToggleAdvanced(ModSection section, bool show)
        {
            if (!section.IsAlive)
                return;
            if (show)
                AdvancedShown.Add(section.Mod.Guid);
            else
                AdvancedShown.Remove(section.Mod.Guid);
            // What is above the box keeps its place on screen.
            _settingsAnchor.Save();
            section.ShowAdvanced(show);
            _settingsAnchor.Restore();
        }
    }
}
