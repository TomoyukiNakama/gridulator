// Ported from Tabulator (MIT) src/js/modules/Filter/Filter.js
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>Filtering (Tabulator "filter" module). Data pipeline priority 10.</summary>
public sealed class FilterModule : GridModule
{
    private readonly List<FilterSpec> _filters = new();
    private readonly Dictionary<Column, Func<object, bool>> _headerFilters = new();

    internal FilterModule(GridTable table)
        : base(table)
    {
        Table.RowManager.RegisterDataPipelineHandler(FilterRows, 10);
    }

    /// <inheritdoc />
    public override string Name => "filter";

    /// <summary>Registry of named filters; add entries to make them available to all tables.</summary>
    public static Dictionary<string, FilterFunc> Filters { get; } = BuiltInFilters.Create();

    /// <inheritdoc />
    internal override void Initialize()
    {
        // Upstream setFilter (initialFilter) warns about an unknown filter type and skips that filter. Option values
        // follow upstream; the SetFilter/AddFilter methods throw instead (see Validate).
        if (Table.Options.InitialFilter is { } initial)
        {
            foreach (var f in initial)
            {
                if (WithoutUnknownTypes(f) is { } valid) _filters.Add(valid);
            }
        }
        if (Table.Options.InitialHeaderFilter is { } headers)
        {
            foreach (var kv in headers)
            {
                var col = Table.Columns.FindColumn(kv.Key);
                if (col is not null) ApplyHeaderFilter(col, kv.Value);
            }
        }
    }

    /// <inheritdoc />
    internal override void OnColumnsChanged()
    {
        foreach (var c in _headerFilters.Keys.Where(c => !Table.Columns.Leaves.Contains(c)).ToList()) _headerFilters.Remove(c);
    }

    /// <summary>Replaces all filters with one (Tabulator <c>setFilter(field, type, value)</c>).</summary>
    public void SetFilter(string field, string type, object? value) => SetFilter(field, type, value, null);

    /// <summary>Replaces all filters with one (Tabulator <c>setFilter(field, type, value, params)</c>).</summary>
    public void SetFilter(string field, string type, object? value, ParamBag? parameters) =>
        SetFilter(new[] { new FilterSpec(field, type, value, parameters) });

    /// <summary>Replaces all filters (Tabulator <c>setFilter(array)</c>). Entries are ANDed.</summary>
    public void SetFilter(IEnumerable<FilterSpec> filters)
    {
        if (filters is null) throw new ArgumentNullException(nameof(filters));
        // Validate every entry before touching the current filters, so an invalid type leaves the table unchanged.
        var list = ValidateAll(filters);
        _filters.Clear();
        _filters.AddRange(list);
        Refresh();
    }

    /// <summary>Replaces all filters with a custom function.</summary>
    public void SetFilter(RowFilterFunc function) => SetFilter(function, null);

    /// <summary>Replaces all filters with a custom function that receives <paramref name="parameters"/>.</summary>
    public void SetFilter(RowFilterFunc function, ParamBag? parameters) =>
        SetFilter(new[] { FilterSpec.FromFunction(function, parameters) });

    /// <summary>Adds a filter (Tabulator <c>addFilter</c>).</summary>
    public void AddFilter(string field, string type, object? value, ParamBag? parameters = null) =>
        AddFilter(new FilterSpec(field, type, value, parameters));

    /// <summary>Adds a filter.</summary>
    public void AddFilter(FilterSpec filter)
    {
        if (filter is null) throw new ArgumentNullException(nameof(filter));
        Validate(filter);
        _filters.Add(filter);
        Refresh();
    }

    private static List<FilterSpec> ValidateAll(IEnumerable<FilterSpec> filters)
    {
        var list = filters.ToList();
        foreach (var f in list) Validate(f);
        return list;
    }

    private static void Validate(FilterSpec f)
    {
        if (f.AnyOf is not null)
        {
            foreach (var c in f.AnyOf) Validate(c);
            return;
        }

        if (f.Function is null && (f.Type is null || !Filters.ContainsKey(f.Type)))
            throw new ArgumentException($"No such filter type: '{f.Type}'.", nameof(f));
        WarnIfInValueIsNotList(f, "SetFilter");
    }

    // Upstream filters "in": console.warn("Filter Error - filter value is not an array") and no row passes. Warned
    // once, when the filter is set (upstream warns for each row).
    private static void WarnIfInValueIsNotList(FilterSpec f, string source)
    {
        if (f.Function is null && f.Type == "in" && (f.Value is not System.Collections.IEnumerable || f.Value is string))
        {
            GridWarnings.Warn($"The value of an \"in\" filter is not a list ({source}, field '{f.Field}'): no row passes. Give an array or a list, such as new[] {{ \"a\", \"b\" }}.");
        }
    }

