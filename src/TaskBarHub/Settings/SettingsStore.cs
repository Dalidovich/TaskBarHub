using System.Text.Json;
using TaskBarHub.Core;

namespace TaskBarHub.Settings;

public sealed class SettingsStore
{
    static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    public bool CanWrite { get; private set; } = true;

    public AppSettings Load()
    {
        AppSettings? settings = null;
        try
        {
            if (File.Exists(PortablePaths.SettingsFile))
                settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(PortablePaths.SettingsFile), Options);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            settings = null;
        }

        var valid = settings is not null;
        settings ??= new AppSettings();
        settings.Normalize();
        if (!valid)
            Save(settings);
        return settings;
    }

    public bool Save(AppSettings settings)
    {
        var target = PortablePaths.SettingsFile;
        var temp = target + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(settings, Options));
            File.Move(temp, target, true);
            CanWrite = true;
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            CanWrite = false;
            return false;
        }
    }
}
