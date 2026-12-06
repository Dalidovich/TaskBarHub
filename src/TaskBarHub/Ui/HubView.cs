using SFML.Graphics;
using SFML.System;
using TaskBarHub.Core;
using TaskBarHub.Localization;
using TaskBarHub.Settings;
using TaskBarHub.Tracking;
using TaskBarHub.Ui.Actions;
using TaskBarHub.Ui.Rendering;

namespace TaskBarHub.Ui;

public sealed class HubView : IDisposable
{
    const string RemoveGlyph = "×";
    const string IncludeGlyph = "+";
    const string ExcludeGlyph = "−";

    readonly Font font;
    readonly Localizer localizer;
    readonly IconTextures icons;
    readonly TextFitter fitter;
    readonly Text text;
    readonly RectangleShape rectangle = new();
    readonly Sprite sprite = new();
    readonly List<HitRegion> topRegions = [];
    readonly List<HitRegion> contentRegions = [];
    float scroll;
    float contentHeight;
    float viewportHeight;
    Vector2f mouse = new(-1, -1);

    public HubView(Font font, Localizer localizer, IconTextures icons)
    {
        this.font = font;
        this.localizer = localizer;
        this.icons = icons;
        fitter = new TextFitter(font);
        text = new Text(string.Empty, font);
    }

    public void Scroll(float wheelDelta) => scroll = Math.Clamp(scroll - wheelDelta * Theme.ScrollStep, 0, MaxScroll);

    float MaxScroll => Math.Max(0, contentHeight - viewportHeight);

    public UiAction? HitTest(Vector2f point)
    {
        foreach (var region in topRegions)
            if (region.Bounds.Contains(point.X, point.Y))
                return region.Action;
        if (point.Y < Theme.TopBarHeight)
            return null;
        foreach (var region in contentRegions)
            if (region.Bounds.Contains(point.X, point.Y))
                return region.Action;
        return null;
    }

    public void Draw(RenderTarget target, HubViewModel model, Vector2f pointer)
    {
        mouse = pointer;
        topRegions.Clear();
        contentRegions.Clear();
        var width = target.GetView().Size.X;
        var height = target.GetView().Size.Y;
        viewportHeight = height - Theme.TopBarHeight;
        target.Clear(Theme.Background);

        var y = Theme.TopBarHeight + Theme.Padding - scroll;
        y = DrawSectionHeader(target, localizer.Format("Section.Group", model.Entries.Count), y);
        if (model.Entries.Count == 0)
        {
            y = DrawDropHint(target, y, width);
        }
        else
        {
            foreach (var entry in model.Entries)
                y = DrawEntry(target, entry, y, width);
            y = DrawNote(target, localizer["Group.DropHint"], y);
        }

        y += Theme.SectionGap;
        y = DrawSectionHeader(target, localizer.Format("Section.Windows", model.Windows.Count), y);
        if (model.Windows.Count == 0)
            y = DrawNote(target, localizer["Windows.Empty"], y);
        foreach (var window in model.Windows)
            y = DrawWindow(target, window, y, width);

        contentHeight = y + scroll - Theme.TopBarHeight + Theme.Padding;
        scroll = Math.Clamp(scroll, 0, MaxScroll);
        DrawTopBar(target, model, width);
    }

    float DrawSectionHeader(RenderTarget target, string caption, float y)
    {
        DrawText(target, caption.ToUpperInvariant(), Theme.Padding + 2, y + Theme.SectionHeaderHeight / 2, Theme.HeaderFontSize, Theme.Muted);
        return y + Theme.SectionHeaderHeight;
    }

    float DrawDropHint(RenderTarget target, float y, float width)
    {
        var box = new FloatRect(Theme.Padding, y, width - Theme.Padding * 2, Theme.DropHintHeight);
        rectangle.Position = new Vector2f(box.Left, box.Top);
        rectangle.Size = new Vector2f(box.Width, box.Height);
        rectangle.FillColor = Theme.Row;
        rectangle.OutlineColor = Theme.Button;
        rectangle.OutlineThickness = -1;
        target.Draw(rectangle);
        rectangle.OutlineThickness = 0;
        var caption = localizer["Group.DropHint"];
        var captionWidth = fitter.Measure(caption, Theme.EntryFontSize);
        DrawText(target, caption, box.Left + (box.Width - captionWidth) / 2, box.Top + box.Height / 2, Theme.EntryFontSize, Theme.Muted);
        return y + Theme.DropHintHeight + Theme.RowGap;
    }