    /// <summary>
    /// The filter without the parts whose type is unknown (each is warned about), or null if nothing is left
    /// (upstream <c>findFilter</c> / <c>findSubFilters</c>).
    /// </summary>
    private static FilterSpec? WithoutUnknownTypes(FilterSpec? f)
    {
        if (f is null) return null;
        if (f.AnyOf is { } anyOf)
        {
            var valid = anyOf.Select(WithoutUnknownTypes).Where(x => x is not null).Cast<FilterSpec>().ToList();
            if (valid.Count == anyOf.Count) return f;
            return valid.Count == 0 ? null : FilterSpec.Or(valid.ToArray());
        }

        if (f.Function is not null || (f.Type is not null && Filters.ContainsKey(f.Type)))
        {
            WarnIfInValueIsNotList(f, "InitialFilter");
            return f;
        }

        GridWarnings.Warn($"No such filter type found: '{f.Type}' (InitialFilter, field '{f.Field}'). The filter is ignored.");
        return null;
    }

    /// <summary>Removes matching field filters (Tabulator <c>removeFilter</c>).</summary>
    public void RemoveFilter(string field, string type, object? value)
    {
        _filters.RemoveAll(f => f.Field == field && f.Type == type && JsValue.LooseEquals(f.Value, value));
        Refresh();
    }

    /// <summary>Removes all filters (Tabulator <c>clearFilter</c>), optionally including header filters.</summary>
    public void ClearFilter(bool includeHeaderFilters = false)
    {
        _filters.Clear();
        if (includeHeaderFilters) ClearHeaderFiltersInternal();
        Refresh();
    }

    /// <summary>Clears all header filters (Tabulator <c>clearHeaderFilter</c>).</summary>
    public void ClearHeaderFilter()
    {
        ClearHeaderFiltersInternal();
        Refresh();
    }

    private void ClearHeaderFiltersInternal()
    {
        _headerFilters.Clear();
        foreach (var c in Table.Columns.Leaves) c.HeaderFilterValue = null;
    }

    /// <summary>Current filters (Tabulator <c>getFilters</c>).</summary>
    public IReadOnlyList<FilterSpec> GetFilters(bool includeHeaderFilters = false)
    {
        var list = new List<FilterSpec>(_filters);
        if (includeHeaderFilters) list.AddRange(GetHeaderFilters());
        return list;
    }

    /// <summary>Active header filters as field filters (Tabulator <c>getHeaderFilters</c>).</summary>
    public IReadOnlyList<FilterSpec> GetHeaderFilters() =>
        _headerFilters.Keys.Where(c => c.Field is not null)
            .Select(c => new FilterSpec(c.Field!, HeaderFilterType(c), c.HeaderFilterValue))
            .ToList();

    /// <summary>Reapplies filters (Tabulator <c>refreshFilter</c>).</summary>
    public void Refresh() => Table.RowManager.RefreshActiveData(FilterRows);

    /// <summary>Sets a header filter value (Tabulator <c>setHeaderFilterValue</c>).</summary>
    public void SetHeaderFilterValue(Column column, object? value)
    {
        if (column is null) throw new ArgumentNullException(nameof(column));
        ApplyHeaderFilter(column, value);
        Refresh();
    }

    /// <summary>Gets a header filter value (Tabulator <c>getHeaderFilterValue</c>).</summary>
    public object? GetHeaderFilterValue(Column column) => column?.HeaderFilterValue;

    /// <summary>True if the column has a header filter editor.</summary>
    /// <remarks>An unknown editor name gives no header filter (upstream warns and builds none).</remarks>
    public static bool HasHeaderFilter(Column column) =>
        column is not null && EditorRequest.IsKnownEditor(column.Definition.HeaderFilter) && column.Field is not null;

    /// <summary>Kind of platform control for a column's header filter.</summary>
    internal static EditorKind HeaderFilterKind(Column column) =>
        column is null ? EditorKind.Text : EditorRequest.KindOf(column.Definition.HeaderFilter);

    /// <summary>
    /// Choices for list / tickCross header filters. Lists use <c>headerFilterParams.values</c>, else the column's distinct values.
    /// The first entry is always "no filter" (null).
    /// </summary>
    internal static IReadOnlyList<KeyValuePair<object?, string>> HeaderFilterListValues(Column column)
    {
        if (column is null) throw new ArgumentNullException(nameof(column));
        var list = new List<KeyValuePair<object?, string>> { new(null, string.Empty) };
        if (HeaderFilterKind(column) == EditorKind.Toggle)
        {
            list.Add(new KeyValuePair<object?, string>(true, "\u2714"));
            list.Add(new KeyValuePair<object?, string>(false, "\u2718"));
            return list;
        }

        list.AddRange(EditorRequest.GetListValues(column.Definition.HeaderFilterParams, column, lookupByDefault: true));
        return list;
    }

