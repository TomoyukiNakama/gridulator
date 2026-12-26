// Ported from Tabulator (MIT) src/js/modules/Format/Format.js and defaults/formatters/*.js
using System.Collections;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Gridulator.Data;
using Gridulator.Rendering;

namespace Gridulator.Modules;

/// <summary>
/// Cell formatting (Tabulator "format" module). Formatters return <see cref="CellContent"/>
/// instead of HTML; every platform draws each content type.
/// </summary>
public sealed class FormatModule : GridModule
{
    private static readonly Regex Tags = new("<[^>]*>", RegexOptions.CultureInvariant);
    private static readonly Regex Thousands = new(@"(\d+)(\d{3})", RegexOptions.CultureInvariant);

    internal FormatModule(GridTable table)
        : base(table)
    {
    }

    /// <inheritdoc />
    public override string Name => "format";

    /// <summary>Registry of named formatters.</summary>
    public static Dictionary<string, FormatterFunc> Formatters { get; } = new(StringComparer.Ordinal)
    {
        ["plaintext"] = (c, p) => CellContent.FromText(JsValue.ToDisplayString(c.Value)),
        ["textarea"] = (c, p) => new TextContent(JsValue.ToDisplayString(c.Value)) { Wrap = true },
        ["html"] = (c, p) => CellContent.FromText(System.Net.WebUtility.HtmlDecode(Tags.Replace(JsValue.ToDisplayString(c.Value), string.Empty))),
        ["money"] = Money,
        ["link"] = Link,
        ["image"] = Image,
        ["tickCross"] = TickCross,
        ["datetime"] = DateTimeFormatter,
        ["datetimediff"] = DateTimeDiff,
        ["lookup"] = Lookup,
        ["star"] = Star,
        ["traffic"] = Traffic,
        ["progress"] = Progress,
        ["color"] = (c, p) => new TextContent(string.Empty) { Background = GridColor.TryParse(JsValue.ToDisplayString(c.Value), out var col) ? col : null },
        ["buttonTick"] = (c, p) => new GlyphContent(GlyphKind.Tick),
        ["buttonCross"] = (c, p) => new GlyphContent(GlyphKind.Cross),
        ["toggle"] = Toggle,
        ["rownum"] = (c, p) => CellContent.FromText(c.Row.Position > 0 ? c.Row.Position.ToString(CultureInfo.InvariantCulture) : string.Empty),
        ["handle"] = (c, p) => new GlyphContent(GlyphKind.Handle),

        // Upstream responsiveCollapse: a round toggle, minus while the row's list of hidden columns is open, plus when closed.
        [ResponsiveLayoutModule.CollapseFormatter] = (c, p) => new GlyphContent(c.Row.Table.Responsive.IsOpen(c.Row) ? GlyphKind.Collapse : GlyphKind.Expand),
        ["array"] = ArrayFormatter,
        ["json"] = Json,
        ["adaptable"] = (c, p) => CellContent.FromText(JsValue.ToDisplayString(c.Value)),
        ["rowSelection"] = (c, p) => new CheckboxContent(c.Row.IsSelected),
    };

    /// <summary>Formats a cell for display.</summary>
    public CellContent Format(Cell cell)
    {
        if (cell is null) throw new ArgumentNullException(nameof(cell));
        var def = cell.Column.Definition;
        var p = def.FormatterParams ?? ParamBag.Empty;
        if (def.FormatterFunction is { } custom) return custom(cell, p);
        if (def.Formatter is { } name && Formatters.TryGetValue(name, out var f)) return f(cell, p);
        return Formatters["plaintext"](cell, p);
    }

