namespace TaskBarHub.Ipc;

public sealed record HubCommand(HubCommandKind Kind, string? Path = null)
{
    public const string LaunchSwitch = "--launch";
    public const string ShowSwitch = "--show";
    public const string ExitSwitch = "--exit";

    public static HubCommand Parse(IReadOnlyList<string> args)
    {
        if (args.Count >= 2 && args[0] == LaunchSwitch)
            return new HubCommand(HubCommandKind.Launch, args[1]);
        if (args.Count >= 1 && args[0] == ExitSwitch)
            return new HubCommand(HubCommandKind.Exit);
        return new HubCommand(HubCommandKind.Show);
    }

    public static string? ParseLaunchArguments(string arguments)
    {
        var trimmed = arguments.Trim();
        if (!trimmed.StartsWith(LaunchSwitch, StringComparison.Ordinal))
            return null;
        var path = trimmed[LaunchSwitch.Length..].Trim().Trim('"');
        return path.Length == 0 ? null : path;
    }

    public static string FormatLaunchArguments(string path) => $"{LaunchSwitch} \"{path}\"";

    public string Serialize() => $"{Kind}\n{Path}";

    public static HubCommand? Deserialize(string text)
    {
        var parts = text.Split('\n', 2);
        if (!Enum.TryParse<HubCommandKind>(parts[0].Trim(), out var kind))
            return null;
        var path = parts.Length > 1 && parts[1].Length > 0 ? parts[1] : null;
        return new HubCommand(kind, path);
    }
}
