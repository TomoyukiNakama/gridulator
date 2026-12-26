// Ported semantics from Tabulator (MIT): JavaScript loose comparisons used by
// src/js/modules/Filter/defaults/filters.js and Sort/defaults/sorters/*.js.
using System.Collections;
using System.Globalization;

namespace Gridulator.Data;

/// <summary>
/// Helpers that reproduce the JavaScript value semantics Tabulator relies on
/// (truthiness, <c>Number()</c> coercion, <c>==</c> and relational comparison),
/// so ported logic behaves the same way for the common cases.
/// </summary>
internal static class JsValue
{
    private static readonly DateTime Epoch = new(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    /// <summary>JavaScript truthiness: null, false, 0, NaN and "" are falsy.</summary>
    public static bool IsTruthy(object? value) => value switch
    {
        null => false,
        bool b => b,
        string s => s.Length > 0,
        double d => d != 0 && !double.IsNaN(d),
        float f => f != 0 && !float.IsNaN(f),
        _ when IsNumber(value) => ToNumber(value) != 0,
        _ => true,
    };

    /// <summary>True for null or the empty string (Tabulator's usual "empty" check).</summary>
    public static bool IsEmpty(object? value) => value is null || (value is string s && s.Length == 0);

    /// <summary>True if the value is a CLR numeric type.</summary>
    public static bool IsNumber(object? value) => value is byte or sbyte or short or ushort or int or uint
        or long or ulong or float or double or decimal;

    /// <summary>JavaScript <c>Number(value)</c>: returns NaN when the value is not numeric.</summary>
    public static double ToNumber(object? value)
    {
        switch (value)
        {
            case null: return 0;
            case bool b: return b ? 1 : 0;
            case double d: return d;
            case float f: return f;
            case decimal m: return (double)m;
            case DateTime dt: return (dt.ToUniversalTime() - Epoch).TotalMilliseconds;
            case DateTimeOffset dto: return dto.ToUnixTimeMilliseconds();
            case string s:
                s = s.Trim();
                if (s.Length == 0) return 0;
                return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var r) ? r : double.NaN;
            default:
                if (IsNumber(value)) return Convert.ToDouble(value, CultureInfo.InvariantCulture);
                return double.NaN;
        }
    }

    /// <summary>
    /// JavaScript <c>parseFloat</c>: parses the longest numeric prefix, NaN if none.
    /// </summary>
    public static double ParseFloat(object? value)
    {
        if (value is null) return double.NaN;
        if (IsNumber(value)) return ToNumber(value);
        var s = ToJsString(value).TrimStart();
        var end = 0;
        var seenDigit = false;
        var seenDot = false;
        var seenExp = false;
        if (end < s.Length && (s[end] == '+' || s[end] == '-')) end++;
        var lastValid = 0;
        while (end < s.Length)
        {
            var c = s[end];
            if (c >= '0' && c <= '9') { seenDigit = true; end++; lastValid = end; continue; }
            if (c == '.' && !seenDot && !seenExp) { seenDot = true; end++; if (seenDigit) lastValid = end; continue; }
            if ((c == 'e' || c == 'E') && seenDigit && !seenExp)
            {
                var save = end;
                end++;
                if (end < s.Length && (s[end] == '+' || s[end] == '-')) end++;
                if (end < s.Length && s[end] >= '0' && s[end] <= '9') { seenExp = true; continue; }
                end = save;
                break;
            }
            break;
        }

        if (!seenDigit)
        {
            if (s.StartsWith("Infinity", StringComparison.Ordinal) || s.StartsWith("+Infinity", StringComparison.Ordinal)) return double.PositiveInfinity;
            if (s.StartsWith("-Infinity", StringComparison.Ordinal)) return double.NegativeInfinity;
            return double.NaN;
        }

        return double.TryParse(s.Substring(0, lastValid), NumberStyles.Float, CultureInfo.InvariantCulture, out var r) ? r : double.NaN;
    }

    /// <summary>JavaScript <c>String(value)</c> for primitive values.</summary>
    public static string ToJsString(object? value)
    {
        switch (value)
        {
            case null: return "null";
            case string s: return s;
            case bool b: return b ? "true" : "false";
            case double d: return FormatNumber(d);
            case float f: return FormatNumber(f);
            case IFormattable fmt when IsNumber(value): return fmt.ToString(null, CultureInfo.InvariantCulture);
            case DateTime dt: return dt.ToString("o", CultureInfo.InvariantCulture);
            case IEnumerable e:
                var parts = new List<string>();
                foreach (var item in e) parts.Add(item is null ? "" : ToJsString(item));
                return string.Join(",", parts);
            case IFormattable f2: return f2.ToString(null, CultureInfo.InvariantCulture);
            default: return value.ToString() ?? "";
        }
    }