    float DrawEntry(RenderTarget target, GroupEntry entry, float y, float width)
    {
        var row = new FloatRect(Theme.Padding, y, width - Theme.Padding * 2, Theme.EntryRowHeight);
        var hovered = IsHovered(row);
        FillRect(target, row, hovered ? Theme.RowHover : Theme.Row);

        var iconLeft = row.Left + 10;
        DrawIcon(target, icons.ForFile(entry.Path), iconLeft, y + (row.Height - Theme.EntryIconSize) / 2, Theme.EntryIconSize);
        var textLeft = iconLeft + Theme.EntryIconSize + 10;
        var buttonWidth = 30f;
        var buttonGap = 4f;
        var buttonsWidth = buttonWidth * 2 + buttonGap;
        var name = fitter.Fit(entry.Name, Theme.EntryFontSize, row.Left + row.Width - textLeft - buttonsWidth - 10);
        DrawText(target, name, textLeft, y + row.Height / 2, Theme.EntryFontSize, Theme.Text);

        if (hovered)
        {
            var remove = new FloatRect(row.Left + row.Width - buttonWidth - 6, y + 6, buttonWidth, row.Height - 12);
            var location = new FloatRect(remove.Left - buttonGap - buttonWidth, remove.Top, buttonWidth, remove.Height);
            DrawFolderButton(target, location, IsHovered(location) ? Theme.Accent : Theme.Button);
            DrawButton(target, remove, RemoveGlyph, IsHovered(remove) ? Theme.Danger : Theme.Button, Theme.EntryFontSize);
            contentRegions.Add(new HitRegion(location, new UiAction(UiActionKind.OpenLocation, Entry: entry)));
            contentRegions.Add(new HitRegion(remove, new UiAction(UiActionKind.Remove, Entry: entry)));
        }
        contentRegions.Add(new HitRegion(row, new UiAction(UiActionKind.Launch, Entry: entry)));
        return y + Theme.EntryRowHeight + Theme.RowGap;
    }

    float DrawWindow(RenderTarget target, TrackedWindow window, float y, float width)
    {
        var row = new FloatRect(Theme.Padding, y, width - Theme.Padding * 2, Theme.WindowRowHeight);
        var hovered = IsHovered(row);
        FillRect(target, row, hovered ? Theme.RowHover : Theme.Row);
        if (window.State == WindowState.Grouped)
            FillRect(target, new FloatRect(row.Left, row.Top, 3, row.Height), Theme.Accent);

        var iconLeft = row.Left + 10;
        DrawIcon(target, icons.ForWindow(window), iconLeft, y + (row.Height - Theme.WindowIconSize) / 2, Theme.WindowIconSize);
        var textLeft = iconLeft + Theme.WindowIconSize + 10;
        var controlWidth = 30f;
        var titleColor = window.State == WindowState.Free ? Theme.Muted : Theme.Text;
        var title = fitter.Fit(window.Title, Theme.WindowFontSize, row.Left + row.Width - textLeft - controlWidth - 16);
        DrawText(target, title, textLeft, y + row.Height / 2, Theme.WindowFontSize, titleColor);

        var control = new FloatRect(row.Left + row.Width - controlWidth - 5, y + 5, controlWidth, row.Height - 10);
        if (window.State == WindowState.Failed)
        {
            var label = localizer["Windows.Elevated"];
            var labelWidth = fitter.Measure(label, Theme.SmallFontSize);
            DrawText(target, label, control.Left + control.Width - labelWidth, y + row.Height / 2, Theme.SmallFontSize, Theme.Warning);
        }
        else
        {
            var glyph = window.State == WindowState.Grouped ? ExcludeGlyph : IncludeGlyph;
            DrawButton(target, control, glyph, IsHovered(control) ? Theme.Accent : Theme.Button, Theme.EntryFontSize);
            contentRegions.Add(new HitRegion(control, new UiAction(UiActionKind.Toggle, Window: window)));
        }
        contentRegions.Add(new HitRegion(row, new UiAction(UiActionKind.Activate, Window: window)));
        return y + Theme.WindowRowHeight + Theme.RowGap;
    }

