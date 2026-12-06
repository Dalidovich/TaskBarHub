using SFML.Graphics;

namespace TaskBarHub.Ui.Rendering;

public sealed class TextFitter : IDisposable
{
    const string Ellipsis = "…";
    const int CacheLimit = 4000;

    readonly Text probe;
    readonly Dictionary<(string Text, uint Size, int Width), string> cache = [];

    public TextFitter(Font font)
    {
        probe = new Text(string.Empty, font);
    }

    public float Measure(string text, uint size)
    {
        probe.CharacterSize = size;
        probe.DisplayedString = text;
        return probe.FindCharacterPos((uint)text.Length).X;
    }

    public string Fit(string text, uint size, float maxWidth)
    {
        var key = (text, size, (int)maxWidth);
        if (cache.TryGetValue(key, out var fitted))
            return fitted;
        if (cache.Count > CacheLimit)
            cache.Clear();

        fitted = Measure(text, size) <= maxWidth ? text : Shorten(text, size, maxWidth);
        cache[key] = fitted;
        return fitted;
    }

    string Shorten(string text, uint size, float maxWidth)
    {
        var low = 0;
        var high = text.Length;
        while (low < high)
        {
            var middle = (low + high + 1) / 2;
            if (Measure(text[..middle] + Ellipsis, size) <= maxWidth)
                low = middle;
            else
                high = middle - 1;
        }
        return text[..low].TrimEnd() + Ellipsis;
    }

    public void Dispose() => probe.Dispose();
}
