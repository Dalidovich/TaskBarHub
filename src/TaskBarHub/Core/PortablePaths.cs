using System.Diagnostics;

namespace TaskBarHub.Core;

public static class PortablePaths
{
    public static string ExecutablePath { get; } = ResolveExecutablePath();

    public static string AppDirectory { get; } = Path.GetDirectoryName(ExecutablePath) ?? Environment.CurrentDirectory;

    public static string SettingsFile => Path.Combine(AppDirectory, "settings.json");

    public static string FontFile => Path.Combine(AppDirectory, "assets", "fonts", "NotoSans-Regular.ttf");

    public static string LanguageFile(string language) => Path.Combine(AppDirectory, "assets", "lang", language + ".json");

    static string ResolveExecutablePath()
    {
        var path = Environment.ProcessPath;
        if (string.IsNullOrEmpty(path))
        {
            using var process = Process.GetCurrentProcess();
            path = process.MainModule?.FileName;
        }
        return string.IsNullOrEmpty(path) ? Path.Combine(Environment.CurrentDirectory, "TaskBarHub.exe") : path;
    }
}
