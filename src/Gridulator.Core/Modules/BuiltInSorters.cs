// Ported from Tabulator (MIT) src/js/modules/Sort/defaults/sorters/*.js
using System.Collections;
using System.Globalization;
using System.Text.RegularExpressions;
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>The built-in sorters (Tabulator <c>Sort.sorters</c>).</summary>
internal static class BuiltInSorters
{
    private static readonly Regex Chunks = new(@"(\d+)|(\D+)", RegexOptions.CultureInvariant);

    /// <summary>Applies <c>alignEmptyValues</c> ("top"/"bottom") to an empty-value comparison.</summary>
    private static int AlignEmpty(int emptyAlign, SortDirection dir, ParamBag p)
    {
        var align = p.GetString("alignEmptyValues");
        if ((align == "top" && dir == SortDirection.Desc) || (align == "bottom" && dir == SortDirection.Asc)) emptyAlign *= -1;
        return emptyAlign;
    }

    private static int Sign(double d) => d > 0 ? 1 : d < 0 ? -1 : 0;

    /// <summary>
    /// Numeric sort; supports <c>thousandSeparator</c>, <c>decimalSeparator</c>, <c>alignEmptyValues</c>.
    /// Gridulator addition: DateTime/DateTimeOffset compare by epoch milliseconds and TimeSpan by total
    /// milliseconds, instead of parsing the leading number of their text (which would compare only the year
    /// or the day count).
    /// </summary>
    public static int Number(object? a, object? b, Row aRow, Row bRow, Column column, SortDirection dir, ParamBag p)
    {
        var thousand = p.GetString("thousandSeparator");
        var dec = p.GetString("decimalSeparator");
        double ToSortNumber(object? v)
        {
            switch (v)
            {
                case System.DateTime or DateTimeOffset: return JsValue.ToNumber(v);
                case TimeSpan ts: return ts.TotalMilliseconds;
            }

            var s = JsValue.ToJsString(v);
            if (!string.IsNullOrEmpty(thousand)) s = s.Replace(thousand, string.Empty);
            if (!string.IsNullOrEmpty(dec)) s = s.Replace(dec, ".");
            return JsValue.ParseFloat(s);
        }

        var na = ToSortNumber(a);
        var nb = ToSortNumber(b);
        int emptyAlign;
        if (double.IsNaN(na)) emptyAlign = double.IsNaN(nb) ? 0 : -1;
        else if (double.IsNaN(nb)) emptyAlign = 1;
        else return Sign(na - nb);
        return AlignEmpty(emptyAlign, dir, p);
    }

    /// <summary>Case-insensitive culture-aware string sort; <c>locale</c> may be true or a culture name.</summary>
    public static int String(object? a, object? b, Row aRow, Row bRow, Column column, SortDirection dir, ParamBag p)
    {
        int emptyAlign;
        if (!JsValue.IsTruthy(a)) emptyAlign = !JsValue.IsTruthy(b) ? 0 : -1;
        else if (!JsValue.IsTruthy(b)) emptyAlign = 1;
        else
        {
            var culture = CultureInfo.CurrentCulture;
            if (p.TryGetValue("locale", out var loc))
            {
                if (loc is string ls && ls.Length > 0) culture = CultureInfo.GetCultureInfo(ls);
                else if (loc is true && column.Table.Localize.Culture is { } lc) culture = lc;
            }

            return Sign(string.Compare(
                JsValue.ToJsString(a).ToLower(culture),
                JsValue.ToJsString(b).ToLower(culture),
                culture,
                CompareOptions.None));
        }

        return AlignEmpty(emptyAlign, dir, p);
    }

    private static bool IsFinite(object? v)
    {
        var d = JsValue.ToNumber(v);
        return !double.IsNaN(d) && !double.IsInfinity(d);
    }

    private static bool IsEmptyNotZero(object? v) => !JsValue.IsTruthy(v) && !(JsValue.IsNumber(v) && JsValue.ToNumber(v) == 0);

