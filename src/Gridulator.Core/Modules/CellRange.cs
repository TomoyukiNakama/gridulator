// Ported from Tabulator (MIT) src/js/modules/SelectRange/Range.js and RangeComponent.js
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>
/// A rectangular range of cells selected with <see cref="TableOptions.SelectableRange"/> (Tabulator <c>Range</c> /
/// <c>RangeComponent</c>). Positions count the rows in keyboard order (frozen rows first, then the rows of the current
/// page, without group and calculation rows) and the visible columns from the left, both from 0.
/// </summary>
/// <remarks>
/// A range keeps its positions when the rows are sorted or filtered: it then covers the rows now at those positions,
/// as upstream does. Loading new data replaces the ranges with the default range.
/// </remarks>
public sealed class CellRange
{
    private readonly SelectRangeModule _owner;
    private readonly List<Cell> _modified = new();

    internal CellRange(SelectRangeModule owner) => _owner = owner;

    /// <summary>The row position where the range was started (the active cell's row).</summary>
    public int StartRow { get; private set; }

    /// <summary>The column position where the range was started (the active cell's column).</summary>
    public int StartColumn { get; private set; }

    /// <summary>The row position of the corner opposite the start (moved by Shift+click, Shift+arrow and dragging).</summary>
    public int EndRow { get; private set; }

    /// <summary>The column position of the corner opposite the start.</summary>
    public int EndColumn { get; private set; }

    /// <summary>The first row position covered (Tabulator <c>getTopEdge</c>).</summary>
    public int Top => Math.Min(StartRow, EndRow);

    /// <summary>The last row position covered (Tabulator <c>getBottomEdge</c>).</summary>
    public int Bottom => Math.Max(StartRow, EndRow);

    /// <summary>The first column position covered (Tabulator <c>getLeftEdge</c>).</summary>
    public int Left => Math.Min(StartColumn, EndColumn);

    /// <summary>The last column position covered (Tabulator <c>getRightEdge</c>).</summary>
    public int Right => Math.Max(StartColumn, EndColumn);

    /// <summary>The cell where the range was started; it is the active cell when this is the active range. Null when no cell is at that position.</summary>
    public Cell? StartCell => _owner.CellAt(StartRow, StartColumn);

    /// <summary>The cell at the corner opposite the start, or null.</summary>
    public Cell? EndCell => _owner.CellAt(EndRow, EndColumn);

    /// <summary>The top left cell (Tabulator <c>getBounds().start</c>), or null when the range covers no cell.</summary>
    public Cell? TopLeft => _owner.CellAt(Top, Left);

    /// <summary>The bottom right cell (Tabulator <c>getBounds().end</c>), or null when the range covers no cell.</summary>
    public Cell? BottomRight => GetCells() is { Count: > 0 } cells ? cells[cells.Count - 1] : null;

    /// <summary>True after the range was removed (by <see cref="Remove"/>, a new selection, or new data).</summary>
    public bool IsRemoved { get; private set; }

    internal bool IsInitialized { get; private set; }

    /// <summary>The rows covered, top to bottom (Tabulator <c>getRows</c>).</summary>
    public IReadOnlyList<Row> GetRows()
    {
        var rows = _owner.RangeRows();
        return Slice(rows, Top, Bottom);
    }

    /// <summary>The columns covered, left to right (Tabulator <c>getColumns</c>).</summary>
    public IReadOnlyList<Column> GetColumns() => Slice(_owner.RangeColumns(), Left, Right);

    /// <summary>The cells covered, row by row (Tabulator <c>getCells</c>).</summary>
    public IReadOnlyList<Cell> GetCells()
    {
        var columns = GetColumns();
        return GetRows().SelectMany(r => columns.Select(r.GetCell)).ToList();
    }

    /// <summary>The cells covered, one list per row (Tabulator <c>getStructuredCells</c>).</summary>
    public IReadOnlyList<IReadOnlyList<Cell>> GetStructuredCells()
    {
        var columns = GetColumns();
        return GetRows().Select(r => (IReadOnlyList<Cell>)columns.Select(r.GetCell).ToList()).ToList();
    }

