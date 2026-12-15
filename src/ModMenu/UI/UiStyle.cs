using KleiWidgets;
using View;

namespace ModMenu.UI
{
    /// <summary>
    /// Colours and sizes shared by the Mods tab, in the Settings window's units (its canvas is 2160
    /// tall). A settings row is about 1570 wide beside the mod list: label, control, slider
    /// number, restart note.
    /// </summary>
    internal static class UiStyle
    {
        public const uint TextColor = 0xF8FFB2;    // the game's label colour
        public const uint DimTextColor = 0xA4A577; // the game's secondary text colour

        public const float LabelWidth = 600f;
        public const float LabelFontSize = 46f;
        public const float MinLabelFontSize = 28f;
        public const float ControlWidth = 520f;
        public const float NumberWidth = 130f;
        public const float RowHeight = 60f;

        public const float HeadingFontSize = 44f;
        public const float SmallFontSize = 40f;
        public const float CategoryIndent = 60f;
        public const float NoteIndent = 100f;

        /// <summary>
        /// Puts a widget <paramref name="left"/> units from its parent's left edge with a fixed
        /// width. Left() anchors to the left edge (so SetWidth sets a real width), but its offset
        /// depends on the current width, so it is applied again once the width is set.
        /// </summary>
        public static T PlaceAt<T>(this T widget, float left, float width) where T : Widget
        {
            widget.Left(left);
            widget.SetWidth(width);
            widget.Left(left);
            return widget;
        }

        /// <summary>A left-aligned, word-wrapped text line that grows to fit its text.</summary>
        public static LabelWidget AddText(Widget parent, string text, float fontSize, uint color, float indent)
        {
            return parent.AddChild(new LabelWidget(text, UIGameStyles.LargeLabel))
                .SetPivot(Widget.Alignment.TopLeft)
                .SetFontSize(fontSize)
                .SetTextColor(color)
                .SetAutofit(Widget.Axis.Vertical)
                .StretchX(indent, 0f);
        }
    }
}
