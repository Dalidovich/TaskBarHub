using System.Globalization;
using SFML.Graphics;
using SFML.System;
using TaskBarHub.Graphics;
using TaskBarHub.Interop.Com;
using TaskBarHub.Interop.Com.Interfaces;
using TaskBarHub.Interop.Win32;
using TaskBarHub.Localization;
using TaskBarHub.Ui.Rendering;

namespace TaskBarHub.Taskbar;

public sealed class OverlayBadge : IDisposable
{
    const int Size = 32;
    const long ReapplyIntervalMs = 5000;

    readonly ITaskbarList3 taskbar;
    readonly Font font;
    readonly Localizer localizer;
    readonly Dictionary<string, IntPtr> icons = [];
    int lastCount = -1;
    long lastApplied;

    public OverlayBadge(Font font, Localizer localizer)
    {
        this.font = font;
        this.localizer = localizer;
        taskbar = (ITaskbarList3)new TaskbarListClass();
        taskbar.HrInit();
    }

    public void Update(IntPtr hwnd, int count)
    {
        var now = Environment.TickCount64;
        if (count == lastCount && now - lastApplied < ReapplyIntervalMs)
            return;
        var icon = count > 0 ? IconFor(Label(count)) : IntPtr.Zero;
        var description = count > 0 ? localizer.Format("Badge.Description", count) : string.Empty;
        taskbar.SetOverlayIcon(hwnd, icon, description);
        lastCount = count;
        lastApplied = now;
    }

    public void Clear(IntPtr hwnd)
    {
        taskbar.SetOverlayIcon(hwnd, IntPtr.Zero, string.Empty);
        lastCount = 0;
    }

    static string Label(int count) => count > 9 ? "9+" : count.ToString(CultureInfo.InvariantCulture);

    IntPtr IconFor(string label)
    {
        if (!icons.TryGetValue(label, out var icon))
        {
            icon = Render(label);
            icons[label] = icon;
        }
        return icon;
    }

    IntPtr Render(string label)
    {
        using var target = new RenderTexture(Size, Size);
        target.Clear(Color.Transparent);
        using var circle = new CircleShape(Size / 2f, 48) { FillColor = Theme.Badge };
        target.Draw(circle);
        using var text = new Text(label, font, label.Length > 1 ? 17u : 22u) { FillColor = Color.White, Style = Text.Styles.Bold };
        var bounds = text.GetLocalBounds();
        text.Origin = new Vector2f(bounds.Left + bounds.Width / 2f, bounds.Top + bounds.Height / 2f);
        text.Position = new Vector2f(Size / 2f, Size / 2f);
        target.Draw(text);
        target.Display();
        using var image = target.Texture.CopyToImage();
        return IconConverter.FromRgba(image.Pixels, Size, Size);
    }

    public void Dispose()
    {
        foreach (var icon in icons.Values)
            User32.DestroyIcon(icon);
        icons.Clear();
    }
}
