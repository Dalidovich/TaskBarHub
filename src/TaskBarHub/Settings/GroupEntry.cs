namespace TaskBarHub.Settings;

public sealed class GroupEntry
{
    public string Path { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string IconPath { get; set; } = string.Empty;
    public int IconIndex { get; set; }
    public List<string> ProcessPaths { get; set; } = [];

    public bool MatchesProcess(string processPath) =>
        ProcessPaths.Any(p => string.Equals(p, processPath, StringComparison.OrdinalIgnoreCase));

    public bool HasPath(string path) => string.Equals(Path, path, StringComparison.OrdinalIgnoreCase);
}
