using SFML.Graphics;
using TaskBarHub.Graphics;
using TaskBarHub.Interop.Win32;
using TaskBarHub.Tracking;

namespace TaskBarHub.Ui.Rendering;

public sealed class IconTextures : IDisposable
{
    readonly Dictionary<string, Texture?> files = new(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<IntPtr, WindowIcon> windows = [];

    public Texture? ForFile(string path)
    {
        if (!files.TryGetValue(path, out var texture))
        {
            var icon = ShellIcons.FromFile(path);
            texture = ToTexture(icon);
            if (icon != IntPtr.Zero)
                User32.DestroyIcon(icon);
            files[path] = texture;
        }
        return texture;
    }

    public Texture? ForWindow(TrackedWindow window)
    {
        if (windows.TryGetValue(window.Handle, out var cached))
            return cached.Texture;

        var own = ToTexture(ShellIcons.FromWindow(window.Handle));
        var icon = own is not null
            ? new WindowIcon(own, true)
            : new WindowIcon(window.ProcessPath is null ? null : ForFile(window.ProcessPath), false);
        windows[window.Handle] = icon;
        return icon.Texture;
    }

    public void Prune(IEnumerable<TrackedWindow> alive)
    {
        var handles = alive.Select(w => w.Handle).ToHashSet();
        foreach (var handle in windows.Keys.Where(h => !handles.Contains(h)).ToList())
        {
            if (windows[handle].Owned)
                windows[handle].Texture?.Dispose();
            windows.Remove(handle);
        }
    }

    static Texture? ToTexture(IntPtr icon)
    {
        var pixels = IconConverter.ToRgba(icon, out var width, out var height);
        if (pixels is null || width <= 0 || height <= 0)
            return null;
        using var image = new Image((uint)width, (uint)height, pixels);
        return new Texture(image) { Smooth = true };
    }

    public void Dispose()
    {
        foreach (var icon in windows.Values.Where(i => i.Owned))
            icon.Texture?.Dispose();
        foreach (var texture in files.Values)
            texture?.Dispose();
        windows.Clear();
        files.Clear();
    }

    readonly record struct WindowIcon(Texture? Texture, bool Owned);
}
