// Ported from Tabulator (MIT) src/js/modules/Validate/Validate.js and defaults/validators.js
using System.Text.RegularExpressions;
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>Cell validation (Tabulator "validate" module).</summary>
public sealed class ValidateModule : GridModule
{
    private readonly HashSet<Cell> _invalid = new();

    internal ValidateModule(GridTable table)
        : base(table)
    {
    }

    /// <inheritdoc />
    public override string Name => "validate";

    /// <summary>Registry of named validators.</summary>
    public static Dictionary<string, ValidatorFunc> Validators { get; } = new(StringComparer.Ordinal)
    {
        ["integer"] = (c, v, p) => IsEmpty(v) || (JsValue.ToNumber(v) is var n && !double.IsNaN(n) && !double.IsInfinity(n) && Math.Floor(n) == n),
        ["float"] = (c, v, p) => IsEmpty(v) || (JsValue.ToNumber(v) is var n && !double.IsNaN(n) && !double.IsInfinity(n) && n % 1 != 0),
        ["numeric"] = (c, v, p) => IsEmpty(v) || !double.IsNaN(JsValue.ToNumber(v)),
        ["string"] = (c, v, p) => IsEmpty(v) || double.IsNaN(JsValue.ToNumber(v)),
        ["alphanumeric"] = (c, v, p) => IsEmpty(v) || Regex.IsMatch(JsValue.ToJsString(v), "^[a-z0-9]+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant),
        ["max"] = (c, v, p) => IsEmpty(v) || JsValue.LessThanOrEqual(JsValue.ParseFloat(v), p),
        ["min"] = (c, v, p) => IsEmpty(v) || JsValue.GreaterThanOrEqual(JsValue.ParseFloat(v), p),
        ["starts"] = (c, v, p) => IsEmpty(v) || JsValue.ToJsString(v).ToLowerInvariant().StartsWith(JsValue.ToJsString(p).ToLowerInvariant(), StringComparison.Ordinal),
        ["ends"] = (c, v, p) => IsEmpty(v) || JsValue.ToJsString(v).ToLowerInvariant().EndsWith(JsValue.ToJsString(p).ToLowerInvariant(), StringComparison.Ordinal),
        ["minLength"] = (c, v, p) => IsEmpty(v) || JsValue.GreaterThanOrEqual(JsValue.ToJsString(v).Length, p),
        ["maxLength"] = (c, v, p) => IsEmpty(v) || JsValue.LessThanOrEqual(JsValue.ToJsString(v).Length, p),
        ["in"] = (c, v, p) => IsEmpty(v) || InList(v, p),
        ["regex"] = (c, v, p) => IsEmpty(v) || new Regex(JsValue.ToDisplayString(p)).IsMatch(JsValue.ToJsString(v)),
        ["unique"] = Unique,
        ["required"] = (c, v, p) => !IsEmpty(v),
    };

    private static bool IsEmpty(object? v) => v is null || (v is string s && s.Length == 0);

    private static bool InList(object? value, object? parameter)
    {
        IEnumerable<object?> items = parameter is string s
            ? s.Split('|')
            : parameter is System.Collections.IEnumerable e ? e.Cast<object?>() : Array.Empty<object?>();
        // Upstream parameters.indexOf(value): strict equality, so the text "1" does not match the number 1. Numbers of
        // different .NET types are compared by value (JavaScript has one number type).
        return items.Any(x => JsValue.StrictEquals(x, value));
    }

    private static bool Unique(Cell cell, object? value, object? parameter)
    {
        if (IsEmpty(value)) return true;
        var ignoreCase = parameter is "ignorecase";
        bool Eq(object? x, object? y) => ignoreCase && x is string xs && y is string ys
            ? string.Equals(xs, ys, StringComparison.OrdinalIgnoreCase)
            : JsValue.LooseEquals(x, y);
        return !cell.Table.RowManager.Rows.Any(r => !ReferenceEquals(r.Data, cell.Row.Data) && Eq(value, cell.Column.GetFieldValue(r.Data)));
    }

    /// <summary>Cells currently marked invalid (Tabulator <c>getInvalidCells</c>).</summary>
    public IReadOnlyCollection<Cell> InvalidCells => _invalid;

    /// <summary>True if the column has any validators.</summary>
    public static bool HasValidators(Column column) =>
        column?.Definition.Validators is { Count: > 0 } || column?.Definition.ValidatorFunctions is { Count: > 0 };

    /// <summary>Runs a column's validators on a value. Returns the names of failed validators.</summary>
    public IReadOnlyList<string> Validate(Cell cell, object? value)
    {
        if (cell is null) throw new ArgumentNullException(nameof(cell));
        var failed = new List<string>();
        var def = cell.Column.Definition;
        if (def.Validators is { } list)
        {
            foreach (var spec in list)
            {
                var (type, param) = Parse(spec);
                // Upstream _buildValidator: an unknown validator is warned about (GridWarnings, when the column is
                // created) and ignored.
                if (!Validators.TryGetValue(type, out var func)) continue;
                if (!func(cell, value, param)) failed.Add(spec);
            }
        }

        if (def.ValidatorFunctions is { } funcs)
        {
            var i = 0;
            foreach (var f in funcs)
            {
                if (!f(cell, value, null)) failed.Add("function" + (i == 0 ? string.Empty : i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                i++;
            }
        }

        return failed;
    }

    /// <summary>Validates a cell's current value and marks it (Tabulator <c>cell.validate</c>).</summary>
    public bool ValidateCell(Cell cell)
    {
        var errors = Validate(cell, cell.Value);
        SetErrors(cell, errors);
        return errors.Count == 0;
    }

    /// <summary>Validates all cells of displayed rows (Tabulator <c>table.validate</c>). Returns invalid cells.</summary>
    public IReadOnlyList<Cell> ValidateTable()
    {
        var invalid = new List<Cell>();
        foreach (var row in Table.RowManager.Rows)
        {
            foreach (var col in Table.Columns.Leaves.Where(HasValidators))
            {
                var cell = row.GetCell(col);
                if (!ValidateCell(cell)) invalid.Add(cell);
            }
        }

        Table.Invalidate(InvalidationKind.Render);
        return invalid;
    }

    /// <summary>Clears validation marks (Tabulator <c>clearCellValidation</c>).</summary>
    public void ClearValidation(IEnumerable<Cell>? cells = null)
    {
        foreach (var c in (cells ?? _invalid).ToList()) SetErrors(c, Array.Empty<string>());
        Table.Invalidate(InvalidationKind.Render);
    }

    internal void SetErrors(Cell cell, IReadOnlyList<string> errors)
    {
        cell.ValidationErrors = errors;
        if (errors.Count > 0) _invalid.Add(cell);
        else _invalid.Remove(cell);
    }

    /// <summary>The validator name in a spec such as "min:5".</summary>
    internal static string ValidatorType(string spec) => Parse(spec).Type;

    private static (string Type, object? Param) Parse(string spec)
    {
        var i = spec.IndexOf(':');
        return i < 0 ? (spec, null) : (spec.Substring(0, i), spec.Substring(i + 1));
    }
}
