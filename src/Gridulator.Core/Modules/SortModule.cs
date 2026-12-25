// Ported from Tabulator (MIT) src/js/modules/Sort/Sort.js
using System.Text.RegularExpressions;
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>Sorting (Tabulator "sort" module). Data pipeline priority 20.</summary>
public sealed class SortModule : GridModule
{
    private static readonly Regex AlphanumGuess = new("((^[0-9]+[a-z]+)|(^[a-z]+[0-9]+))+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private readonly Dictionary<Column, SorterFunc> _resolved = new();
    private List<(Column Column, SortDirection Dir)> _sortList = new();

    internal SortModule(GridTable table)
        : base(table)
    {
        Table.RowManager.RegisterDataPipelineHandler(SortRows, 20);
    }

    /// <inheritdoc />
    public override string Name => "sort";

    /// <summary>Registry of named sorters; add entries to make them available to all tables.</summary>
    public static Dictionary<string, SorterFunc> Sorters { get; } = new(StringComparer.Ordinal)
    {
        ["number"] = BuiltInSorters.Number,
        ["string"] = BuiltInSorters.String,
        ["alphanum"] = BuiltInSorters.Alphanum,
        ["boolean"] = BuiltInSorters.Boolean,
        ["exists"] = BuiltInSorters.Exists,
        ["date"] = BuiltInSorters.Date,
        ["time"] = BuiltInSorters.Time,
        ["datetime"] = BuiltInSorters.DateTime,
        ["array"] = BuiltInSorters.Array,
    };

    /// <inheritdoc />
    internal override void Initialize()
    {
        if (Table.Options.InitialSort is { Count: > 0 } initial) SetSortList(initial);
    }

    /// <inheritdoc />
    internal override void OnColumnsChanged()
    {
        _resolved.Clear();
        _sortList = _sortList.Where(s => Table.Columns.Leaves.Contains(s.Column)).ToList();
    }

    /// <summary>Current sorters (Tabulator <c>getSorters</c>); the last entry is the primary sort.</summary>
    public IReadOnlyList<SortSpec> GetSorters() =>
        _sortList.Where(s => s.Column.Field is not null).Select(s => new SortSpec(s.Column.Field!, s.Dir)).ToList();

    /// <summary>Sorts by one column (Tabulator <c>setSort(field, dir)</c>).</summary>
    public void SetSort(string field, SortDirection dir) => SetSort(new[] { new SortSpec(field, dir) });

    /// <summary>Sorts by several columns; as upstream the last entry has the highest priority.</summary>
    public void SetSort(IEnumerable<SortSpec> sorters)
    {
        SetSortList(sorters);
        Refresh();
    }

    /// <summary>Removes all sorting (Tabulator <c>clearSort</c>).</summary>
    public void ClearSort()
    {
        _sortList.Clear();
        Refresh();
    }

    /// <summary>
    /// Applies a header click: cycles the column's direction, adding to the existing sort
    /// when <paramref name="multi"/> (Shift/Ctrl) and <see cref="TableOptions.ColumnHeaderSortMulti"/> are set.
    /// </summary>
    internal void HeaderClick(Column column, bool multi)
    {
        if (column is null) throw new ArgumentNullException(nameof(column));
        if (!column.IsSortable) return;
        var def = column.Definition;
        var current = column.SortDirection;
        SortDirection dir;
        if (def.HeaderSortTristate)
        {
            if (current == SortDirection.None) dir = def.HeaderSortStartingDir;
            else if (current == def.HeaderSortStartingDir) dir = current == SortDirection.Asc ? SortDirection.Desc : SortDirection.Asc;
            else dir = SortDirection.None;
        }
        else
        {
            dir = current switch
            {
                SortDirection.Asc => SortDirection.Desc,
                SortDirection.Desc => SortDirection.Asc,
                _ => def.HeaderSortStartingDir,
            };
        }

        if (Table.Options.ColumnHeaderSortMulti && multi)
        {
            var list = _sortList.ToList();
            var match = list.FindIndex(s => s.Column == column);
            if (match > -1)
            {
                list.RemoveAt(match);
                if (dir != SortDirection.None) list.Add((column, dir));
            }
            else if (dir != SortDirection.None)
            {
                list.Add((column, dir));
            }

            _sortList = list;
        }
        else if (dir == SortDirection.None)
        {
            _sortList.Clear();
        }
        else
        {
            _sortList = new List<(Column, SortDirection)> { (column, dir) };
        }

        Refresh();
    }

    private void SetSortList(IEnumerable<SortSpec> sorters)
    {
        var list = new List<(Column, SortDirection)>();
        foreach (var s in sorters)
        {
            var column = Table.Columns.FindColumn(s.Field);
            if (column is not null && s.Dir != SortDirection.None) list.Add((column, s.Dir));
        }

        _sortList = list;
    }

    private void Refresh() => Table.RowManager.RefreshActiveData(SortRows);

    private List<Row>? SortRows(List<Row> rows)
    {
        foreach (var c in Table.Columns.Leaves) c.SortDirection = SortDirection.None;
        foreach (var (column, dir) in CurrentList()) column.SortDirection = dir;
        rows = SortList(rows);
        if (Table.HasDataSortedSubscribers) Table.RaiseDataSorted(new DataSortedEventArgs(GetSorters(), rows));
        return rows;
    }

    private List<(Column Column, SortDirection Dir)> CurrentList() =>
        Table.Options.SortOrderReverse ? Enumerable.Reverse(_sortList).ToList() : _sortList;

    /// <summary>Sorts rows with the current sorters (also used for data tree children). Stable; no events.</summary>
    internal List<Row> SortList(List<Row> rows)
    {
        var actual = new List<(Column Column, SortDirection Dir, SorterFunc Sorter, ParamBag Params)>();
        foreach (var (column, dir) in CurrentList())
        {
            actual.Add((column, dir, ResolveSorter(column, rows), column.Definition.SorterParams ?? new ParamBag()));
        }

        if (actual.Count == 0) return rows;

        // Read every row's sort values once instead of on every comparison (n log n accessor calls otherwise).
        var values = new object?[actual.Count][];
        for (var k = 0; k < actual.Count; k++)
        {
            var column = actual[k].Column;
            var columnValues = new object?[rows.Count];
            for (var i = 0; i < rows.Count; i++)
            {
                var data = rows[i].Data;
                columnValues[i] = column.Accessor!.HasValue(data) ? column.GetFieldValue(data) : string.Empty;
            }

            values[k] = columnValues;
        }

        // JavaScript Array.prototype.sort is stable; keep that by falling back to the original index.
        var order = new int[rows.Count];
        for (var i = 0; i < order.Length; i++) order[i] = i;
        Array.Sort(order, (x, y) =>
        {
            if (x == y) return 0;
            for (var k = actual.Count - 1; k >= 0; k--)
            {
                var s = actual[k];
                var asc = s.Dir == SortDirection.Asc;
                var i1 = asc ? x : y;
                var i2 = asc ? y : x;
                var result = s.Sorter(values[k][i1], values[k][i2], rows[i1], rows[i2], s.Column, s.Dir, s.Params);
                if (result != 0) return result;
            }

            return x.CompareTo(y);
        });
        var sorted = new List<Row>(rows.Count);
        foreach (var i in order) sorted.Add(rows[i]);
        return sorted;
    }

    private SorterFunc ResolveSorter(Column column, List<Row> rows)
    {
        if (column.Definition.SorterFunction is { } custom) return custom;
        if (_resolved.TryGetValue(column, out var cached)) return cached;
        // Upstream initializeColumn: an unknown sorter name is warned about (GridWarnings, when the column is created)
        // and left unset, so sortList guesses one from the data (findSorter).
        if (column.Definition.Sorter is not { } name || !Sorters.TryGetValue(name, out var sorter))
        {
            sorter = Sorters[GuessSorter(column, Table.RowManager.ActiveRows.Count > 0 ? Table.RowManager.ActiveRows[0] : rows.FirstOrDefault())];
        }

        _resolved[column] = sorter;
        return sorter;
    }

    /// <summary>
    /// Tabulator <c>findSorter</c>: guesses from the first active row's value.
    /// Gridulator addition: DateTime/DateTimeOffset values get "datetime" and TimeSpan values get "number"
    /// (JS has no typed date values in row data, so upstream never guesses these).
    /// </summary>
    internal static string GuessSorter(Column column, Row? row)
    {
        if (row is null || column.Accessor is null) return "string";
        if (!column.Accessor.HasValue(row.Data)) return "string";
        var value = column.GetFieldValue(row.Data);
        if (value is bool) return "boolean";
        if (value is DateTime or DateTimeOffset) return "datetime";
        if (value is TimeSpan) return "number";
        if (!(value is string s && s.Length == 0) && !double.IsNaN(JsValue.ToNumber(value))) return "number";
        if (value is string str && AlphanumGuess.IsMatch(str)) return "alphanum";
        return "string";
    }
}