    /// <summary>
    /// Formats a column's cell in a calc row. Upstream ColumnCalcs.generateRow gives each calc cell the column's
    /// <c>topCalcFormatter</c>/<c>bottomCalcFormatter</c> (with <c>*CalcFormatterParams</c>) and otherwise the
    /// "plaintext" formatter: the column's own <see cref="ColumnDefinition.Formatter"/> is never used for calc rows.
    /// Every column's cell is formatted, also columns without a calculation (their value is null).
    /// </summary>
    public CellContent FormatCalc(CalcRow calc, Column column)
    {
        if (calc is null) throw new ArgumentNullException(nameof(calc));
        if (column is null) throw new ArgumentNullException(nameof(column));
        var def = column.Definition;
        var cell = calc.GetCell(column);
        var custom = calc.IsTop ? def.TopCalcFormatterFunction : def.BottomCalcFormatterFunction;
        var name = calc.IsTop ? def.TopCalcFormatter : def.BottomCalcFormatter;
        var p = (calc.IsTop ? def.TopCalcFormatterParams : def.BottomCalcFormatterParams) ?? ParamBag.Empty;
        if (custom is not null) return custom(cell, p);
        if (name is not null && Formatters.TryGetValue(name, out var f)) return f(cell, p);
        return Formatters["plaintext"](cell, ParamBag.Empty);
    }

    /// <summary>Formatted text of a cell (used for fitData measuring, clipboard "formatted" mode, tooltips).</summary>
    public string FormatText(Cell cell) => Format(cell).PlainText;

    private static CellContent Money(Cell cell, ParamBag p)
    {
        var raw = cell.Value;
        var floatVal = JsValue.ParseFloat(raw);
        if (double.IsNaN(floatVal)) return CellContent.FromText(JsValue.ToDisplayString(raw));

        var decimalSym = p.GetString("decimal") is { Length: > 0 } d ? d : ".";
        var thousandSym = p.GetString("thousand") is { Length: > 0 } t ? t : ",";
        var negativeSign = p.TryGetValue("negativeSign", out var ns) && ns is not null ? ns : "-";
        var symbol = p.GetString("symbol") ?? string.Empty;
        var after = p.GetBool("symbolAfter");
        var precision = p.ContainsKey("precision") ? p["precision"] : 2;

        object sign = string.Empty;
        if (floatVal < 0)
        {
            floatVal = Math.Abs(floatVal);
            sign = negativeSign;
        }

        var number = precision is null or false ? JsValue.FormatNumber(floatVal) : JsValue.ToFixed(floatVal, (int)JsValue.ToNumber(precision));
        var parts = number.Split('.');
        var integer = parts[0];
        var dec = parts.Length > 1 ? decimalSym + parts[1] : string.Empty;
        if (!(p.TryGetValue("thousand", out var th) && th is false))
        {
            while (Thousands.IsMatch(integer)) integer = Thousands.Replace(integer, "$1" + thousandSym + "$2", 1);
        }

        var value = integer + dec;
        if (sign is true)
        {
            value = "(" + value + ")";
            return CellContent.FromText(after ? value + symbol : symbol + value);
        }

        var s = sign as string ?? string.Empty;
        return CellContent.FromText(after ? s + value + symbol : s + symbol + value);
    }

    private static CellContent Link(Cell cell, ParamBag p)
    {
        var value = cell.Value;
        var urlPrefix = p.GetString("urlPrefix") ?? string.Empty;
        string label;
        if (p.TryGetValue("labelField", out var lf) && lf is string lfs) label = JsValue.ToDisplayString(cell.Row.GetValue(lfs));
        else if (p.TryGetValue("label", out var l) && l is not null) label = l is Func<Cell, string> lfn ? lfn(cell) : JsValue.ToDisplayString(l);
        else label = JsValue.ToDisplayString(value);

        string url;
        if (p.TryGetValue("url", out var u) && u is not null) url = u is Func<Cell, string> ufn ? ufn(cell) : JsValue.ToDisplayString(u);
        else if (p.TryGetValue("urlField", out var uf) && uf is string ufs) url = urlPrefix + JsValue.ToDisplayString(cell.Row.GetValue(ufs));
        else url = urlPrefix + JsValue.ToDisplayString(value);

        return new TextContent(label) { Url = url, Underline = true, Foreground = cell.Table.Theme.Link };
    }