    /// <summary>
    /// Text drawn in a closed header filter box. tickCross filters show the same ✔ / ✘ as their list (upstream shows
    /// a checkbox), not the text "true" / "false"; other kinds show the value.
    /// </summary>
    internal static string HeaderFilterDisplayText(Column column)
    {
        var value = column.HeaderFilterValue;
        if (value is null) return string.Empty;
        if (HeaderFilterKind(column) == EditorKind.Toggle && value is bool b) return b ? "\u2714" : "\u2718";
        return JsValue.ToDisplayString(value);
    }

    private string HeaderFilterType(Column column)
    {
        var def = column.Definition;
        // An unknown name is warned about when the column is created and the default type is used (upstream).
        if (def.HeaderFilterFunc is { } name && Filters.ContainsKey(name)) return name;
        // Text inputs filter partially ("like"), every other editor matches exactly ("=").
        return def.HeaderFilter is "input" or "textarea" ? "like" : "=";
    }

    private void ApplyHeaderFilter(Column column, object? value)
    {
        var def = column.Definition;
        var isTick = def.HeaderFilter == "tickCross" || (def.Formatter == "tickCross" && def.HeaderFilter is not null);
        Func<object?, bool> empty = def.HeaderFilterEmptyCheck
            ?? (isTick
                ? v => v is not bool
                : v => !JsValue.IsTruthy(v) && !(JsValue.IsNumber(v) && JsValue.ToNumber(v) == 0));

        column.HeaderFilterValue = value;
        if (empty(value))
        {
            _headerFilters.Remove(column);
            return;
        }

        FilterFunc func;
        if (def.HeaderFilterFunction is { } custom) func = custom;
        else
        {
            var type = HeaderFilterType(column);
            if (!Filters.TryGetValue(type, out func!)) throw new InvalidOperationException($"No such filter type: '{type}'.");
        }

        var p = def.HeaderFilterFuncParams ?? new ParamBag();
        _headerFilters[column] = data => func(value, column.GetFieldValue(data), data, p);
    }

    /// <summary>Rows matching a filter without applying it (Tabulator <c>searchRows</c>).</summary>
    public IReadOnlyList<Row> SearchRows(string field, string type, object? value) =>
        SearchRows(new[] { new FilterSpec(field, type, value) });

    /// <summary>Rows matching all given filters without applying them.</summary>
    public IReadOnlyList<Row> SearchRows(IEnumerable<FilterSpec> filters)
    {
        var list = filters.ToList();
        foreach (var f in list) Validate(f);
        return Table.RowManager.Rows.Where(r => list.All(f => Matches(f, r.Data))).ToList();
    }

    /// <summary>Data of rows matching a filter (Tabulator <c>searchData</c>).</summary>
    public IReadOnlyList<object> SearchData(string field, string type, object? value) =>
        SearchRows(field, type, value).Select(r => r.Data).ToList();

    private List<Row>? FilterRows(List<Row> rows)
    {
        List<Row> active;
        if (_filters.Count > 0 || _headerFilters.Count > 0)
        {
            active = rows.Where(FilterRow).ToList();
        }
        else
        {
            active = rows;
        }

        if (Table.HasDataFilteredSubscribers) Table.RaiseDataFiltered(new DataFilteredEventArgs(GetFilters(true), active));
        return active;
    }

    /// <summary>Applies the current filters to rows outside the pipeline (data tree children). No events.</summary>
    internal List<Row> FilterList(IEnumerable<Row> rows) =>
        _filters.Count > 0 || _headerFilters.Count > 0 ? rows.Where(FilterRow).ToList() : rows.ToList();

    private bool FilterRow(Row row)
    {
        var data = row.Data;
        foreach (var f in _filters)
        {
            if (!Matches(f, data)) return false;
        }

        foreach (var hf in _headerFilters.Values)
        {
            if (!hf(data)) return false;
        }

        return true;
    }

    private bool Matches(FilterSpec filter, object data)
    {
        if (filter.AnyOf is not null) return filter.AnyOf.Any(f => Matches(f, data));
        if (filter.Function is not null) return filter.Function(data, filter.Params);
        var column = Table.Columns.FindColumn(filter.Field!);
        var rowValue = column is not null
            ? column.GetFieldValue(data)
            : new FieldAccessor(filter.Field!, Table.Options.NestedFieldSeparator).GetValue(data);
        return Filters[filter.Type!](filter.Value, rowValue, data, filter.Params);
    }
}
