namespace TaskBarHub.Settings;

public sealed class AppSettings
{
    public string Language { get; set; } = string.Empty;
    public int? WindowX { get; set; }
    public int? WindowY { get; set; }
    public int WindowWidth { get; set; } = 440;
    public int WindowHeight { get; set; } = 600;
    public int FallbackRefreshSeconds { get; set; } = 10;
    public List<GroupEntry> Entries { get; set; } = [];

    public void Normalize()
    {
        Language ??= string.Empty;
        Entries ??= [];
        Entries.RemoveAll(e => e is null || string.IsNullOrWhiteSpace(e.Path));
        foreach (var entry in Entries)
        {
            entry.Name ??= string.Empty;
            entry.IconPath ??= string.Empty;
            entry.ProcessPaths ??= [];
        }
        WindowWidth = Math.Clamp(WindowWidth, 320, 4000);
        WindowHeight = Math.Clamp(WindowHeight, 300, 4000);
        FallbackRefreshSeconds = Math.Clamp(FallbackRefreshSeconds, 1, 3600);
    }
}
