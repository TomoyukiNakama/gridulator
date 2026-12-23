using System.Globalization;

namespace Gridulator.Rendering;

/// <summary>A platform-neutral ARGB color.</summary>
public readonly struct GridColor : IEquatable<GridColor>
{
    /// <summary>Creates a color.</summary>
    public GridColor(byte a, byte r, byte g, byte b)
    {
        A = a;
        R = r;
        G = g;
        B = b;
    }

    /// <summary>Alpha.</summary>
    public byte A { get; }

    /// <summary>Red.</summary>
    public byte R { get; }

    /// <summary>Green.</summary>
    public byte G { get; }

    /// <summary>Blue.</summary>
    public byte B { get; }

    /// <summary>Transparent.</summary>
    public static GridColor Transparent => new(0, 0, 0, 0);

    /// <summary>True when fully transparent.</summary>
    public bool IsTransparent => A == 0;

    /// <summary>Opaque color from RGB.</summary>
    public static GridColor FromRgb(byte r, byte g, byte b) => new(255, r, g, b);

    /// <summary>Same color with a new alpha.</summary>
    public GridColor WithAlpha(byte a) => new(a, R, G, B);

    private static readonly Dictionary<string, GridColor> Named = new(StringComparer.OrdinalIgnoreCase)
    {
        ["black"] = FromRgb(0, 0, 0),
        ["white"] = FromRgb(255, 255, 255),
        ["red"] = FromRgb(255, 0, 0),
        ["green"] = FromRgb(0, 128, 0),
        ["blue"] = FromRgb(0, 0, 255),
        ["orange"] = FromRgb(255, 165, 0),
        ["yellow"] = FromRgb(255, 255, 0),
        ["gray"] = FromRgb(128, 128, 128),
        ["grey"] = FromRgb(128, 128, 128),
        ["lightgray"] = FromRgb(211, 211, 211),
        ["purple"] = FromRgb(128, 0, 128),
        ["transparent"] = Transparent,
    };

    /// <summary>Parses "#rgb", "#rrggbb", "#aarrggbb", "rgb(r,g,b)" or a few CSS color names.</summary>
    public static GridColor Parse(string text)
    {
        if (TryParse(text, out var c)) return c;
        throw new FormatException($"Unknown color '{text}'.");
    }

    /// <summary>Tries to parse a color; see <see cref="Parse"/>.</summary>
    public static bool TryParse(string? text, out GridColor color)
    {
        color = default;
        if (string.IsNullOrWhiteSpace(text)) return false;
        var t = text!.Trim();
        if (Named.TryGetValue(t, out color)) return true;
        if (t.StartsWith("#", StringComparison.Ordinal))
        {
            var h = t.Substring(1);
            if (h.Length == 3) h = new string(new[] { h[0], h[0], h[1], h[1], h[2], h[2] });
            if (!uint.TryParse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var v)) return false;
            if (h.Length == 6) { color = FromRgb((byte)(v >> 16), (byte)(v >> 8), (byte)v); return true; }
            if (h.Length == 8) { color = new GridColor((byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v); return true; }
            return false;
        }

        if (t.StartsWith("rgb", StringComparison.OrdinalIgnoreCase))
        {
            var open = t.IndexOf('(');
            var close = t.IndexOf(')');
            if (open < 0 || close < open) return false;
            var parts = t.Substring(open + 1, close - open - 1).Split(',');
            if (parts.Length < 3) return false;
            byte P(string s) => (byte)Math.Max(0, Math.Min(255, double.Parse(s.Trim(), CultureInfo.InvariantCulture)));
            var a = parts.Length > 3 ? (byte)(Math.Max(0, Math.Min(1, double.Parse(parts[3].Trim(), CultureInfo.InvariantCulture))) * 255) : (byte)255;
            color = new GridColor(a, P(parts[0]), P(parts[1]), P(parts[2]));
            return true;
        }

        return false;
    }

    /// <inheritdoc />
    public bool Equals(GridColor other) => A == other.A && R == other.R && G == other.G && B == other.B;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is GridColor c && Equals(c);

    /// <inheritdoc />
    public override int GetHashCode() => (A << 24) | (R << 16) | (G << 8) | B;

    /// <inheritdoc />
    public override string ToString() => $"#{A:X2}{R:X2}{G:X2}{B:X2}";

    /// <summary>Equality.</summary>
    public static bool operator ==(GridColor left, GridColor right) => left.Equals(right);

    /// <summary>Inequality.</summary>
    public static bool operator !=(GridColor left, GridColor right) => !left.Equals(right);
}
