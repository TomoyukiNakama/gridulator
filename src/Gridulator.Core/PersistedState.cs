// Ported from Tabulator (MIT) src/js/modules/Persistence/Persistence.js
using System.Globalization;
using System.Text;

namespace Gridulator;

/// <summary>Which parts of the table layout to save or restore (Tabulator <c>persistence: { sort, filter, ... }</c>).</summary>
[Flags]
public enum PersistenceParts
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>Sorters.</summary>
    Sort = 1,

    /// <summary>Programmatic filters (function filters are skipped, as upstream).</summary>
    Filter = 2,

    /// <summary>Header filter values.</summary>
    HeaderFilter = 4,

    /// <summary>Group-by fields (grouping by functions is skipped).</summary>
    Group = 8,

    /// <summary>Page size and current page.</summary>
    Page = 16,

    /// <summary>Column order, widths and visibility.</summary>
    Columns = 32,

    /// <summary>Everything (upstream <c>persistence: true</c>).</summary>
    All = Sort | Filter | HeaderFilter | Group | Page | Columns,
}

/// <summary>Saved table layout (internal model of the persistence string).</summary>
internal sealed class PersistedState
{
    public List<PersistedSort>? Sort { get; set; }

    public List<PersistedFilter>? Filter { get; set; }

    public List<PersistedFilter>? HeaderFilter { get; set; }

    public List<string>? GroupBy { get; set; }

    public int? PageSize { get; set; }

    public int? Page { get; set; }

    public List<PersistedColumn>? Columns { get; set; }
}

internal sealed class PersistedSort
{
    public string Field { get; set; } = string.Empty;

    public SortDirection Dir { get; set; }
}

internal sealed class PersistedFilter
{
    public string Field { get; set; } = string.Empty;

    public string? Type { get; set; }

    public object? Value { get; set; }
}

internal sealed class PersistedColumn
{
    public string? Field { get; set; }

    public string? Title { get; set; }

    public double? Width { get; set; }

    public bool Visible { get; set; } = true;

    public List<PersistedColumn>? Columns { get; set; }
}

/// <summary>
/// The persistence string: JSON, written and read here so that Core needs no JSON package on netstandard2.0.
/// Filter values round-trip as null, bool, string or number; dates are written as ISO 8601 strings.
/// </summary>
internal static class PersistedStateJson
{
    private const int Version = 1;

    public static string Write(PersistedState state)
    {
        var o = new Dictionary<string, object?> { ["version"] = Version };
        if (state.Sort is { } sort)
            o["sort"] = sort.Select(s => (object?)new Dictionary<string, object?> { ["field"] = s.Field, ["dir"] = s.Dir == SortDirection.Desc ? "desc" : "asc" }).ToList();
        if (state.Filter is { } filter) o["filter"] = filter.Select(WriteFilter).ToList();
        if (state.HeaderFilter is { } headers) o["headerFilter"] = headers.Select(WriteFilter).ToList();
        if (state.GroupBy is { } group) o["groupBy"] = group.Cast<object?>().ToList();
        if (state.PageSize is { } size) o["pageSize"] = size;
        if (state.Page is { } page) o["page"] = page;
        if (state.Columns is { } columns) o["columns"] = columns.Select(WriteColumn).ToList();
        var sb = new StringBuilder();
        Json.Write(sb, o);
        return sb.ToString();
    }

    private static object? WriteFilter(PersistedFilter f)
    {
        var d = new Dictionary<string, object?> { ["field"] = f.Field };
        if (f.Type is not null) d["type"] = f.Type;
        d["value"] = f.Value;
        return d;
    }

    private static object? WriteColumn(PersistedColumn c)
    {
        var d = new Dictionary<string, object?>();
        if (c.Field is not null) d["field"] = c.Field;
        if (c.Title is not null) d["title"] = c.Title;
        if (c.Width is { } w) d["width"] = w;
        d["visible"] = c.Visible;
        if (c.Columns is { } children) d["columns"] = children.Select(WriteColumn).ToList();
        return d;
    }

