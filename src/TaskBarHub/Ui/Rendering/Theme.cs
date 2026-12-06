using SFML.Graphics;

namespace TaskBarHub.Ui.Rendering;

public static class Theme
{
    public static readonly Color Background = new(28, 29, 34);
    public static readonly Color Bar = new(38, 40, 46);
    public static readonly Color Row = new(40, 42, 49);
    public static readonly Color RowHover = new(54, 57, 66);
    public static readonly Color Button = new(62, 66, 77);
    public static readonly Color Accent = new(88, 140, 255);
    public static readonly Color Text = new(232, 234, 238);
    public static readonly Color Muted = new(148, 153, 163);
    public static readonly Color Danger = new(214, 72, 72);
    public static readonly Color Warning = new(232, 182, 84);
    public static readonly Color Badge = new(220, 53, 69);

    public const float TopBarHeight = 44f;
    public const float Padding = 12f;
    public const float SectionHeaderHeight = 30f;
    public const float SectionGap = 14f;
    public const float EntryRowHeight = 40f;
    public const float WindowRowHeight = 34f;
    public const float RowGap = 4f;
    public const float EntryIconSize = 24f;
    public const float WindowIconSize = 20f;
    public const float DropHintHeight = 64f;
    public const float ScrollStep = 40f;

    public const uint TitleFontSize = 17;
    public const uint HeaderFontSize = 13;
    public const uint EntryFontSize = 15;
    public const uint WindowFontSize = 14;
    public const uint SmallFontSize = 12;
}
