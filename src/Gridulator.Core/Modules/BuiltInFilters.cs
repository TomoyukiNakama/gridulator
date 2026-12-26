// Ported from Tabulator (MIT) src/js/modules/Filter/defaults/filters.js
using System.Collections;
using System.Text.RegularExpressions;
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>The built-in filters (Tabulator <c>Filter.filters</c>).</summary>
internal static class BuiltInFilters
{
    private static readonly Regex AndOr = new(@"\s+(AND|OR)\s+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Whitespace = new(@"\s+", RegexOptions.CultureInvariant);

    internal static Dictionary<string, FilterFunc> Create() => new(StringComparer.Ordinal)
    {
        ["="] = (f, v, d, p) => JsValue.LooseEquals(v, f),
        ["<"] = (f, v, d, p) => JsValue.LessThan(v, f),
        ["<="] = (f, v, d, p) => JsValue.LessThanOrEqual(v, f),
        [">"] = (f, v, d, p) => JsValue.GreaterThan(v, f),
        [">="] = (f, v, d, p) => JsValue.GreaterThanOrEqual(v, f),
        ["!="] = (f, v, d, p) => !JsValue.LooseEquals(v, f),
        ["regex"] = Regex_,
        ["like"] = Like,
        ["keywords"] = Keywords,
        ["starts"] = Starts,
        ["ends"] = Ends,
        ["in"] = In,
        ["smart"] = Smart,
        ["smarter"] = Smarter,
    };

    private static bool Regex_(object? filterVal, object? rowVal, object data, ParamBag p)
    {
        var rx = filterVal as Regex ?? new Regex(JsValue.ToDisplayString(filterVal));
        // RegExp.test coerces null/undefined to "null"/"undefined".
        return rx.IsMatch(JsValue.ToJsString(rowVal));
    }

    /// <summary>Case-insensitive "contains".</summary>
    public static bool Like(object? filterVal, object? rowVal, object data, ParamBag p)
    {
        if (filterVal is null) return rowVal is null;
        if (rowVal is null) return false;
        return JsValue.ToJsString(rowVal).ToLowerInvariant().Contains(JsValue.ToJsString(filterVal).ToLowerInvariant());
    }

    private static bool Keywords(object? filterVal, object? rowVal, object data, ParamBag p)
    {
        var separator = p.ContainsKey("separator") ? p.GetString("separator") ?? " " : " ";
        var keywords = JsValue.ToDisplayString(filterVal).ToLowerInvariant().Split(new[] { separator }, StringSplitOptions.None);
        var value = JsValue.ToDisplayString(rowVal).ToLowerInvariant();
        var matches = keywords.Count(k => value.Contains(k));
        return p.GetBool("matchAll") ? matches == keywords.Length : matches > 0;
    }

    private static bool Starts(object? filterVal, object? rowVal, object data, ParamBag p)
    {
        if (filterVal is null) return rowVal is null;
        if (rowVal is null) return false;
        return JsValue.ToJsString(rowVal).ToLowerInvariant().StartsWith(JsValue.ToJsString(filterVal).ToLowerInvariant(), StringComparison.Ordinal);
    }

    private static bool Ends(object? filterVal, object? rowVal, object data, ParamBag p)
    {
        if (filterVal is null) return rowVal is null;
        if (rowVal is null) return false;
        return JsValue.ToJsString(rowVal).ToLowerInvariant().EndsWith(JsValue.ToJsString(filterVal).ToLowerInvariant(), StringComparison.Ordinal);
    }

    private static bool In(object? filterVal, object? rowVal, object data, ParamBag p)
    {
        if (filterVal is IEnumerable e && filterVal is not string)
        {
            var list = e.Cast<object?>().ToList();
            // indexOf uses strict equality. Differs from upstream only by .NET's numeric types: numbers are compared by
            // value whatever their type (an int[] filter matches a decimal column), as JavaScript has one number type.
            return list.Count == 0 || list.Any(x => JsValue.StrictEquals(x, rowVal) || (x is string xs && rowVal is string rs && xs == rs));
        }

        return false;
    }

    private static bool IsEmptyCell(object? rowVal) => rowVal is null || JsValue.LooseEquals(rowVal, string.Empty);

    /// <summary>
    /// "smart" filter: "." non-empty, "!" empty, "&lt;=n", "&gt;=n", "&lt;n", "&gt;n", "=x",
    /// space-separated terms are ANDed, otherwise "like".
    /// </summary>
    public static bool Smart(object? filterVal, object? rowVal, object data, ParamBag p)
    {
        var search = JsValue.ToDisplayString(filterVal).Trim();
        if (search == ".") return !IsEmptyCell(rowVal);
        if (search == "!") return IsEmptyCell(rowVal);
        if (search.StartsWith("<=", StringComparison.Ordinal)) return JsValue.LessThanOrEqual(rowVal, JsValue.ParseFloat(search.Substring(2)));
        if (search.StartsWith(">=", StringComparison.Ordinal)) return JsValue.GreaterThanOrEqual(rowVal, JsValue.ParseFloat(search.Substring(2)));
        if (search.StartsWith("<", StringComparison.Ordinal)) return JsValue.LessThan(rowVal, JsValue.ParseFloat(search.Substring(1)));
        if (search.StartsWith(">", StringComparison.Ordinal)) return JsValue.GreaterThan(rowVal, JsValue.ParseFloat(search.Substring(1)));
        if (search.StartsWith("=", StringComparison.Ordinal)) return JsValue.LooseEquals(rowVal, search.Substring(1).Trim());
        if (search.IndexOf(' ') >= 0)
        {
            var terms = Whitespace.Split(search).Where(t => t.Length > 0).ToList();
            if (terms.Count > 1) return Smarter(string.Join(" AND ", terms), rowVal, data, p);
        }

        return Like(search, rowVal, data, p);
    }

    /// <summary>"smarter" filter: "smart" terms combined with AND / OR (left to right).</summary>
    public static bool Smarter(object? filterVal, object? rowVal, object data, ParamBag p)
    {
        var search = JsValue.ToDisplayString(filterVal).Trim();
        if (search.Length == 0) return true;

        // String.split with a capture group keeps the separators, like JavaScript.
        var parts = AndOr.Split(search);
        if (parts.Length == 1) return Smart(search, rowVal, data, p);

        bool? result = null;
        string? op = null;
        foreach (var raw in parts)
        {
            var part = raw.Trim();
            // The split is case-insensitive but only upper-case AND/OR act as operators upstream;
            // lower-case "and"/"or" are evaluated as ordinary search terms.
            if (part == "AND" || part == "OR")
            {
                op = part;
                continue;
            }

            var partResult = Smart(part, rowVal, data, p);
            if (result is null) result = partResult;
            else if (op == "AND") result = result.Value && partResult;
            else if (op == "OR") result = result.Value || partResult;
        }

        return result ?? true;
    }
}