    /// <summary>Parses a persistence string. Unknown properties are ignored (forward compatibility).</summary>
    public static PersistedState Read(string text)
    {
        object? root;
        try
        {
            root = Json.Parse(text);
        }
        catch (FormatException e)
        {
            throw new FormatException("The table state string is not valid: " + e.Message, e);
        }

        if (root is not Dictionary<string, object?> o) throw new FormatException("The table state string is not valid: expected a JSON object.");
        return new PersistedState
        {
            Sort = List(o, "sort")?.OfType<Dictionary<string, object?>>()
                .Select(d => new PersistedSort { Field = Str(d, "field") ?? string.Empty, Dir = Str(d, "dir") == "desc" ? SortDirection.Desc : SortDirection.Asc })
                .Where(s => s.Field.Length > 0).ToList(),
            Filter = List(o, "filter")?.OfType<Dictionary<string, object?>>().Select(ReadFilter).Where(f => f.Field.Length > 0).ToList(),
            HeaderFilter = List(o, "headerFilter")?.OfType<Dictionary<string, object?>>().Select(ReadFilter).Where(f => f.Field.Length > 0).ToList(),
            GroupBy = List(o, "groupBy")?.OfType<string>().ToList(),
            PageSize = Int(o, "pageSize"),
            Page = Int(o, "page"),
            Columns = List(o, "columns")?.OfType<Dictionary<string, object?>>().Select(ReadColumn).ToList(),
        };
    }

    private static PersistedFilter ReadFilter(Dictionary<string, object?> d) =>
        new() { Field = Str(d, "field") ?? string.Empty, Type = Str(d, "type"), Value = d.TryGetValue("value", out var v) ? v : null };

    private static PersistedColumn ReadColumn(Dictionary<string, object?> d) => new()
    {
        Field = Str(d, "field"),
        Title = Str(d, "title"),
        Width = d.TryGetValue("width", out var w) && w is not null and not string and not bool ? Convert.ToDouble(w, CultureInfo.InvariantCulture) : null,
        Visible = !d.TryGetValue("visible", out var v) || v is not false,
        Columns = List(d, "columns")?.OfType<Dictionary<string, object?>>().Select(ReadColumn).ToList(),
    };

    private static List<object?>? List(Dictionary<string, object?> d, string key) => d.TryGetValue(key, out var v) ? v as List<object?> : null;

    private static string? Str(Dictionary<string, object?> d, string key) => d.TryGetValue(key, out var v) ? v as string : null;

    private static int? Int(Dictionary<string, object?> d, string key) =>
        d.TryGetValue(key, out var v) && v is int or long or double ? Convert.ToInt32(v, CultureInfo.InvariantCulture) : null;
}

