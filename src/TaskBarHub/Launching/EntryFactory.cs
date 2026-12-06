using System.Diagnostics;
using TaskBarHub.Settings;

namespace TaskBarHub.Launching;

internal static class EntryFactory
{
    public static bool IsSupported(string path)
    {
        var extension = Path.GetExtension(path);
        return File.Exists(path)
            && (extension.Equals(".exe", StringComparison.OrdinalIgnoreCase) || extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase));
    }

    public static GroupEntry? Create(string path)
    {
        if (!IsSupported(path))
            return null;
        var fullPath = Path.GetFullPath(path);
        return Path.GetExtension(fullPath).Equals(".lnk", StringComparison.OrdinalIgnoreCase)
            ? FromShortcut(fullPath)
            : FromExecutable(fullPath);
    }

    static GroupEntry FromShortcut(string path)
    {
        var info = ShellLinkReader.Read(path);
        var target = info?.TargetPath ?? string.Empty;
        var hasIcon = !string.IsNullOrEmpty(info?.IconPath);
        return new GroupEntry
        {
            Path = path,
            Name = Path.GetFileNameWithoutExtension(path),
            IconPath = hasIcon ? info!.IconPath : (target.Length > 0 ? target : path),
            IconIndex = hasIcon ? info!.IconIndex : 0,
            ProcessPaths = target.Length > 0 ? [Path.GetFullPath(target)] : [],
        };
    }

    static GroupEntry FromExecutable(string path)
    {
        var description = FileVersionInfo.GetVersionInfo(path).FileDescription;
        return new GroupEntry
        {
            Path = path,
            Name = string.IsNullOrWhiteSpace(description) ? Path.GetFileNameWithoutExtension(path) : description.Trim(),
            IconPath = path,
            IconIndex = 0,
            ProcessPaths = [path],
        };
    }
}