    /// <summary>The values covered: one dictionary of field and value per row (Tabulator <c>getData</c>). Columns without a field are left out.</summary>
    public IReadOnlyList<IDictionary<string, object?>> GetData()
    {
        var columns = GetColumns().Where(c => c.Field is not null).ToList();
        return GetRows().Select(r =>
        {
            var d = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var c in columns) d[c.Field!] = r.GetCell(c).Value;
            return (IDictionary<string, object?>)d;
        }).ToList();
    }

    /// <summary>The cells whose value the last <see cref="SetData"/> or <see cref="Fill"/> changed (Tabulator <c>getModifiedCells</c>).</summary>
    public IReadOnlyList<Cell> GetModifiedCells() => _modified.ToList();

    /// <summary>Whether the range covers a cell.</summary>
    public bool Occupies(Cell cell) =>
        cell is not null && OccupiesRow(cell.Row) && OccupiesColumn(cell.Column);

    /// <summary>Whether the range covers some cells of a row.</summary>
    public bool OccupiesRow(Row row)
    {
        var p = _owner.RowPosition(row);
        return p >= 0 && Top <= p && p <= Bottom;
    }

    /// <summary>Whether the range covers some cells of a column.</summary>
    public bool OccupiesColumn(Column column)
    {
        var p = _owner.ColumnPosition(column);
        return p >= 0 && Left <= p && p <= Right;
    }

    /// <summary>Moves both corners (Tabulator <c>setBounds</c>): the range starts at <paramref name="start"/> and ends at <paramref name="end"/> (or the same cell).</summary>
    /// <exception cref="ArgumentException">A cell is not shown by the table (another table, a filtered out row, a hidden column).</exception>
    /// <exception cref="InvalidOperationException">The range was removed.</exception>
    public void SetBounds(Cell start, Cell? end = null)
    {
        if (start is null) throw new ArgumentNullException(nameof(start));
        CheckNotRemoved(nameof(SetBounds));
        var (sr, sc) = Position(start, nameof(start));
        var (er, ec) = end is null ? (sr, sc) : Position(end, nameof(end));
        Set(sr, sc, er, ec);
    }

    /// <summary>Moves the start corner (Tabulator <c>setStartBound</c>).</summary>
    public void SetStartBound(Cell start)
    {
        if (start is null) throw new ArgumentNullException(nameof(start));
        CheckNotRemoved(nameof(SetStartBound));
        var (r, c) = Position(start, nameof(start));
        Set(r, c, IsInitialized ? EndRow : r, IsInitialized ? EndColumn : c);
    }

    /// <summary>Moves the end corner (Tabulator <c>setEndBound</c>).</summary>
    public void SetEndBound(Cell end)
    {
        if (end is null) throw new ArgumentNullException(nameof(end));
        CheckNotRemoved(nameof(SetEndBound));
        var (r, c) = Position(end, nameof(end));
        Set(IsInitialized ? StartRow : r, IsInitialized ? StartColumn : c, r, c);
    }

    /// <summary>
    /// Writes <see cref="TableOptions.SelectableRangeClearCellsValue"/> into every cell (Tabulator <c>clearValues</c>).
    /// Cells that cannot be edited are cleared too, as upstream does. Undo restores all of them in one step.
    /// </summary>
    public void ClearValues()
    {
        CheckNotRemoved(nameof(ClearValues));
        var value = _owner.Owner.Options.SelectableRangeClearCellsValue;
        var table = _owner.Owner;
        table.BlockRedraw();
        try
        {
            // Differs from upstream: cell.setValue records one history action per cell; here one undo restores the range.
            using (table.History.Group())
            {
                foreach (var cell in GetCells())
                {
                    if (cell.Column.Field is null) continue;
                    table.SetCellValue(cell, ConvertFor(cell, value), CellChangeSource.Api);
                }
            }
        }
        finally
        {
            table.RestoreRedraw();
        }
    }

    /// <summary>
    /// Writes values into the range (Tabulator <c>setData</c>): <c>data[i][j]</c> goes to the cell in the range's row
    /// <c>i</c> and column <c>j</c>. Cells that cannot be edited, columns without a field and cells with no value in
    /// <paramref name="data"/> are left unchanged. Undo restores the range in one step. Raises
    /// <see cref="SelectRangeModule.RangeEdited"/> when a value changed.
    /// </summary>
    public void SetData(IReadOnlyList<IReadOnlyList<object?>> data)
    {
        if (data is null) throw new ArgumentNullException(nameof(data));
        CheckNotRemoved(nameof(SetData));
        var table = _owner.Owner;
        _modified.Clear();
        table.BlockRedraw();
        try
        {
            using (table.History.Group())
            {
                var rows = GetStructuredCells();
                for (var i = 0; i < rows.Count && i < data.Count; i++)
                {
                    var values = data[i];
                    if (values is null) continue;
                    for (var j = 0; j < rows[i].Count && j < values.Count; j++)
                    {
                        var cell = rows[i][j];
                        if (cell.Column.Field is null || !table.Edit.IsEditable(cell)) continue;
                        var old = cell.Value;
                        table.SetCellValue(cell, ConvertFor(cell, values[j]), CellChangeSource.Api);
                        if (!Equals(old, cell.Value)) _modified.Add(cell);
                    }
                }
            }
        }
        finally
        {
            table.RestoreRedraw();
        }

        if (_modified.Count > 0) _owner.RaiseEdited(this);
    }

    /// <summary>Writes one value into every cell of the range, as <see cref="SetData"/> does (Tabulator <c>fill</c>).</summary>
    public void Fill(object? value)
    {
        CheckNotRemoved(nameof(Fill));
        var width = GetColumns().Count;
        SetData(GetRows().Select(_ => (IReadOnlyList<object?>)Enumerable.Repeat(value, width).ToList()).ToList());
    }

    /// <summary>Removes the range (Tabulator <c>remove</c>). When it was the active range, the last other range becomes active, or a default range is made.</summary>
    public void Remove()
    {
        CheckNotRemoved(nameof(Remove));
        _owner.Remove(this);
    }

    // Text (from the clipboard) is converted to the type of the value already in the cell, as paste does; values that
    // cannot be converted are written as given and fail in the setter only for typed properties.
    private static object? ConvertFor(Cell cell, object? value)
    {
        if (value is not string s || cell.Value is null || cell.Value is string) return value;
        try
        {
            return ValueConverter.ConvertForField(s, cell.Value.GetType());
        }
        catch (ValueConversionException)
        {
            return value;
        }
    }

    private (int Row, int Column) Position(Cell cell, string name)
    {
        var r = _owner.RowPosition(cell.Row);
        var c = _owner.ColumnPosition(cell.Column);
        if (cell.Table != _owner.Owner || r < 0 || c < 0) throw new ArgumentException("The cell is not shown by the table.", name);
        return (r, c);
    }

    private void CheckNotRemoved(string method)
    {
        // Differs from upstream: upstream writes a console warning and does nothing.
        if (IsRemoved) throw new InvalidOperationException("You cannot call " + method + " on a removed range.");
    }

    internal void Set(int startRow, int startColumn, int endRow, int endColumn)
    {
        var changed = !IsInitialized || startRow != StartRow || startColumn != StartColumn || endRow != EndRow || endColumn != EndColumn;
        StartRow = startRow;
        StartColumn = startColumn;
        EndRow = endRow;
        EndColumn = endColumn;
        if (!changed) return;
        if (!IsInitialized)
        {
            IsInitialized = true;
            _owner.RaiseAdded(this);
        }
        else
        {
            _owner.RaiseChanged(this);
        }
    }

    internal void MarkRemoved() => IsRemoved = true;

    private static List<T> Slice<T>(IReadOnlyList<T> list, int first, int last)
    {
        var result = new List<T>();
        for (var i = Math.Max(0, first); i <= last && i < list.Count; i++) result.Add(list[i]);
        return result;
    }

    /// <inheritdoc />
    public override string ToString() => $"CellRange(rows {Top}-{Bottom}, columns {Left}-{Right})";
}
