using System.ComponentModel;
using System.Diagnostics;
using TaskBarHub.Interop.Win32;
using TaskBarHub.Settings;

namespace TaskBarHub.Launching;

internal static class AppLauncher
{
    public static int? Launch(string path)
    {
        User32.AllowSetForegroundWindow(User32.AsfwAny);
        var start = new ProcessStartInfo(path) { UseShellExecute = true };
        if (Path.GetExtension(path).Equals(".exe", StringComparison.OrdinalIgnoreCase))
            start.WorkingDirectory = Path.GetDirectoryName(path) ?? string.Empty;
        try
        {
            using var process = Process.Start(start);
            return process?.Id;
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            return null;
        }
    }

    public static void RevealInExplorer(GroupEntry entry)
    {
        var target = entry.ProcessPaths.FirstOrDefault(File.Exists) ?? entry.Path;
        User32.AllowSetForegroundWindow(User32.AsfwAny);
        try
        {
            using var _ = Process.Start("explorer.exe", $"/select,\"{target}\"");
        }
        catch (Win32Exception)
        {
        }
    }
}