    /// <summary>Natural sort of mixed letters and numbers ("a2" before "a10").</summary>
    public static int Alphanum(object? a, object? b, Row aRow, Row bRow, Column column, SortDirection dir, ParamBag p)
    {
        int emptyAlign;
        if (IsEmptyNotZero(a)) emptyAlign = IsEmptyNotZero(b) ? 0 : -1;
        else if (IsEmptyNotZero(b)) emptyAlign = 1;
        else
        {
            if (IsFinite(a) && IsFinite(b)) return Sign(JsValue.ToNumber(a) - JsValue.ToNumber(b));
            var sa = JsValue.ToJsString(a).ToLowerInvariant();
            var sb = JsValue.ToJsString(b).ToLowerInvariant();
            if (sa == sb) return 0;
            static bool HasDigit(string s) => s.Any(char.IsDigit);
            if (!(HasDigit(sa) && HasDigit(sb))) return string.CompareOrdinal(sa, sb) > 0 ? 1 : -1;
            var ma = Chunks.Matches(sa).Cast<Match>().Select(m => m.Value).ToList();
            var mb = Chunks.Matches(sb).Cast<Match>().Select(m => m.Value).ToList();
            var len = Math.Min(ma.Count, mb.Count);
            for (var i = 0; i < len; i++)
            {
                var a1 = ma[i];
                var b1 = mb[i];
                if (a1 == b1) continue;
                if (IsFinite(a1) && IsFinite(b1))
                {
                    if (a1[0] == '0') a1 = "." + a1;
                    if (b1[0] == '0') b1 = "." + b1;
                    return Sign(JsValue.ToNumber(a1) - JsValue.ToNumber(b1));
                }

                return string.CompareOrdinal(a1, b1) > 0 ? 1 : -1;
            }

            return ma.Count > mb.Count ? 1 : 0;
        }

        return AlignEmpty(emptyAlign, dir, p);
    }

    private static int BoolValue(object? v) => v is true || (v is string s && (s == "true" || s == "True")) || (JsValue.IsNumber(v) && JsValue.ToNumber(v) == 1) ? 1 : 0;

    /// <summary>Boolean sort (false before true).</summary>
    public static int Boolean(object? a, object? b, Row aRow, Row bRow, Column column, SortDirection dir, ParamBag p) =>
        BoolValue(a) - BoolValue(b);

    /// <summary>Sorts rows without a value first.</summary>
    public static int Exists(object? a, object? b, Row aRow, Row bRow, Column column, SortDirection dir, ParamBag p)
    {
        var ea = column.Accessor!.HasValue(aRow.Data) ? 1 : 0;
        var eb = column.Accessor!.HasValue(bRow.Data) ? 1 : 0;
        return ea - eb;
    }

    /// <summary>Date sort; <c>format</c> defaults to "dd/MM/yyyy".</summary>
    public static int Date(object? a, object? b, Row aRow, Row bRow, Column column, SortDirection dir, ParamBag p) =>
        DateTimeCore(a, b, dir, p, "dd/MM/yyyy");

    /// <summary>Time sort; <c>format</c> defaults to "HH:mm".</summary>
    public static int Time(object? a, object? b, Row aRow, Row bRow, Column column, SortDirection dir, ParamBag p) =>
        DateTimeCore(a, b, dir, p, "HH:mm");

    /// <summary>Date-time sort; <c>format</c> defaults to "dd/MM/yyyy HH:mm:ss", or "iso" / "x" (epoch ms).</summary>
    public static int DateTime(object? a, object? b, Row aRow, Row bRow, Column column, SortDirection dir, ParamBag p) =>
        DateTimeCore(a, b, dir, p, "dd/MM/yyyy HH:mm:ss");

    private static int DateTimeCore(object? a, object? b, SortDirection dir, ParamBag p, string defaultFormat)
    {
        var format = p.GetString("format") ?? defaultFormat;
        var da = DateParsing.TryParse(a, format);
        var db = DateParsing.TryParse(b, format);
        int emptyAlign;
        if (da is null) emptyAlign = db is null ? 0 : -1;
        else if (db is null) emptyAlign = 1;
        else return da.Value.CompareTo(db.Value);
        return AlignEmpty(emptyAlign, dir, p);
    }