    float DrawNote(RenderTarget target, string note, float y)
    {
        DrawText(target, note, Theme.Padding + 2, y + 12, Theme.SmallFontSize, Theme.Muted);
        return y + 24;
    }

    void DrawTopBar(RenderTarget target, HubViewModel model, float width)
    {
        FillRect(target, new FloatRect(0, 0, width, Theme.TopBarHeight), Theme.Bar);
        var center = Theme.TopBarHeight / 2;
        DrawText(target, AppIdentity.DisplayName, Theme.Padding, center, Theme.TitleFontSize, Theme.Text);

        var exitCaption = localizer["Button.Exit"];
        var exitWidth = fitter.Measure(exitCaption, Theme.EntryFontSize) + 24;
        var exit = new FloatRect(width - Theme.Padding - exitWidth, 8, exitWidth, Theme.TopBarHeight - 16);
        DrawButton(target, exit, exitCaption, IsHovered(exit, true) ? Theme.Danger : Theme.Button, Theme.EntryFontSize);
        topRegions.Add(new HitRegion(exit, new UiAction(UiActionKind.Exit)));

        if (model.SettingsReadOnly)
        {
            var left = Theme.Padding + fitter.Measure(AppIdentity.DisplayName, Theme.TitleFontSize) + 14;
            var status = fitter.Fit(localizer["Status.ReadOnly"], Theme.SmallFontSize, exit.Left - left - 10);
            DrawText(target, status, left, center, Theme.SmallFontSize, Theme.Warning);
        }
    }

    void DrawButton(RenderTarget target, FloatRect bounds, string caption, Color fill, uint size)
    {
        FillRect(target, bounds, fill);
        var captionWidth = fitter.Measure(caption, size);
        DrawText(target, caption, bounds.Left + (bounds.Width - captionWidth) / 2, bounds.Top + bounds.Height / 2, size, Theme.Text);
    }

    void DrawFolderButton(RenderTarget target, FloatRect bounds, Color fill)
    {
        FillRect(target, bounds, fill);
        var bodyWidth = 14f;
        var bodyHeight = 10f;
        var left = MathF.Round(bounds.Left + (bounds.Width - bodyWidth) / 2);
        var top = MathF.Round(bounds.Top + (bounds.Height - bodyHeight) / 2 + 1);
        FillRect(target, new FloatRect(left, top - 2, 6, 2), Theme.Text);
        FillRect(target, new FloatRect(left, top, bodyWidth, bodyHeight), Theme.Text);
    }

    void FillRect(RenderTarget target, FloatRect bounds, Color fill)
    {
        rectangle.Position = new Vector2f(bounds.Left, bounds.Top);
        rectangle.Size = new Vector2f(bounds.Width, bounds.Height);
        rectangle.FillColor = fill;
        target.Draw(rectangle);
    }

    void DrawText(RenderTarget target, string value, float left, float centerY, uint size, Color color)
    {
        text.DisplayedString = value;
        text.CharacterSize = size;
        text.FillColor = color;
        var lineHeight = font.GetLineSpacing(size);
        text.Position = new Vector2f(MathF.Round(left), MathF.Round(centerY - lineHeight / 2 - size * 0.08f));
        target.Draw(text);
    }

    void DrawIcon(RenderTarget target, Texture? texture, float left, float top, float size)
    {
        if (texture is null)
        {
            FillRect(target, new FloatRect(left, top, size, size), Theme.Button);
            return;
        }
        sprite.Texture = texture;
        sprite.TextureRect = new IntRect(0, 0, (int)texture.Size.X, (int)texture.Size.Y);
        sprite.Scale = new Vector2f(size / texture.Size.X, size / texture.Size.Y);
        sprite.Position = new Vector2f(MathF.Round(left), MathF.Round(top));
        target.Draw(sprite);
    }

    bool IsHovered(FloatRect bounds, bool topBar = false) =>
        (topBar || mouse.Y >= Theme.TopBarHeight) && bounds.Contains(mouse.X, mouse.Y);

    public void Dispose()
    {
        text.Dispose();
        rectangle.Dispose();
        sprite.Dispose();
        fitter.Dispose();
    }
}
