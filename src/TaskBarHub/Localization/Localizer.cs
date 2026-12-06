using System.Globalization;
using System.Text.Json;
using TaskBarHub.Core;

namespace TaskBarHub.Localization;

public sealed class Localizer
{
    const string FallbackLanguage = "en";

    readonly IReadOnlyDictionary<string, string> strings;
    readonly IReadOnlyDictionary<string, string> fallback;

    Localizer(IReadOnlyDictionary<string, string> strings, IReadOnlyDictionary<string, string> fallback)
    {
        this.strings = strings;
        this.fallback = fallback;
    }

    public string this[string key] =>
        strings.TryGetValue(key, out var value) ? value : fallback.TryGetValue(key, out var backup) ? backup : key;

    public string Format(string key, params object[] args) => string.Format(CultureInfo.CurrentCulture, this[key], args);

    public static Localizer Load(string preferred)
    {
        var language = string.IsNullOrWhiteSpace(preferred) ? CultureInfo.CurrentUICulture.TwoLetterISOLanguageName : preferred.Trim();
        var fallback = ReadFile(FallbackLanguage);
        var strings = language == FallbackLanguage ? fallback : ReadFile(language);
        return new Localizer(strings, fallback);
    }

    static IReadOnlyDictionary<string, string> ReadFile(string language)
    {
        try
        {
            var path = PortablePaths.LanguageFile(language);
            if (!File.Exists(path))
                return new Dictionary<string, string>();
            return JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(path)) ?? new Dictionary<string, string>();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new Dictionary<string, string>();
        }
    }
}
