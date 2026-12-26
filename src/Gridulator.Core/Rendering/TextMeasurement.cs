namespace Gridulator.Rendering;

/// <summary>A platform-neutral font description.</summary>
public sealed class GridFont : IEquatable<GridFont>
{
    /// <summary>Creates a font.</summary>
    public GridFont(string family, double size, bool bold = false, bool italic = false)
    {
        Family = family;
        Size = size;
        Bold = bold;
        Italic = italic;
    }

    /// <summary>Font family name.</summary>
    public string Family { get; }

    /// <summary>Size in DIPs (CSS px).</summary>
    public double Size { get; }

    /// <summary>Bold.</summary>
    public bool Bold { get; }

    /// <summary>Italic.</summary>
    public bool Italic { get; }

    /// <summary>Same font with other style flags.</summary>
    public GridFont With(bool? bold = null, bool? italic = null, double? size = null) =>
        new(Family, size ?? Size, bold ?? Bold, italic ?? Italic);

    /// <inheritdoc />
    public bool Equals(GridFont? other) => other is not null && Family == other.Family && Size.Equals(other.Size)
        && Bold == other.Bold && Italic == other.Italic;

    /// <inheritdoc />
    public override bool Equals(object? obj) => Equals(obj as GridFont);

    /// <inheritdoc />
    public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(Family) ^ Size.GetHashCode() ^ (Bold ? 2 : 0) ^ (Italic ? 4 : 0);
}

/// <summary>Measures text; implemented by each platform.</summary>
internal interface ITextMeasurer
{
    /// <summary>Width of a single line of text in DIPs.</summary>
    double MeasureWidth(string text, GridFont font);

    /// <summary>Line height in DIPs.</summary>
    double LineHeight(GridFont font);

    /// <summary>Height of <paramref name="text"/> wrapped at <paramref name="maxWidth"/>, as drawn with wrapping.</summary>
    double MeasureTextHeight(string text, GridFont font, double maxWidth);

    /// <summary>
    /// Decodes an image (cached by <paramref name="key"/> until other <paramref name="data"/> is given for it) and
    /// gets its size in pixels; returns false if the platform cannot decode it.
    /// </summary>
    bool TryGetImageSize(string key, byte[] data, out double width, out double height);
}

/// <summary>Approximate measurer used when no platform is attached (tests, headless).</summary>
internal sealed class ApproximateTextMeasurer : ITextMeasurer
{
    /// <summary>Shared instance.</summary>
    public static ApproximateTextMeasurer Instance { get; } = new();

    /// <inheritdoc />
    public double MeasureWidth(string text, GridFont font)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        double w = 0;
        foreach (var ch in text) w += ch > 0x2E80 ? 1.0 : 0.55;
        return Math.Ceiling(w * font.Size * (font.Bold ? 1.05 : 1.0));
    }

    /// <inheritdoc />
    public double LineHeight(GridFont font) => Math.Ceiling(font.Size * 1.25);

    /// <inheritdoc />
    public double MeasureTextHeight(string text, GridFont font, double maxWidth)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        var lines = 0;
        foreach (var line in text.Replace("\r\n", "\n").Split('\n'))
        {
            lines += maxWidth <= 0 ? 1 : Math.Max(1, (int)Math.Ceiling(MeasureWidth(line, font) / maxWidth));
        }

        return lines * LineHeight(font);
    }

    /// <inheritdoc />
    public bool TryGetImageSize(string key, byte[] data, out double width, out double height)
    {
        width = height = 0;
        return false;
    }
}