    private static CellContent Image(Cell cell, ParamBag p)
    {
        var src = (p.GetString("urlPrefix") ?? string.Empty) + JsValue.ToDisplayString(cell.Value) + (p.GetString("urlSuffix") ?? string.Empty);
        return new ImageContent(src)
        {
            Width = p.ContainsKey("width") ? p.GetDouble("width") : null,
            Height = p.ContainsKey("height") ? p.GetDouble("height") : null,
        };
    }

    private static CellContent TickCross(Cell cell, ParamBag p)
    {
        var value = cell.Value;
        var empty = p.GetBool("allowEmpty");
        var truthy = p.GetBool("allowTruthy");
        var trueValueSet = p.ContainsKey("trueValue");
        var isTrue = trueValueSet
            ? Equals(value, p["trueValue"])
            : (truthy && JsValue.IsTruthy(value)) || value is true || value is "true" || value is "True" || value is "1"
              || (JsValue.IsNumber(value) && JsValue.ToNumber(value) == 1);
        if (isTrue) return new TickCrossContent(true);
        if (empty && (value is null || value is "null" || value is "")) return new TickCrossContent(null);
        var crossElement = p.TryGetValue("crossElement", out var ce) ? ce : null;
        return new TickCrossContent(false) { ShowCross = crossElement is not false };
    }

    private static CellContent DateTimeFormatter(Cell cell, ParamBag p)
    {
        var input = p.GetString("inputFormat") ?? "yyyy-MM-dd HH:mm:ss";
        var output = p.GetString("outputFormat") ?? "dd/MM/yyyy HH:mm:ss";
        var value = cell.Value;
        var parsed = DateParsing.TryParse(value, input);
        if (parsed is not null) return CellContent.FromText(DateParsing.Format(parsed.Value, output));
        if (p.TryGetValue("invalidPlaceholder", out var ph))
        {
            if (ph is true) return CellContent.FromText(JsValue.ToDisplayString(value));
            if (ph is Func<object?, string> f) return CellContent.FromText(f(value));
            return CellContent.FromText(JsValue.ToDisplayString(ph));
        }

        return CellContent.Empty;
    }

    /// <summary>
    /// Gridulator addition: display of DateTime/DateTimeOffset values in columns created by AutoColumns.
    /// <c>yyyy-MM-dd</c> when the time of day is 00:00:00, otherwise <c>yyyy-MM-dd HH:mm:ss</c> (decided per value;
    /// a DateTimeOffset shows its own clock time without the offset). Other values show as plain text.
    /// Only the display changes: sorting, filtering, clipboard and downloads use the raw value.
    /// </summary>
    internal static CellContent AutoDateTime(Cell cell, ParamBag p) => CellContent.FromText(AutoDateTimeText(cell.Value));

