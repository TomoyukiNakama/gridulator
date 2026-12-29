// Ported from Tabulator (MIT) src/js/modules/MoveRows/MoveRows.js, with RowManager.moveRow and GroupRows.rowMoving.
namespace Gridulator.Modules;

/// <summary>Reordering rows by dragging them (Tabulator "moveRow" module). The dragging is in GridController.</summary>
internal sealed class MoveRowsModule : GridModule
{
    internal MoveRowsModule(GridTable table)
        : base(table)
    {
    }

    /// <inheritdoc />
    public override string Name => "moveRow";

    /// <summary>Rows can be dragged (<see cref="TableOptions.MovableRows"/>).</summary>
    public bool IsEnabled => Table.Options.MovableRows;

    /// <summary>A visible column has <see cref="ColumnDefinition.RowHandle"/>: rows are dragged by its cells only.</summary>
    public bool HasHandle => Table.Columns.VisibleLeaves.Any(c => c.Definition.RowHandle);

    /// <summary>
    /// The row can be dragged: a data row of the table. Differs from Tabulator: child rows of a data tree and frozen rows
    /// cannot be dragged (upstream starts the drag, and the row goes back or out of place on the next redraw).
    /// </summary>
    public bool CanMove(Row row) =>
        IsEnabled && !row.IsDeleted && row.TreeParent is null && !row.IsFrozen && Table.RowManager.Rows.Contains(row);

    /// <summary>
    /// Where a drop over <paramref name="target"/> puts the row: next to which data row, and in which group.
    /// Null when the drop does not move it.
    /// </summary>
    public (Row To, bool After)? ResolveTarget(Row moving, DisplayRow target, bool after)
    {
        switch (target)
        {
            case Row row when row != moving && row.TreeParent is null && !row.IsFrozen:
                return (row, after);

            case GroupRow group:
                // Differs from Tabulator: upstream appends a row dropped on the lower half of a group header to the end of
                // the group; Gridulator puts it first in the group, where the drop indicator is drawn. The upper half puts
                // it after the row above (the end of the group above).
                if (!after)
                {
                    var rows = Table.RowManager.DisplayRows;
                    var index = IndexOf(rows, group);
                    var above = index > 0 ? rows[index - 1] : null;
                    switch (above)
                    {
                        case Row r when r != moving && r.TreeParent is null:
                            return (r, true);
                        case GroupRow g when !IsAncestor(g, group) && LastRow(g, moving) is { } last:
                            return (last, true);
                    }
                }

                return FirstRow(group, moving) is { } first ? (first, false) : null;

            default:
                return null;
        }
    }

    private static int IndexOf(IReadOnlyList<Row> rows, Row row)
    {
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i] == row) return i;
        }

        return -1;
    }

    /// <summary>
    /// Moves a row as the user dropped it (upstream RowManager.moveRow): changes its group values when it goes into
    /// another group, records one history action and raises <see cref="GridTable.RowMoved"/>.
    /// </summary>
    public void MoveByUser(Row from, Row to, bool after)
    {
        // Upstream rowMoved records getPosition(): the position among the active (filtered and sorted) rows.
        var rows = Table.RowManager.ActiveRows;
        var fromIndex = IndexOf(rows, from);
        var edits = Table.History.CaptureEdits(() => ConformToGroup(from, to));
        Table.RowManager.MoveRow(from, to, after);
        var toIndex = IndexOf(Table.RowManager.ActiveRows, from);

        // Differs from Tabulator: a drop that leaves the row where it was records no history action.
        if (fromIndex != toIndex || edits is not null) Table.History.RecordRowMove(from, fromIndex, toIndex, edits);
        Table.RaiseRowMoved(from);
    }

    /// <summary>Moves a row from code (upstream row.move / table.moveRow): no history and no event.</summary>
    public void Move(Row from, Row to, bool after)
    {
        Table.History.CaptureEdits(() => ConformToGroup(from, to));
        Table.RowManager.MoveRow(from, to, after);
    }

    // Upstream Group.insertRow / conformRowData: a row moved into another group takes the group's values of the grouped
    // fields (groups made by a function cannot be conformed and are left alone).
    private void ConformToGroup(Row from, Row to)
    {
        if (!Table.Groups.IsEnabled || to.Group is not { } group || group == from.Group) return;
        var changes = new Dictionary<string, object?>(StringComparer.Ordinal);
        for (var g = group; g is not null; g = g.Parent)
        {
            if (g.Field is { } field && !changes.ContainsKey(field)) changes[field] = g.Key;
        }

        if (changes.Count > 0) Table.UpdateRowInternal(from, changes, skipConversionErrors: true);
    }

    private static int IndexOf(IReadOnlyList<DisplayRow> rows, DisplayRow row)
    {
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i] == row) return i;
        }

        return -1;
    }

    private static bool IsAncestor(GroupRow candidate, GroupRow group)
    {
        for (var g = group.Parent; g is not null; g = g.Parent)
        {
            if (g == candidate) return true;
        }

        return false;
    }

    private static Row? FirstRow(GroupRow group, Row moving) => group.AllRows.FirstOrDefault(r => r != moving);

    private static Row? LastRow(GroupRow group, Row moving) => group.AllRows.LastOrDefault(r => r != moving);
}
