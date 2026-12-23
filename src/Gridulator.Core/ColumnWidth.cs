using System.Globalization;

namespace Gridulator;

/// <summary>
/// A column width: pixels (<c>150</c>) or a percentage of the table width (<c>"20%"</c>),
/// mirroring Tabulator's <c>width</c> column option.
/// </summary>
public readonly struct ColumnWidth : IEquatable<ColumnWidth>
{
    private ColumnWidth(double value, bool isPercent)
    {
        Value = value;
        IsPercent = isPercent;
    }

    /// <summary>The number of pixels, or the percentage.</summary>
    public double Value { get; }

    /// <summary>True if <see cref="Value"/> is a percentage.</summary>
    public bool IsPercent { get; }

    /// <summary>A pixel width.</summary>
    public static ColumnWidth Pixels(double value) => new(value, false);

    /// <summary>A percentage of the table width.</summary>
    public static ColumnWidth Percent(double value) => new(value, true);

    /// <summary>Parses "150", "150px" or "20%".</summary>
    public static ColumnWidth Parse(string text)
    {
        if (text is null) throw new ArgumentNullException(nameof(text));
        var t = text.Trim();
        if (t.EndsWith("%", StringComparison.Ordinal))
            return Percent(double.Parse(t.Substring(0, t.Length - 1), NumberStyles.Float, CultureInfo.InvariantCulture));
        if (t.EndsWith("px", StringComparison.OrdinalIgnoreCase)) t = t.Substring(0, t.Length - 2);
        return Pixels(double.Parse(t, NumberStyles.Float, CultureInfo.InvariantCulture));
    }

    /// <summary>Resolves to pixels for a given table width.</summary>
    public double Resolve(double tableWidth) => IsPercent ? Math.Floor(tableWidth / 100 * Value) : Value;

    /// <summary>Implicit pixel width.</summary>
    public static implicit operator ColumnWidth(double pixels) => Pixels(pixels);

    /// <summary>Implicit parse of "150" / "20%".</summary>
    public static implicit operator ColumnWidth(string text) => Parse(text);

    /// <inheritdoc />
    public bool Equals(ColumnWidth other) => Value.Equals(other.Value) && IsPercent == other.IsPercent;

    /// <inheritdoc />
    public override bool Equals(object? obj) => obj is ColumnWidth w && Equals(w);

    /// <inheritdoc />
    public override int GetHashCode() => Value.GetHashCode() ^ (IsPercent ? 1 : 0);

    /// <inheritdoc />
    public override string ToString() => IsPercent
        ? Value.ToString(CultureInfo.InvariantCulture) + "%"
        : Value.ToString(CultureInfo.InvariantCulture);

    /// <summary>Equality.</summary>
    public static bool operator ==(ColumnWidth left, ColumnWidth right) => left.Equals(right);

    /// <summary>Inequality.</summary>
    public static bool operator !=(ColumnWidth left, ColumnWidth right) => !left.Equals(right);
}
