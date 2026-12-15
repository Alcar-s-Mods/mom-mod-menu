using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using KleiWidgets;
using ModMenu.Config;
using View;
using static ModMenu.UI.UiStyle;

namespace ModMenu.UI
{
    /// <summary>
    /// One mod's part of the Mods tab: a name header with Reset to defaults, the Show advanced
    /// settings box (only for mods that have advanced settings), then its settings by category.
    /// Advanced rows are built once and only hidden or shown, so the box never rebuilds the page.
    /// </summary>
    internal sealed class ModSection
    {
        private const float HeaderHeight = 80f;
        private const float ResetButtonHeight = 70f;
        private const float ResetButtonReserve = 520f; // header width kept free for the button

        private readonly ImageTextButtonWidget _resetAll;
        private readonly List<Widget> _advancedOnly = new List<Widget>();
        private readonly Widget _onlyAdvancedNote;

        public ModConfig Mod { get; }
        public List<EntryRow> Rows { get; } = new List<EntryRow>();

        /// <summary>False once the page has been rebuilt and this section's widgets are gone.</summary>
        public bool IsAlive => !_resetAll.HasFlag(Widget.Flags.IsDestroyed);

        /// <param name="onAdvancedToggled">Called when the player ticks or unticks Show advanced settings.</param>
        public ModSection(Widget parent, ModConfig mod, bool showAdvanced, ModsTabPage page,
            Action<ModSection, bool> onAdvancedToggled)
        {
            Mod = mod;
            _resetAll = AddHeader(parent);
            if (mod.HasAdvanced)
            {
                SettingsWindowOptions.CreateLabeledWidget(parent, "Show advanced settings",
                        new CheckboxWidget(UIDefaultStyles.Checkbox), LabelWidth, LabelFontSize)
                    .SetToggle(showAdvanced)
                    .AddOnToggled(box => onAdvancedToggled(this, box.IsToggled));
            }
            if (mod.OnlyAdvanced)
                _onlyAdvancedNote = AddText(parent, "This mod only has advanced settings.", SmallFontSize, DimTextColor, NoteIndent);
            AddRows(parent, page);
            ShowAdvanced(showAdvanced);
        }

        private ImageTextButtonWidget AddHeader(Widget parent)
        {
            ContainerWidget header = parent.AddChild(new ContainerWidget()).SetName("header").StretchX().SetHeight(HeaderHeight);
            header.AddChild(new LabelWidget($"{Mod.Name}  <size=70%>v{Mod.Version}</size>", UIGameStyles.LargeLabel))
                .SetName("title")
                .SetPivot(Widget.Alignment.MiddleLeft)
                .SetFontSize(36f, 56f)
                .SetTextColor(TextColor)
                .StretchY()
                .StretchX(0f, ResetButtonReserve);
            ImageTextButtonWidget reset = header.AddChild(new ImageTextButtonWidget("Reset to defaults", UIGameStyles.MediumTextButton))
                .SetName("resetAllButton")
                .SetPivot(Widget.Alignment.MiddleRight)
                .SetHeight(ResetButtonHeight)
                .SetMargins(40f, 0f)
                .SetAutofit(Widget.Axis.Horizontal)
                .SetTooltip("Put every setting of this mod shown below back to its default.")
                .AddOnClick(_ => ConfirmResetAll());
            reset.Right(20f);
            reset.CenterY();
            return reset;
        }

        // Categories keep the order their first setting was bound in; settings inside a category
        // go by Order (higher first, the ConfigurationManager rule), then by name.
        private void AddRows(Widget parent, ModsTabPage page)
        {
            foreach (IGrouping<string, EntryInfo> category in Mod.Entries.GroupBy(e => e.Category))
            {
                Widget heading = AddText(parent, category.Key, HeadingFontSize, DimTextColor, CategoryIndent);
                if (category.All(e => e.IsAdvanced))
                    _advancedOnly.Add(heading);
                foreach (EntryInfo info in category.OrderByDescending(e => e.Order).ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase))
                {
                    try
                    {
                        EntryRow row = EntryRowFactory.Create(parent, info, page);
                        Rows.Add(row);
                        if (info.IsAdvanced)
                            _advancedOnly.Add(row.Root);
                    }
                    catch (Exception e)
                    {
                        ConfigDefinition definition = info.Entry.Definition;
                        Plugin.Log.LogError($"Could not show [{definition.Section}] {definition.Key} of {Mod.Name}: {e}");
                    }
                }
            }
        }

        public void ShowAdvanced(bool show)
        {
            foreach (Widget widget in _advancedOnly)
                widget.SetActive(show);
            _onlyAdvancedNote?.SetActive(!show);
            RefreshResetButton();
        }

        /// <summary>Enables Reset to defaults only while a setting it would change is off its default.</summary>
        public void RefreshResetButton()
        {
            _resetAll.SetButtonEnabled(ResettableRows().Any(r => !ConfigValues.IsDefault(r.Info)));
        }

        // Settings Reset to defaults changes: shown, editable, not opted out with HideDefaultButton.
        private IEnumerable<EntryRow> ResettableRows()
        {
            return Rows.Where(r => r.Editable && !r.Info.HideDefaultButton && r.Root.ActiveSelf);
        }

        private void ConfirmResetAll()
        {
            // The game's own OK/Cancel dialog; reset straight away if it is missing.
            if (UIManager.Instance.GetRootScreenWidget<PopupScreen2>() == null)
            {
                ResetAll();
                return;
            }
            PopupScreen2.ShowSimpleOkCancel("Reset to defaults",
                $"Put all settings of {Mod.Name} shown here back to their defaults?",
                ok =>
                {
                    if (ok)
                        ResetAll();
                });
        }

        private void ResetAll()
        {
            // The page may have been rebuilt while the dialog was open.
            if (!IsAlive)
                return;
            foreach (EntryRow row in ResettableRows().ToList())
            {
                if (!ConfigValues.IsDefault(row.Info))
                    ConfigValues.TrySet(row.Info.Entry, row.Info.DefaultValue);
                row.Run(row.Refresh);
            }
            RefreshResetButton();
        }
    }
}