    /// <summary>Array sort by <c>type</c>: length (default), sum, max, min, avg, string.</summary>
    public static int Array(object? a, object? b, Row aRow, Row bRow, Column column, SortDirection dir, ParamBag p)
    {
        var type = p.GetString("type") ?? "length";
        var valueMap = p.GetString("valueMap");
        static bool IsArray(object? v) => v is IEnumerable && v is not string;
        List<object?> Values(object v)
        {
            var list = ((IEnumerable)v).Cast<object?>().ToList();
            if (valueMap is not null)
            {
                var acc = new FieldAccessor(valueMap, column.Table.Options.NestedFieldSeparator);
                list = list.Select(x => x is null ? null : acc.GetValue(x)).ToList();
            }

            return list;
        }

        object Calc(object v)
        {
            var values = Values(v);
            var nums = values.Select(JsValue.ToNumber).ToList();
            return type switch
            {
                "length" => (double)values.Count,
                "sum" => nums.Sum(),
                "max" => nums.Count == 0 ? double.NegativeInfinity : nums.Max(),
                "min" => nums.Count == 0 ? double.PositiveInfinity : nums.Min(),
                "avg" => nums.Count == 0 ? double.NaN : nums.Average(),
                "string" => string.Concat(values.Select(JsValue.ToDisplayString)),
                _ => (double)values.Count,
            };
        }

        int emptyAlign;
        if (!IsArray(a)) emptyAlign = !IsArray(b) ? 0 : -1;
        else if (!IsArray(b)) emptyAlign = 1;
        else
        {
            if (type == "string")
                return Sign(string.Compare(((string)Calc(a!)).ToLowerInvariant(), ((string)Calc(b!)).ToLowerInvariant(), StringComparison.CurrentCulture));

            // Upstream returns calc(b) - calc(a) here (descending for "asc"); kept for parity.
            return Sign((double)Calc(b!) - (double)Calc(a!));
        }

        return AlignEmpty(emptyAlign, dir, p);
    }
}

/// <summary>Parses dates the way Tabulator's luxon-based sorters/formatters do.</summary>
internal static class DateParsing
{
    /// <summary>
    /// Parses <paramref name="value"/> using a luxon-style format ("iso", "x" for epoch ms, or a pattern such as
    /// "dd/MM/yyyy HH:mm"). Luxon and .NET share the common tokens (yyyy, MM, dd, HH, mm, ss).
    /// Returns null when the value is empty or invalid.
    /// </summary>
    public static DateTimeOffset? TryParse(object? value, string format)
    {
        switch (value)
        {
            case null: return null;
            case DateTimeOffset dto: return dto;
            case DateTime dt: return new DateTimeOffset(dt.Kind == DateTimeKind.Unspecified ? System.DateTime.SpecifyKind(dt, DateTimeKind.Utc) : dt);
        }

        if (format == "x")
        {
            var ms = JsValue.ToNumber(value);
            return double.IsNaN(ms) ? null : DateTimeOffset.FromUnixTimeMilliseconds((long)ms);
        }

        var s = JsValue.ToDisplayString(value).Trim();
        if (s.Length == 0) return null;
        if (format == "iso")
        {
            return DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var iso) ? iso : null;
        }

        return DateTimeOffset.TryParseExact(s, ToDotNetFormat(format), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var r)
            ? r
            : null;
    }

    /// <summary>Formats a date with a luxon-style format.</summary>
    public static string Format(DateTimeOffset value, string format) => format switch
    {
        "iso" => value.ToString("o", CultureInfo.InvariantCulture),
        "x" => value.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture),
        _ => value.ToString(ToDotNetFormat(format), CultureInfo.InvariantCulture),
    };

    /// <summary>
    /// Maps luxon tokens that differ from .NET ("a" meridiem, "SSS" ms) to .NET equivalents.
    /// Text in single or double quotes and a character after a backslash are literals in .NET formats,
    /// so they are copied unchanged (luxon quotes literals with single quotes too).
    /// </summary>
    internal static string ToDotNetFormat(string luxon)
    {
        var sb = new System.Text.StringBuilder(luxon.Length + 4);
        var i = 0;
        while (i < luxon.Length)
        {
            var c = luxon[i];
            if (c == '\\')
            {
                sb.Append(c);
                if (i + 1 < luxon.Length) sb.Append(luxon[i + 1]);
                i += 2;
            }
            else if (c == '\'' || c == '"')
            {
                var end = luxon.IndexOf(c, i + 1);
                if (end < 0) end = luxon.Length - 1;
                sb.Append(luxon, i, end - i + 1);
                i = end + 1;
            }
            else if (c == 'a')
            {
                // A run of "a" is one meridiem token.
                while (i < luxon.Length && luxon[i] == 'a') i++;
                sb.Append("tt");
            }
            else if (c == 'S' && string.CompareOrdinal(luxon, i, "SSS", 0, 3) == 0)
            {
                sb.Append("fff");
                i += 3;
            }
            else
            {
                sb.Append(c);
                i++;
            }
        }

        return sb.ToString();
    }
}
