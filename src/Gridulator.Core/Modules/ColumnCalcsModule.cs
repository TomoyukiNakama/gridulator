// Ported from Tabulator (MIT) src/js/modules/ColumnCalcs/ColumnCalcs.js and defaults/calculations.js
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>Column calculations (Tabulator "columnCalcs" module).</summary>
public sealed class ColumnCalcsModule : GridModule
{
    internal ColumnCalcsModule(GridTable table)
        : base(table)
    {
        Table.RowManager.DataRefreshed += (_, _) => RecalculateTable();
    }

    /// <inheritdoc />
    public override string Name => "columnCalcs";

    /// <summary>Registry of named calculations.</summary>
    public static Dictionary<string, CalcFunc> Calculations { get; } = new(StringComparer.Ordinal)
    {
        ["avg"] = Avg,
        ["max"] = Max,
        ["min"] = Min,
        ["sum"] = Sum,
        ["concat"] = (values, data, p) => values.Count == 0 ? 0 : string.Concat(values.Select(JsValue.ToJsString)),
        ["count"] = (values, data, p) => values.Count(v => v is not null && !(v is string s && s.Length == 0)),
        ["unique"] = (values, data, p) => values.Distinct().Count(),
    };

    /// <summary>True if any visible column has a top calculation.</summary>
    public bool HasTopCalcs => Table.Columns.Leaves.Any(c => c.Definition.TopCalc is not null || c.Definition.TopCalcFunction is not null);

    /// <summary>True if any visible column has a bottom calculation.</summary>
    public bool HasBottomCalcs => Table.Columns.Leaves.Any(c => c.Definition.BottomCalc is not null || c.Definition.BottomCalcFunction is not null);

    /// <summary>Table-level top calc row (fixed under the header), or null.</summary>
    public CalcRow? TopRow { get; private set; }

    /// <summary>Table-level bottom calc row (fixed above the footer), or null.</summary>
    public CalcRow? BottomRow { get; private set; }

    private bool TableCalcsEnabled => Table.Options.ColumnCalcs is ColumnCalcsMode.Both or ColumnCalcsMode.Table
        || (Table.Options.ColumnCalcs == ColumnCalcsMode.Group && !Table.Groups.IsEnabled);

    /// <summary>Recalculates table and group calc rows (Tabulator <c>recalc</c>).</summary>
    public void Recalculate()
    {
        RecalculateTable();
        foreach (var g in Table.Groups.AllGroups())
        {
            if (g.TopCalc is not null) Fill(g.TopCalc, g.Rows);
            if (g.BottomCalc is not null) Fill(g.BottomCalc, g.Rows);
        }

        Table.Invalidate(InvalidationKind.Render);
    }

    private void RecalculateTable()
    {
        var rows = Table.RowManager.ActiveRows;
        TopRow = TableCalcsEnabled && HasTopCalcs ? GenerateRow(true, rows, null) : null;
        BottomRow = TableCalcsEnabled && HasBottomCalcs ? GenerateRow(false, rows, null) : null;
    }

    internal CalcRow GenerateRow(bool top, IReadOnlyList<Row> rows, GroupRow? group)
    {
        var calc = new CalcRow(Table, top, group);
        Fill(calc, rows);
        return calc;
    }

    private static void Fill(CalcRow calc, IReadOnlyList<Row> rows)
    {
        calc.ValueMap.Clear();

        // Upstream generateRowData: the calc row's data holds each result at the column's field (setFieldValue).
        var rowData = new Dictionary<string, object?>(StringComparer.Ordinal);
        calc.DataRow.Data = rowData;
        // Upstream rowsToData with dataTreeChildColumnCalcs: each row is followed by its shown child rows.
        if (rows.Count > 0 && rows[0].Table is { Options: { DataTree: true, DataTreeChildColumnCalcs: true } } treeTable)
            rows = rows.SelectMany(r => new[] { r }.Concat(treeTable.DataTree.GetVisibleDescendants(r))).ToList();

        var data = rows.Select(r => r.Data).ToList();
        foreach (var column in rows.Count > 0 ? rows[0].Table.Columns.Leaves : Array.Empty<Column>())
        {
            var def = column.Definition;
            var func = calc.IsTop ? def.TopCalcFunction : def.BottomCalcFunction;
            var name = calc.IsTop ? def.TopCalc : def.BottomCalc;
            if (func is null && name is not null) Calculations.TryGetValue(name, out func);
            if (func is null || column.Accessor is null) continue;
            var values = rows.Select(r => column.GetFieldValue(r.Data)).ToList();
            var result = func(values, data, (calc.IsTop ? def.TopCalcParams : def.BottomCalcParams) ?? new ParamBag());
            calc.ValueMap[column] = result;
            column.Accessor.SetValue(rowData, result);
        }
    }

    private static object? PrecisionOrRaw(double value, ParamBag p, object? defaultPrecision)
    {
        var precision = p.ContainsKey("precision") ? p["precision"] : defaultPrecision;
        if (precision is null or false) return value;
        return JsValue.ToFixed(value, (int)JsValue.ToNumber(precision));
    }

    private static object? Avg(IReadOnlyList<object?> values, IReadOnlyList<object> data, ParamBag p)
    {
        double output = 0;
        var precision = p.ContainsKey("precision") ? p["precision"] : 2;
        if (values.Count > 0)
        {
            output = values.Select(JsValue.ToNumber).Sum() / values.Count;
            if (precision is not (null or false))
            {
                output = JsValue.ParseFloat(JsValue.ToFixed(output, (int)JsValue.ToNumber(precision)));
            }
        }

        // Upstream returns parseFloat(output).toString().
        return JsValue.FormatNumber(output);
    }

    private static object? Max(IReadOnlyList<object?> values, IReadOnlyList<object> data, ParamBag p)
    {
        double? output = null;
        foreach (var v in values)
        {
            var n = JsValue.ToNumber(v);
            if (output is null || n > output) output = n;
        }

        return output is null ? string.Empty : PrecisionOrRaw(output.Value, p, false);
    }

    private static object? Min(IReadOnlyList<object?> values, IReadOnlyList<object> data, ParamBag p)
    {
        double? output = null;
        foreach (var v in values)
        {
            var n = JsValue.ToNumber(v);
            if (output is null || n < output) output = n;
        }

        return output is null ? string.Empty : PrecisionOrRaw(output.Value, p, false);
    }

    private static object? Sum(IReadOnlyList<object?> values, IReadOnlyList<object> data, ParamBag p)
    {
        double output = 0;
        foreach (var v in values)
        {
            var n = JsValue.ToNumber(v);
            output += double.IsNaN(n) ? 0 : n;
        }

        return PrecisionOrRaw(output, p, false);
    }
}