    internal static string AutoDateTimeText(object? value)
    {
        DateTime? clock = value switch
        {
            DateTime dt => dt,
            DateTimeOffset dto => dto.DateTime,
            _ => null,
        };
        if (clock is not { } c) return JsValue.ToDisplayString(value);
        return c.ToString(c.TimeOfDay == TimeSpan.Zero ? "yyyy-MM-dd" : "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
    }

    private static CellContent DateTimeDiff(Cell cell, ParamBag p)
    {
        var input = p.GetString("inputFormat") ?? "yyyy-MM-dd HH:mm:ss";
        var parsed = DateParsing.TryParse(cell.Value, input);
        if (parsed is null)
        {
            return p.TryGetValue("invalidPlaceholder", out var ph) && ph is not null
                ? CellContent.FromText(ph is true ? JsValue.ToDisplayString(cell.Value) : JsValue.ToDisplayString(ph))
                : CellContent.Empty;
        }

        var other = p.TryGetValue("date", out var dv) && DateParsing.TryParse(dv, input) is { } od ? od : DateTimeOffset.Now;
        var diff = parsed.Value - other;
        var unit = p.GetString("unit") ?? "days";
        var amount = unit switch
        {
            "years" => diff.TotalDays / 365.25,
            "months" => diff.TotalDays / 30.4375,
            "weeks" => diff.TotalDays / 7,
            "hours" => diff.TotalHours,
            "minutes" => diff.TotalMinutes,
            "seconds" => diff.TotalSeconds,
            _ => diff.TotalDays,
        };
        var text = JsValue.FormatNumber(Math.Truncate(amount));
        if (p.TryGetValue("suffix", out var suffix) && suffix is not null && suffix is not false)
            text += " " + (suffix is true ? unit : JsValue.ToDisplayString(suffix));
        return CellContent.FromText(text);
    }

    private static CellContent Lookup(Cell cell, ParamBag p)
    {
        var key = JsValue.ToDisplayString(cell.Value);
        return CellContent.FromText(p.TryGetValue(key, out var v) ? JsValue.ToDisplayString(v) : string.Empty);
    }

    private static CellContent Star(Cell cell, ParamBag p)
    {
        var max = p.ContainsKey("stars") ? (int)p.GetDouble("stars", 5) : 5;
        var raw = cell.Value;
        var value = JsValue.IsTruthy(raw) ? JsValue.ParseFloat(raw) : 0;
        value = double.IsNaN(value) ? 0 : Math.Truncate(value);
        value = Math.Max(0, Math.Min(value, max));
        return new StarContent(value, max);
    }

    private static double Percent(object? raw, ParamBag p)
    {
        var max = p.ContainsKey("max") && p.GetDouble("max") != 0 ? p.GetDouble("max") : 100;
        var min = p.ContainsKey("min") && p.GetDouble("min") != 0 ? p.GetDouble("min") : 0;
        var v = JsValue.ParseFloat(JsValue.IsTruthy(raw) ? raw : 0);
        if (double.IsNaN(v)) v = 0;
        v = Math.Max(min, Math.Min(max, v));
        var percent = (max - min) / 100;
        return Math.Round((v - min) / percent, MidpointRounding.AwayFromZero);
    }

    private static GridColor PickColor(object? spec, double percent, object? value, GridColor fallback)
    {
        switch (spec)
        {
            case string s when GridColor.TryParse(s, out var c):
                return c;
            case Func<object?, string> f when GridColor.TryParse(f(value), out var fc):
                return fc;
            case IEnumerable list when spec is not string:
                var colors = list.Cast<object?>().Select(x => JsValue.ToDisplayString(x)).ToList();
                if (colors.Count == 0) return fallback;
                var unit = 100.0 / colors.Count;
                var index = (int)Math.Floor(percent / unit);
                index = Math.Max(0, Math.Min(index, colors.Count - 1));
                return GridColor.TryParse(colors[index], out var lc) ? lc : fallback;
            default:
                return fallback;
        }
    }

    private static CellContent Progress(Cell cell, ParamBag p)
    {
        var raw = cell.Value;
        var percent = Percent(raw, p);
        var color = PickColor(p.TryGetValue("color", out var cs) ? cs : null, percent, raw, GridColor.Parse("#2DC214"));
        string? legend = null;
        if (p.TryGetValue("legend", out var lg))
        {
            legend = lg switch
            {
                string s => s,
                Func<object?, string> f => f(raw),
                true => JsValue.ToDisplayString(raw ?? 0),
                _ => null,
            };
        }

        GridColor? legendColor = p.TryGetValue("legendColor", out var lcs) ? PickColor(lcs, percent, raw, GridColor.Parse("#000")) : null;
        var align = p.GetString("legendAlign") switch
        {
            "left" => HorizontalAlign.Left,
            "right" => HorizontalAlign.Right,
            _ => HorizontalAlign.Center,
        };
        return new ProgressContent(percent / 100, color) { Legend = legend, LegendColor = legendColor, LegendAlign = align };
    }

    private static CellContent Traffic(Cell cell, ParamBag p)
    {
        var raw = cell.Value;
        if (raw is null) return CellContent.Empty;
        var percent = Percent(raw, p);
        object? spec = p.TryGetValue("color", out var cs) ? cs : new[] { "red", "orange", "green" };
        return new TrafficLightContent(PickColor(spec, percent, raw, GridColor.Parse("#666666")), JsValue.ToDisplayString(raw));
    }

    private static CellContent Toggle(Cell cell, ParamBag p)
    {
        var value = cell.Value;
        var onValue = p.ContainsKey("onValue") ? p["onValue"] : true;
        var state = p.GetBool("onTruthy") ? JsValue.IsTruthy(value) : Equals(value, onValue) || JsValue.LooseEquals(value, onValue) && value is not string;
        var onColor = p.GetString("onColor") is { } oc && GridColor.TryParse(oc, out var on) ? on : GridColor.Parse("#2DC214");
        var offColor = p.GetString("offColor") is { } fc && GridColor.TryParse(fc, out var off) ? off : GridColor.Parse("#ccc");
        return new ToggleContent(state, onColor, offColor);
    }

    private static CellContent ArrayFormatter(Cell cell, ParamBag p)
    {
        var delimiter = p.GetString("delimiter") ?? ",";
        if (cell.Value is not IEnumerable e || cell.Value is string) return CellContent.Empty;
        var items = e.Cast<object?>();
        if (p.GetString("valueMap") is { } map)
        {
            var acc = new FieldAccessor(map, cell.Table.Options.NestedFieldSeparator);
            items = items.Select(x => x is null ? null : acc.GetValue(x));
        }

        return CellContent.FromText(string.Join(delimiter, items.Select(JsValue.ToDisplayString)));
    }

    private static CellContent Json(Cell cell, ParamBag p)
    {
        var multiline = !p.ContainsKey("multiline") || p.GetBool("multiline");
        var indent = p.GetString("indent") ?? "\t";
        var sb = new StringBuilder();
        WriteJson(sb, cell.Value, multiline ? indent : null, 0);
        return new TextContent(sb.ToString()) { Wrap = multiline };
    }

    internal static void WriteJson(StringBuilder sb, object? value, string? indent, int depth)
    {
        string Pad(int d) => indent is null ? string.Empty : "\n" + string.Concat(Enumerable.Repeat(indent, d));
        switch (value)
        {
            case null:
                sb.Append("null");
                return;
            case string s:
                sb.Append('"').Append(s.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t")).Append('"');
                return;
            case bool b:
                sb.Append(b ? "true" : "false");
                return;
            case DateTime or DateTimeOffset:
                sb.Append('"').Append(JsValue.ToJsString(value)).Append('"');
                return;
            case IDictionary<string, object?> dict:
                sb.Append('{');
                var first = true;
                foreach (var kv in dict)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    sb.Append(Pad(depth + 1));
                    WriteJson(sb, kv.Key, indent, depth + 1);
                    sb.Append(indent is null ? ":" : ": ");
                    WriteJson(sb, kv.Value, indent, depth + 1);
                }

                if (!first) sb.Append(Pad(depth));
                sb.Append('}');
                return;
            case IEnumerable list:
                sb.Append('[');
                var f2 = true;
                foreach (var item in list)
                {
                    if (!f2) sb.Append(',');
                    f2 = false;
                    sb.Append(Pad(depth + 1));
                    WriteJson(sb, item, indent, depth + 1);
                }

                if (!f2) sb.Append(Pad(depth));
                sb.Append(']');
                return;
            default:
                if (JsValue.IsNumber(value))
                {
                    sb.Append(JsValue.ToJsString(value));
                    return;
                }

                var props = value.GetType().GetProperties().Where(pp => pp.CanRead && pp.GetIndexParameters().Length == 0)
                    .ToDictionary(pp => pp.Name, pp => (object?)pp.GetValue(value), StringComparer.Ordinal);
                WriteJson(sb, props, indent, depth);
                return;
        }
    }
}