/// <summary>Minimal JSON writer/parser for <see cref="PersistedStateJson"/>.</summary>
internal static class Json
{
    public static void Write(StringBuilder sb, object? value)
    {
        switch (value)
        {
            case null:
                sb.Append("null");
                break;
            case bool b:
                sb.Append(b ? "true" : "false");
                break;
            case string s:
                WriteString(sb, s);
                break;
            case DateTime dt:
                WriteString(sb, dt.ToString("o", CultureInfo.InvariantCulture));
                break;
            case DateTimeOffset dto:
                WriteString(sb, dto.ToString("o", CultureInfo.InvariantCulture));
                break;
            case double d:
                sb.Append(double.IsNaN(d) || double.IsInfinity(d) ? "null" : d.ToString("R", CultureInfo.InvariantCulture));
                break;
            case float f:
                Write(sb, (double)f);
                break;
            case decimal m:
                sb.Append(m.ToString(CultureInfo.InvariantCulture));
                break;
            case sbyte or byte or short or ushort or int or uint or long or ulong:
                sb.Append(Convert.ToString(value, CultureInfo.InvariantCulture));
                break;
            case IDictionary<string, object?> map:
                sb.Append('{');
                var first = true;
                foreach (var kv in map)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    WriteString(sb, kv.Key);
                    sb.Append(':');
                    Write(sb, kv.Value);
                }

                sb.Append('}');
                break;
            case IEnumerable<object?> list:
                sb.Append('[');
                var firstItem = true;
                foreach (var item in list)
                {
                    if (!firstItem) sb.Append(',');
                    firstItem = false;
                    Write(sb, item);
                }

                sb.Append(']');
                break;
            default:
                WriteString(sb, Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty);
                break;
        }
    }

    private static void WriteString(StringBuilder sb, string s)
    {
        sb.Append('"');
        foreach (var c in s)
        {
            switch (c)
            {
                case '"': sb.Append("\\\""); break;
                case '\\': sb.Append("\\\\"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < 0x20) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else sb.Append(c);
                    break;
            }
        }

        sb.Append('"');
    }

    /// <summary>Parses JSON into dictionaries, lists, strings, bools, null and numbers (int, long or double).</summary>
    public static object? Parse(string text)
    {
        if (text is null) throw new ArgumentNullException(nameof(text));
        var i = 0;
        var value = ParseValue(text, ref i);
        SkipWhite(text, ref i);
        if (i != text.Length) throw Error(i, "unexpected text after the value");
        return value;
    }

    private static object? ParseValue(string t, ref int i)
    {
        SkipWhite(t, ref i);
        if (i >= t.Length) throw Error(i, "unexpected end");
        var c = t[i];
        switch (c)
        {
            case '{':
            {
                i++;
                var d = new Dictionary<string, object?>(StringComparer.Ordinal);
                SkipWhite(t, ref i);
                if (Peek(t, i) == '}')
                {
                    i++;
                    return d;
                }

                while (true)
                {
                    SkipWhite(t, ref i);
                    if (Peek(t, i) != '"') throw Error(i, "expected a property name");
                    var key = ParseString(t, ref i);
                    SkipWhite(t, ref i);
                    if (Peek(t, i) != ':') throw Error(i, "expected ':'");
                    i++;
                    d[key] = ParseValue(t, ref i);
                    SkipWhite(t, ref i);
                    var n = Peek(t, i);
                    i++;
                    if (n == '}') return d;
                    if (n != ',') throw Error(i - 1, "expected ',' or '}'");
                }
            }

            case '[':
            {
                i++;
                var list = new List<object?>();
                SkipWhite(t, ref i);
                if (Peek(t, i) == ']')
                {
                    i++;
                    return list;
                }

                while (true)
                {
                    list.Add(ParseValue(t, ref i));
                    SkipWhite(t, ref i);
                    var n = Peek(t, i);
                    i++;
                    if (n == ']') return list;
                    if (n != ',') throw Error(i - 1, "expected ',' or ']'");
                }
            }

            case '"':
                return ParseString(t, ref i);
            case 't':
                Expect(t, ref i, "true");
                return true;
            case 'f':
                Expect(t, ref i, "false");
                return false;
            case 'n':
                Expect(t, ref i, "null");
                return null;
            default:
                return ParseNumber(t, ref i);
        }
    }

    private static char Peek(string t, int i) => i < t.Length ? t[i] : '\0';

    private static void Expect(string t, ref int i, string word)
    {
        if (string.CompareOrdinal(t, i, word, 0, word.Length) != 0) throw Error(i, "unexpected token");
        i += word.Length;
    }

    private static string ParseString(string t, ref int i)
    {
        i++; // opening quote
        var sb = new StringBuilder();
        while (true)
        {
            if (i >= t.Length) throw Error(i, "unterminated string");
            var c = t[i++];
            if (c == '"') return sb.ToString();
            if (c != '\\')
            {
                sb.Append(c);
                continue;
            }

            if (i >= t.Length) throw Error(i, "unterminated string");
            var e = t[i++];
            switch (e)
            {
                case '"': sb.Append('"'); break;
                case '\\': sb.Append('\\'); break;
                case '/': sb.Append('/'); break;
                case 'b': sb.Append('\b'); break;
                case 'f': sb.Append('\f'); break;
                case 'n': sb.Append('\n'); break;
                case 'r': sb.Append('\r'); break;
                case 't': sb.Append('\t'); break;
                case 'u':
                    if (i + 4 > t.Length || !int.TryParse(t.Substring(i, 4), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var code))
                        throw Error(i, "bad \\u escape");
                    sb.Append((char)code);
                    i += 4;
                    break;
                default:
                    throw Error(i - 1, "bad escape");
            }
        }
    }

    private static object ParseNumber(string t, ref int i)
    {
        var start = i;
        while (i < t.Length && (char.IsDigit(t[i]) || t[i] is '-' or '+' or '.' or 'e' or 'E')) i++;
        var s = t.Substring(start, i - start);
        if (s.Length == 0) throw Error(start, "unexpected character");
        if (s.IndexOfAny(new[] { '.', 'e', 'E' }) < 0 && long.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var l))
            return l is >= int.MinValue and <= int.MaxValue ? (object)(int)l : l;
        if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)) return d;
        throw Error(start, "bad number");
    }

    private static void SkipWhite(string t, ref int i)
    {
        while (i < t.Length && char.IsWhiteSpace(t[i])) i++;
    }

    private static FormatException Error(int position, string message) =>
        new(string.Format(CultureInfo.InvariantCulture, "{0} at position {1}", message, position));
}
