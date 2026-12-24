namespace Gridulator;

/// <summary>What needs refreshing after a table change.</summary>
[Flags]
internal enum InvalidationKind
{
    /// <summary>Nothing.</summary>
    None = 0,

    /// <summary>Repaint only (values, selection, focus).</summary>
    Render = 1,

    /// <summary>Display rows changed (filter, sort, group, page, add/delete).</summary>
    Rows = 2,

    /// <summary>Column set, order, visibility or widths changed.</summary>
    Layout = 4,

    /// <summary>Column widths must be recalculated by the layout mode.</summary>
    ColumnLayout = 8,
}

/// <summary>Arguments for <see cref="GridTable.Invalidated"/>.</summary>
internal sealed class InvalidatedEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public InvalidatedEventArgs(InvalidationKind kind) => Kind = kind;

    /// <summary>What changed.</summary>
    public InvalidationKind Kind { get; }
}

/// <summary>Arguments carrying a row.</summary>
public sealed class RowEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public RowEventArgs(Row row) => Row = row;

    /// <summary>The row.</summary>
    public Row Row { get; }
}

/// <summary>Arguments carrying a column.</summary>
public sealed class ColumnEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public ColumnEventArgs(Column column) => Column = column;

    /// <summary>The column.</summary>
    public Column Column { get; }
}

/// <summary>Arguments that refer to a cell.</summary>
public sealed class CellEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public CellEventArgs(Cell cell) => Cell = cell;

    /// <summary>The cell.</summary>
    public Cell Cell { get; }
}

/// <summary>Arguments for a cell value change.</summary>
public sealed class CellValueChangedEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public CellValueChangedEventArgs(Cell cell, object? oldValue, object? newValue, CellChangeSource source)
    {
        Cell = cell;
        OldValue = oldValue;
        NewValue = newValue;
        Source = source;
    }

    /// <summary>The cell.</summary>
    public Cell Cell { get; }

    /// <summary>The previous value.</summary>
    public object? OldValue { get; }

    /// <summary>The new value.</summary>
    public object? NewValue { get; }

    /// <summary>What caused the change.</summary>
    public CellChangeSource Source { get; }
}

/// <summary>Arguments for <see cref="GridTable.DataSorted"/>.</summary>
public sealed class DataSortedEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public DataSortedEventArgs(IReadOnlyList<SortSpec> sorters, IReadOnlyList<Row> rows)
    {
        Sorters = sorters;
        Rows = rows;
    }

    /// <summary>Active sorters (last = primary).</summary>
    public IReadOnlyList<SortSpec> Sorters { get; }

    /// <summary>Rows in sorted order.</summary>
    public IReadOnlyList<Row> Rows { get; }
}

/// <summary>Arguments for <see cref="GridTable.DataFiltered"/>.</summary>
public sealed class DataFilteredEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public DataFilteredEventArgs(IReadOnlyList<FilterSpec> filters, IReadOnlyList<Row> rows)
    {
        Filters = filters;
        Rows = rows;
    }

    /// <summary>Active filters including header filters.</summary>
    public IReadOnlyList<FilterSpec> Filters { get; }

    /// <summary>Rows that passed.</summary>
    public IReadOnlyList<Row> Rows { get; }
}

/// <summary>Arguments for <see cref="GridTable.RowSelectionChanged"/>.</summary>
public sealed class RowSelectionChangedEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public RowSelectionChangedEventArgs(IReadOnlyList<Row> selected, IReadOnlyList<Row> added, IReadOnlyList<Row> removed)
    {
        Selected = selected;
        Added = added;
        Removed = removed;
    }

    /// <summary>All selected rows.</summary>
    public IReadOnlyList<Row> Selected { get; }

    /// <summary>Rows newly selected.</summary>
    public IReadOnlyList<Row> Added { get; }

    /// <summary>Rows newly deselected.</summary>
    public IReadOnlyList<Row> Removed { get; }
}

/// <summary>Arguments for <see cref="GridTable.ValidationFailed"/>.</summary>
public sealed class ValidationFailedEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public ValidationFailedEventArgs(Cell cell, object? value, IReadOnlyList<string> errors)
    {
        Cell = cell;
        Value = value;
        Errors = errors;
    }

    /// <summary>The cell.</summary>
    public Cell Cell { get; }

    /// <summary>The rejected value.</summary>
    public object? Value { get; }

    /// <summary>Names of failed validators.</summary>
    public IReadOnlyList<string> Errors { get; }
}

/// <summary>Arguments for group expand/collapse.</summary>
public sealed class GroupEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public GroupEventArgs(GroupRow group) => Group = group;

    /// <summary>The group.</summary>
    public GroupRow Group { get; }
}
