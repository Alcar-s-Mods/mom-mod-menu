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
    /// Builds a row for one config entry from the game's own widgets and row builders, so the row
    /// looks like the built-in settings.
    /// </summary>
    internal static class EntryRowFactory
    {
        private const float NoteLeft = LabelWidth + ControlWidth + NumberWidth + 20f;
        private const float NoteWidth = 300f;
        private const float SliderLabelGap = 8f;

        // Integer ranges wider than this use the float slider: the game's integer slider walks
        // every divisor of the range each frame and draws a tick per step.
        private const int MaxIntegerSliderSpan = 100;

        private static readonly HashSet<Type> WholeNumberTypes =
            new HashSet<Type> { typeof(int), typeof(long), typeof(short), typeof(byte) };

        private static readonly HashSet<Type> NumberTypes =
            new HashSet<Type>(WholeNumberTypes) { typeof(float), typeof(double) };

        public static EntryRow Create(Widget parent, EntryInfo info, ModsTabPage page)
        {
            var row = new EntryRow { Info = info };
            ConfigEntryBase entry = info.Entry;
            Type type = entry.SettingType;
            AcceptableValueBase acceptable = entry.Description?.AcceptableValues;
            bool editable = !info.ReadOnly && !info.HasCustomDrawer;

            row.Editable = editable;
            Widget control;
            if (info.HasCustomDrawer || (type.IsEnum && type.IsDefined(typeof(FlagsAttribute), false)))
                control = AddReadOnlyText(parent, info, row);
            else if (type == typeof(bool))
                control = AddCheckbox(parent, info, row, editable);
            else if (type == typeof(KeyboardShortcut))
                control = AddKeybind(parent, info, row, page, editable);
            else if (TryGetList(acceptable, out object[] items))
                control = AddDropdown(parent, info, row, items, editable);
            else if (type.IsEnum)
                control = AddDropdown(parent, info, row, Enum.GetValues(type).Cast<object>().ToArray(), editable);
            else if (editable && NumberTypes.Contains(type) && TryGetRange(acceptable, out double min, out double max))
                control = type == typeof(int) && max - min <= MaxIntegerSliderSpan
                    ? AddIntegerSlider(parent, info, row, (int)min, (int)max)
                    : AddSlider(parent, info, row, (float)min, (float)max);
            else if (TomlTypeConverter.CanConvert(type))
                control = AddTextField(parent, info, row, editable);
            else
                control = AddReadOnlyText(parent, info, row);

            Widget container = control.Parent;
            if (info.RestartRequired)
                AddRestartNote(container);
            if (!string.IsNullOrEmpty(info.Description))
                container.SetRaycastTarget(true).SetTooltip(info.Description);
            row.Root = ChildOf(parent, container);
            row.Refresh();
            return row;
        }

        // The ancestor of a widget (or the widget itself) that sits directly under parent.
        private static Widget ChildOf(Widget parent, Widget widget)
        {
            while (widget.Parent != null && widget.Parent != parent)
                widget = widget.Parent;
            return widget;
        }

        // A labelled row from the game's own builder, with an auto-sizing label so long names fit.
        private static T Labeled<T>(Widget parent, EntryInfo info, T control) where T : Widget
        {
            T widget = SettingsWindowOptions.CreateLabeledWidget(parent, info.Name, control, LabelWidth, LabelFontSize);
            if (widget.Parent.Children.FirstOrDefault() is LabelWidget label)
                label.SetFontSize(MinLabelFontSize, LabelFontSize);
            return widget;
        }

        private static Widget AddCheckbox(Widget parent, EntryInfo info, EntryRow row, bool editable)
        {
            CheckboxWidget box = Labeled(parent, info, new CheckboxWidget(UIDefaultStyles.Checkbox))
                .SetEnabled(editable)
                .AddOnToggled(w =>
                {
                    ConfigValues.TrySet(info.Entry, w.IsToggled);
                    row.Refresh();
                });
            row.Refresh = () => box.SetToggle(info.Entry.BoxedValue is bool b && b);
            return box;
        }

        private static Widget AddDropdown(Widget parent, EntryInfo info, EntryRow row, object[] items, bool editable)
        {
            DropdownWidget<object> dropdown = Labeled(parent, info, new DropdownWidget<object>())
                .SetItemsFunc(() => items)
                .SetCustomToStringFunc((value, _, __) => value == null ? "" : ConfigValues.FormatChoice(info, value))
                .AddOnSelect(value =>
                {
                    ConfigValues.TrySet(info.Entry, value);
                    row.Refresh();
                })
                .SetDisabled(!editable);
            dropdown.PlaceAt(LabelWidth, ControlWidth);
            row.Refresh = () => dropdown.SetSelected(info.Entry.BoxedValue);
            return dropdown;
        }

        private static Widget AddIntegerSlider(Widget parent, EntryInfo info, EntryRow row, int min, int max)
        {
            int current = min;
            IntegerSliderWidget slider = Labeled(parent, info, new IntegerSliderWidget())
                .AddOnValueChanged((_, value) => current = value)
                .AddOnValueChangeCompleted((_, value) =>
                {
                    current = value;
                    ConfigValues.TrySet(info.Entry, value);
                });
            slider.PlaceAt(LabelWidth, ControlWidth);
            row.Refresh = () => current = Convert.ToInt32(info.Entry.BoxedValue);
            row.Tick = () => slider.Update(min, max, current, 1);
            return slider;
        }

        private static Widget AddSlider(Widget parent, EntryInfo info, EntryRow row, float min, float max)
        {
            Type type = info.Entry.SettingType;
            bool whole = WholeNumberTypes.Contains(type);
            float total = LabelWidth + ControlWidth + NumberWidth;

            // Same container as CreateLabeledWidget, but the game's slider brings its own label.
            ContainerWidget container = parent.AddChild(new ContainerWidget()).SetName("container")
                .StretchX(100f).SetAutofit(Widget.Axis.Vertical);
            LabeledSliderWidget slider = container.AddChild(SettingsWindowOptions.CreateSliderWidget())
                .SetLabel(info.Name)
                .SetFieldRatios(LabelWidth / total, ControlWidth / total, NumberWidth / total, SliderLabelGap)
                .SetNumberFormat(info.ShowRangeAsPercent ? "{0:P0}" : whole ? "{0:0}" : "{0:0.##}")
                .SetRange(min, max)
                .Top();
            if (whole)
                slider.SetSnapToRounding(1f);
            slider.PlaceAt(0f, total);
            slider.LabelWidget.SetFontSize(MinLabelFontSize, LabelFontSize);

            // The game's slider only moves its handle when told to.
            slider.AddOnValueChanged((_, value) => slider.SetValue(value));
            slider.AddOnValueChangeCompleted((_, value) =>
            {
                object boxed = whole
                    ? Convert.ChangeType(Math.Round(value), type)
                    : Convert.ChangeType(value, type);
                ConfigValues.TrySet(info.Entry, boxed);
                row.Refresh();
            });
            row.Refresh = () => slider.SetValue(Convert.ToSingle(info.Entry.BoxedValue));
            return slider;
        }

        private static Widget AddTextField(Widget parent, EntryInfo info, EntryRow row, bool editable)
        {
            TextEditWidget field = Labeled(parent, info, new TextEditWidget())
                .SetHeight(RowHeight)
                .SetReadonly(!editable);
            field.PlaceAt(LabelWidth, ControlWidth);
            field.AddOnEndEdit((_, text) =>
            {
                // Bad input reverts to the stored value.
                if (ConfigValues.TryParse(info.Entry, text, out object value))
                    ConfigValues.TrySet(info.Entry, value);
                field.SetText(ConfigValues.Format(info, info.Entry.BoxedValue));
            });
            row.Refresh = () =>
            {
                if (!field.IsFocused())
                    field.SetText(ConfigValues.Format(info, info.Entry.BoxedValue));
            };
            return field;
        }

        private static Widget AddKeybind(Widget parent, EntryInfo info, EntryRow row, ModsTabPage page, bool editable)
        {
            bool capturing = false;
            ImageTextButtonWidget button = Labeled(parent, info, new ImageTextButtonWidget(""))
                .SetHeight(RowHeight)
                .SetButtonEnabled(editable);
            button.PlaceAt(LabelWidth, ControlWidth);
            button.AddOnClick(_ =>
            {
                if (!editable)
                    return;
                if (capturing)
                {
                    page.CancelCapture();
                    return;
                }
                capturing = true;
                page.StartCapture(row);
                row.Refresh();
            });
            button.SetTooltip("Click, then press a key (with Ctrl, Shift or Alt if wanted). Esc cancels, Backspace clears.");
            row.OnCaptureEnded = shortcut =>
            {
                capturing = false;
                if (shortcut.HasValue)
                    ConfigValues.TrySet(info.Entry, shortcut.Value);
                row.Refresh();
            };
            row.Refresh = () => button.SetText(capturing
                ? "Press a key..."
                : ConfigValues.FormatShortcut(info.Entry.BoxedValue is KeyboardShortcut s ? s : KeyboardShortcut.Empty));
            return button;
        }

        private static Widget AddReadOnlyText(Widget parent, EntryInfo info, EntryRow row)
        {
            row.Editable = false;
            LabelWidget text = Labeled(parent, info, new LabelWidget(""))
                .SetHeight(RowHeight)
                .SetFontSize(MinLabelFontSize, SmallFontSize)
                .SetTextColor(DimTextColor);
            text.PlaceAt(LabelWidth, ControlWidth + NumberWidth);
            row.Refresh = () => text.SetText(ConfigValues.Format(info, info.Entry.BoxedValue));
            return text;
        }

        // "(restart required)" to the right of the control.
        private static void AddRestartNote(Widget container)
        {
            LabelWidget note = container.AddChild(new LabelWidget("(restart required)"))
                .SetName("restartNote")
                .SetTextColor(DimTextColor)
                .SetFontSize(26f, 34f)
                .SetSize(NoteWidth, RowHeight)
                .SetIgnoreInFitContent(Widget.Axis.All);
            note.CenterY();
            note.Left(NoteLeft);
        }

        // AcceptableValueRange<T> is generic, so its bounds are read by reflection.
        private static bool TryGetRange(AcceptableValueBase acceptable, out double min, out double max)
        {
            min = max = 0;
            Type type = acceptable?.GetType();
            if (type == null || !type.IsGenericType || type.GetGenericTypeDefinition() != typeof(AcceptableValueRange<>))
                return false;
            try
            {
                min = Convert.ToDouble(type.GetProperty("MinValue")?.GetValue(acceptable, null));
                max = Convert.ToDouble(type.GetProperty("MaxValue")?.GetValue(acceptable, null));
                return max > min;
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning($"Could not read the range of {type}; showing a text field instead. {e.GetBaseException().Message}");
                return false;
            }
        }

        private static bool TryGetList(AcceptableValueBase acceptable, out object[] items)
        {
            items = null;
            Type type = acceptable?.GetType();
            if (type == null || !type.IsGenericType || type.GetGenericTypeDefinition() != typeof(AcceptableValueList<>))
                return false;
            if (!(type.GetProperty("AcceptableValues")?.GetValue(acceptable, null) is Array values) || values.Length == 0)
                return false;
            items = values.Cast<object>().ToArray();
            return true;
        }
    }
}
