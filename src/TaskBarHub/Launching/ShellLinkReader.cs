using System.Runtime.InteropServices;
using System.Text;
using TaskBarHub.Interop.Com;
using TaskBarHub.Interop.Com.Interfaces;

namespace TaskBarHub.Launching;

internal static class ShellLinkReader
{
    const int MaxPath = 1024;

    public static ShortcutInfo? Read(string path)
    {
        var link = (IShellLinkW)new ShellLinkClass();
        try
        {
            ((IPersistFile)link).Load(path, 0);
            var target = new StringBuilder(MaxPath);
            link.GetPath(target, target.Capacity, IntPtr.Zero, 0);
            var icon = new StringBuilder(MaxPath);
            link.GetIconLocation(icon, icon.Capacity, out var iconIndex);
            return new ShortcutInfo(
                Environment.ExpandEnvironmentVariables(target.ToString()),
                Environment.ExpandEnvironmentVariables(icon.ToString()),
                iconIndex);
        }
        catch (COMException)
        {
            return null;
        }
        finally
        {
            Marshal.ReleaseComObject(link);
        }
    }
}
