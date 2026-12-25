// Ported from Tabulator (MIT) src/js/modules/FrozenRows/FrozenRows.js
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>
/// Frozen rows (Tabulator "frozenRows" module): rows pinned to the top of the table, below the column headers and the
/// top calculation row. They do not scroll vertically, but scroll horizontally with the columns.
/// </summary>
/// <remarks>
/// As upstream, a display pipeline handler (priority 10: before grouping and paging) removes frozen rows from the
/// display rows. Filtering and sorting run before it, so a frozen row stays frozen (and visible) even when a filter
/// would hide it, and the frozen rows keep the order in which they were frozen. Column calculations still include
/// them, because they use the filtered rows, not the display rows.
/// </remarks>
public sealed class FrozenRowsModule : GridModule
{
    private readonly List<Row> _rows = new();

    internal FrozenRowsModule(GridTable table) : base(table) { }

    /// <inheritdoc />
    public override string Name => "frozenRows";

    /// <summary>The frozen rows, top to bottom (in the order they were frozen).</summary>
    public IReadOnlyList<Row> Rows => _rows;

    /// <summary>True when at least one row is frozen (Tabulator module <c>isFrozen</c>).</summary>
    public bool HasFrozenRows => _rows.Count > 0;

    /// <inheritdoc />
    internal override void Initialize()
    {
        Table.RowManager.RegisterDisplayPipelineHandler(GetRows, 10);
    }

    private bool HasOption =>
        Table.Options.FrozenRows > 0 || Table.Options.FrozenRowsValues is not null || Table.Options.FrozenRowsFunction is not null;

    /// <summary>
    /// The data rows in the order the keyboard walks them: the frozen rows first, then the display data rows
    /// (Gridulator-specific; upstream frozen rows are not part of any row order used for navigation or ranges).
    /// Used by keyboard navigation, the "range" paste action and Shift+click ranges.
    /// </summary>
    internal List<Row> RowsInNavigationOrder() =>
        _rows.Concat(Table.RowManager.DisplayRows.OfType<Row>()).ToList();

    /// <summary>True if the row is frozen (Tabulator <c>row.isFrozen()</c>).</summary>
    internal bool IsRowFrozen(Row row) => _rows.Contains(row);

    // Upstream getRows: filter frozen rows out of the display data.
    private List<DisplayRow>? GetRows(List<DisplayRow> rows)
    {
        if (_rows.Count == 0) return null;
        var frozen = new HashSet<Row>(_rows);
        return rows.Where(r => r is not Row row || !frozen.Contains(row)).ToList();
    }

    /// <summary>Upstream <c>initializeRows</c> ("data-processed"): applies the options to every row after a data load.</summary>
    internal void InitializeRows()
    {
        if (!HasOption) return;
        foreach (var row in Table.RowManager.Rows.ToList()) InitializeRow(row);
    }

    /// <summary>Upstream <c>initializeRow</c>: freezes the row if the options select it.</summary>
    /// <remarks>
    /// Called for each row after a data load and for each added row ("row-added", before the pipelines run, so an added
    /// row has no position yet and <see cref="TableOptions.FrozenRows"/> never freezes it, as upstream).
    /// </remarks>
    internal void InitializeRow(Row row)
    {
        if (!HasOption || row.IsDeleted || IsRowFrozen(row)) return;
        var options = Table.Options;

        // Upstream accepts one of a number, a function or an array; here each option that is set is checked.
        var freeze = false;
        if (options.FrozenRows > 0)
        {
            // Upstream: row.getPosition() && (row.getPosition() + this.rows.length) <= frozenRows. Position is the
            // 1-based place among the displayed data rows, which no longer include the rows frozen before.
            freeze = row.Position > 0 && row.Position + _rows.Count <= options.FrozenRows;
        }

        if (!freeze && options.FrozenRowsFunction is { } function) freeze = function(row);

        if (!freeze && options.FrozenRowsValues is { } values)
        {
            // Upstream: frozenRows.includes(row.data[frozenRowsField]) (strict equality, no nested fields).
            var value = new FieldAccessor(options.FrozenRowsField, null).GetValue(row.Data);
            freeze = values.Any(v => StrictEquals(v, value));
        }

        if (freeze) Freeze(row);
    }

    // JavaScript Array.includes (SameValueZero): no type conversion, but every numeric type counts as a number.
    private static bool StrictEquals(object? a, object? b)
    {
        if (a is null || b is null) return a is null && b is null;
        if (JsValue.IsNumber(a) && JsValue.IsNumber(b)) return JsValue.ToNumber(a) == JsValue.ToNumber(b);
        return a.Equals(b);
    }

    /// <summary>Freezes a row (Tabulator <c>row.freeze()</c>). Does nothing if it is already frozen or deleted.</summary>
    internal void Freeze(Row row)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));

        // Upstream logs "Freeze Error - Row is already frozen" and does nothing.
        if (row.IsDeleted || _rows.Contains(row)) return;
        _rows.Add(row);
        Table.RowManager.RefreshActiveData(PipelineStage.Display);
    }

    /// <summary>Unfreezes a row (Tabulator <c>row.unfreeze()</c>). Does nothing if it is not frozen.</summary>
    internal void Unfreeze(Row row)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));

        // Upstream logs "Freeze Error - Row is already unfrozen" and does nothing.
        if (!_rows.Remove(row)) return;
        Table.RowManager.RefreshActiveData(PipelineStage.Display);
    }

    /// <summary>Upstream <c>detachRow</c> ("row-deleting"): forgets a deleted row.</summary>
    internal void Detach(Row row) => _rows.Remove(row);

    /// <summary>Upstream: every row is wiped (and detached) when new data is loaded.</summary>
    internal void Clear() => _rows.Clear();
}