    /// <summary>Display string: like <see cref="ToJsString"/> but null becomes "".</summary>
    public static string ToDisplayString(object? value) => value is null ? "" : ToJsString(value);

    /// <summary>Formats a double the way JavaScript does for typical values.</summary>
    public static string FormatNumber(double d)
    {
        if (double.IsNaN(d)) return "NaN";
        if (double.IsPositiveInfinity(d)) return "Infinity";
        if (double.IsNegativeInfinity(d)) return "-Infinity";
        if (d == Math.Floor(d) && Math.Abs(d) < 1e21) return d.ToString("0", CultureInfo.InvariantCulture);
        return d.ToString("R", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// JavaScript <c>Number.prototype.toFixed</c>. Rounds via <see cref="decimal"/>, so values that are not exact in
    /// binary (e.g. 1.005) may round up where JavaScript rounds down.
    /// </summary>
    public static string ToFixed(double d, int digits)
    {
        if (double.IsNaN(d)) return "NaN";
        var m = Math.Round((decimal)d, digits, MidpointRounding.AwayFromZero);
        return m.ToString("F" + digits.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// JavaScript strict equality <c>a === b</c> as .NET types need it: equal objects, or two numbers of any numeric
    /// types (int, long, double, decimal...) with the same value. JavaScript has one number type, so <c>100</c> and
    /// <c>100.0</c> are the same value there; a number and a text are still different.
    /// </summary>
    public static bool StrictEquals(object? a, object? b)
    {
        if (a is null || b is null) return a is null && b is null;
        if (a.Equals(b)) return true;
        if (!ValueConverter.IsNumericType(a.GetType()) || !ValueConverter.IsNumericType(b.GetType())) return false;
        try
        {
            return Convert.ToDecimal(a, CultureInfo.InvariantCulture) == Convert.ToDecimal(b, CultureInfo.InvariantCulture);
        }
        catch (OverflowException)
        {
            // Out of decimal's range (or NaN/infinity): compare as doubles.
            return Convert.ToDouble(a, CultureInfo.InvariantCulture) == Convert.ToDouble(b, CultureInfo.InvariantCulture);
        }
    }

    /// <summary>JavaScript loose equality <c>a == b</c> for primitives.</summary>
    public static bool LooseEquals(object? a, object? b)
    {
        if (a is null || b is null) return a is null && b is null;
        if (a.Equals(b)) return true;
        if (a is string sa && b is string sb) return string.Equals(sa, sb, StringComparison.Ordinal);
        if (IsPrimitiveLike(a) && IsPrimitiveLike(b))
        {
            var na = ToNumber(a);
            var nb = ToNumber(b);
            return !double.IsNaN(na) && na == nb;
        }

        return false;
    }

    /// <summary>
    /// JavaScript relational comparison. Returns null when the comparison is undefined
    /// (NaN involved), otherwise negative/zero/positive.
    /// </summary>
    public static int? RelationalCompare(object? a, object? b)
    {
        if (a is string sa && b is string sb) return string.CompareOrdinal(sa, sb);
        var na = ToNumber(a);
        var nb = ToNumber(b);
        if (double.IsNaN(na) || double.IsNaN(nb)) return null;
        return na.CompareTo(nb);
    }

    /// <summary><c>a &lt; b</c> in JavaScript.</summary>
    public static bool LessThan(object? a, object? b) => RelationalCompare(a, b) is < 0;

    /// <summary><c>a &lt;= b</c> in JavaScript.</summary>
    public static bool LessThanOrEqual(object? a, object? b) => RelationalCompare(a, b) is <= 0;

    /// <summary><c>a &gt; b</c> in JavaScript.</summary>
    public static bool GreaterThan(object? a, object? b) => RelationalCompare(a, b) is > 0;

    /// <summary><c>a &gt;= b</c> in JavaScript.</summary>
    public static bool GreaterThanOrEqual(object? a, object? b) => RelationalCompare(a, b) is >= 0;

    private static bool IsPrimitiveLike(object v) => v is string or bool or DateTime or DateTimeOffset || IsNumber(v);
}
