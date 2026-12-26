// Ported from Tabulator (MIT) src/js/modules/SelectRange/SelectRange.js
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>
/// Selection of rectangular cell ranges (Tabulator "selectRange" module), turned on with
/// <see cref="TableOptions.SelectableRange"/>.
/// </summary>
/// <remarks>
/// While range selection is on, the focused cell of a grid control is always the active cell: the start cell of the
/// active range. Selecting a range moves the focus there, and moving the focus collapses the range to that cell.
/// </remarks>
public sealed class SelectRangeModule : GridModule
{
    private readonly List<CellRange> _ranges = new();
    private List<Row>? _rows;
    private Dictionary<Row, int>? _rowPositions;
    private bool _warned;

    internal SelectRangeModule(GridTable table)
        : base(table)
    {
        Table.Invalidated += (_, _) => _rows = null;
        Table.RowManager.DataRefreshed += (_, _) => _rows = null;
        Table.DataLoadedInternal += () =>
        {
            _rows = null;
            if (IsEnabled) SetDefaultRange();
        };
    }

    /// <inheritdoc />
    public override string Name => "selectRange";

    /// <summary>True when range selection is on: <see cref="TableOptions.SelectableRange"/> is above 0 and row selection is off.</summary>
    public bool IsEnabled => Table.Options.SelectableRange > 0 && !Table.Options.SelectableRows;

    /// <summary>The ranges, oldest first (Tabulator <c>getRanges</c>).</summary>
    public IReadOnlyList<CellRange> Ranges => _ranges;

    /// <summary>The range being changed by the mouse and the keyboard: the last one added. Null when there is none.</summary>
    public CellRange? ActiveRange { get; private set; }

    /// <summary>The start cell of the active range (where editing with Enter happens), or null.</summary>
    public Cell? ActiveCell => ActiveRange?.StartCell;

    /// <summary>A range got its first bounds (Tabulator <c>rangeAdded</c>).</summary>
    public event EventHandler<CellRangeEventArgs>? RangeAdded;

    /// <summary>The bounds of a range changed (Tabulator <c>rangeChanged</c>).</summary>
    public event EventHandler<CellRangeEventArgs>? RangeChanged;

    /// <summary>A range was removed (Tabulator <c>rangeRemoved</c>), also when a new selection or new data replaced it.</summary>
    public event EventHandler<CellRangeEventArgs>? RangeRemoved;

    /// <summary>Values were written into a range with <see cref="CellRange.SetData"/>, <see cref="CellRange.Fill"/> (Tabulator <c>rangeEdited</c>). Not raised by a paste, as upstream.</summary>
    public event EventHandler<CellRangeEventArgs>? RangeEdited;

    /// <summary>The active cell changed (the active range, or its start). Views move the focus there.</summary>
    internal event Action? ActiveCellChangedInternal;

    internal override void Initialize()
    {
        if (Table.Options.SelectableRange > 0 && Table.Options.SelectableRows && !_warned)
        {
            _warned = true;
            GridWarnings.Warn("SelectRange functionality cannot be used in conjunction with row selection.");
        }
    }

    /// <summary>
    /// Adds a range from <paramref name="start"/> to <paramref name="end"/> (or the one cell) and makes it active
    /// (Tabulator <c>addRange</c>). When there are already <see cref="TableOptions.SelectableRange"/> ranges, the
    /// oldest is removed.
    /// </summary>
    /// <exception cref="InvalidOperationException">Range selection is off.</exception>
    /// <exception cref="ArgumentException">A cell is not shown by the table.</exception>
    public CellRange AddRange(Cell start, Cell? end = null)
    {
        if (start is null) throw new ArgumentNullException(nameof(start));
        CheckEnabled();
        var range = AddRange();
        range.SetBounds(start, end);
        return range;
    }

    /// <summary>The values of every range (Tabulator <c>getRangesData</c>): for each range, one dictionary per row, as <see cref="CellRange.GetData"/>.</summary>
    public IReadOnlyList<IReadOnlyList<IDictionary<string, object?>>> GetRangesData() => _ranges.Select(r => r.GetData()).ToList();

    /// <summary>The ranges that cover a cell (Tabulator <c>cell.getRanges</c>).</summary>
    public IReadOnlyList<CellRange> GetRanges(Cell cell) => _ranges.Where(r => r.Occupies(cell)).ToList();

    /// <summary>The ranges that cover some cells of a row (Tabulator <c>row.getRanges</c>).</summary>
    public IReadOnlyList<CellRange> GetRanges(Row row) => _ranges.Where(r => r.OccupiesRow(row)).ToList();

    /// <summary>The ranges that cover some cells of a column (Tabulator <c>column.getRanges</c>).</summary>
    public IReadOnlyList<CellRange> GetRanges(Column column) => _ranges.Where(r => r.OccupiesColumn(column)).ToList();

    /// <summary>
    /// Removes every range and selects the first cell (Tabulator <c>resetRanges</c>, used by a plain click).
    /// Returns the new active range; it has no bounds when the table has no cell.
    /// </summary>
    public CellRange ResetRanges()
    {
        CheckEnabled();
        ClearRanges();
        return CreateDefaultRange();
    }

    // ---------------- positions ----------------

    // Differs from upstream: the frozen rows come first, as in keyboard navigation (upstream ranges cover only the rows
    // of the body).
    internal IReadOnlyList<Row> RangeRows()
    {
        if (_rows is null)
        {
            _rows = Table.FrozenRows.RowsInNavigationOrder();
            _rowPositions = new Dictionary<Row, int>(_rows.Count);
            for (var i = 0; i < _rows.Count; i++) _rowPositions[_rows[i]] = i;
        }

        return _rows;
    }

    internal GridTable Owner => Table;

    internal IReadOnlyList<Column> RangeColumns() => Table.Columns.VisibleLeaves;

    internal int RowPosition(Row row)
    {
        RangeRows();
        return row is not null && _rowPositions!.TryGetValue(row, out var p) ? p : -1;
    }

    internal int ColumnPosition(Column column)
    {
        var columns = RangeColumns();
        for (var i = 0; i < columns.Count; i++)
        {
            if (columns[i] == column) return i;
        }

        return -1;
    }

    internal Cell? CellAt(int row, int column)
    {
        var rows = RangeRows();
        var columns = RangeColumns();
        if (row < 0 || row >= rows.Count || column < 0 || column >= columns.Count) return null;
        return rows[row].GetCell(columns[column]);
    }

    // ---------------- user actions (called by the controller) ----------------

    /// <summary>A press on a cell (upstream newSelection): Shift extends the active range, Ctrl adds a range, otherwise the cell becomes the only range.</summary>
    internal void NewSelection(Cell cell, bool shift, bool ctrl)
    {
        if (shift && ActiveRange is { IsInitialized: true } active) active.SetEndBound(cell);
        else if (ctrl) AddRange().SetBounds(cell);
        else ResetRanges().SetBounds(cell);
    }

    /// <summary>Dragging over a cell with the button held: the active range ends there.</summary>
    internal void DragTo(Cell cell)
    {
        if (ActiveRange is { IsInitialized: true } active) active.SetEndBound(cell);
    }

    /// <summary>The focus was moved to a cell some other way (code, editing, a click on an open editor): the cell becomes the only range.</summary>
    internal void CollapseTo(Cell cell)
    {
        if (ActiveCell == cell && _ranges.Count == 1 && ActiveRange!.Top == ActiveRange.Bottom && ActiveRange.Left == ActiveRange.Right) return;
        if (RowPosition(cell.Row) < 0 || ColumnPosition(cell.Column) < 0) return;
        ResetRanges().SetBounds(cell);
    }

    /// <summary>
    /// Arrow-key navigation (upstream navigate): moves the active range (or, with <paramref name="expand"/>, its end)
    /// one cell, or with <paramref name="jump"/> to the edge of the block of filled cells. Other ranges are removed.
    /// Returns true when the range changed.
    /// </summary>
    internal bool Navigate(int dx, int dy, bool jump, bool expand)
    {
        var rows = RangeRows();
        var columns = RangeColumns();
        if (rows.Count == 0 || columns.Count == 0) return false;
        if (ActiveRange is not { IsInitialized: true } range)
        {
            ResetRanges();
            return true;
        }

        // If there are more than one range, keep the active range collapsed to its start and remove the others.
        if (_ranges.Count > 1)
        {
            foreach (var other in _ranges.Where(r => r != range).ToList())
            {
                _ranges.Remove(other);
                Destroy(other);
            }

            range.Set(range.StartRow, range.StartColumn, range.StartRow, range.StartColumn);
        }

        var (top, bottom, left, right) = (range.Top, range.Bottom, range.Left, range.Right);
        var edgeRow = expand ? range.EndRow : range.StartRow;
        var edgeColumn = expand ? range.EndColumn : range.StartColumn;
        var nextRow = edgeRow;
        var nextColumn = edgeColumn;

        if (jump)
        {
            if (dx < 0) nextColumn = JumpColumn(range.StartRow, edgeColumn, -1);
            else if (dx > 0) nextColumn = JumpColumn(range.StartRow, edgeColumn, 1);
            else if (dy < 0) nextRow = JumpRow(edgeRow, range.StartColumn, -1);
            else if (dy > 0) nextRow = JumpRow(edgeRow, range.StartColumn, 1);
        }
        else
        {
            nextColumn = Math.Max(0, Math.Min(columns.Count - 1, nextColumn + dx));
            nextRow = Math.Max(0, Math.Min(rows.Count - 1, nextRow + dy));
        }

        if (expand) range.Set(range.StartRow, range.StartColumn, nextRow, nextColumn);
        else range.Set(nextRow, nextColumn, nextRow, nextColumn);
        return top != range.Top || bottom != range.Bottom || left != range.Left || right != range.Right;
    }

    /// <summary>Moves the range to a position (Page Up/Down, Home/End, Tab): collapsed, or with <paramref name="expand"/> only its end.</summary>
    internal void MoveTo(int row, int column, bool expand)
    {
        var rows = RangeRows();
        var columns = RangeColumns();
        if (rows.Count == 0 || columns.Count == 0) return;
        row = Math.Max(0, Math.Min(rows.Count - 1, row));
        column = Math.Max(0, Math.Min(columns.Count - 1, column));
        if (expand && ActiveRange is { IsInitialized: true } active)
        {
            active.Set(active.StartRow, active.StartColumn, row, column);
            return;
        }

        CollapseTo(rows[row].GetCell(columns[column]));
    }

    // Upstream findJumpCellLeft/Right/Up/Down and findJumpItem. The start cell and its neighbour are tested with isEmpty
    // (null, undefined or ""), the cells passed on the way with truthiness, as upstream does.
    private int JumpColumn(int rowPos, int colPos, int step)
    {
        var row = RangeRows()[rowPos];
        var columns = RangeColumns();
        var items = new List<int>();
        for (var c = colPos + step; c >= 0 && c < columns.Count; c += step) items.Add(c);
        var startEmpty = IsEmpty(ValueOf(row, columns[colPos]));
        var sideEmpty = items.Count > 0 && IsEmpty(ValueOf(row, columns[items[0]]));
        return FindJumpItem(startEmpty, sideEmpty, items, c => ValueOf(row, columns[c])) ?? colPos;
    }

    private int JumpRow(int rowPos, int colPos, int step)
    {
        var rows = RangeRows();
        var column = RangeColumns()[colPos];
        var items = new List<int>();
        for (var r = rowPos + step; r >= 0 && r < rows.Count; r += step) items.Add(r);
        var startEmpty = IsEmpty(ValueOf(rows[rowPos], column));
        var sideEmpty = items.Count > 0 && IsEmpty(ValueOf(rows[items[0]], column));
        return FindJumpItem(startEmpty, sideEmpty, items, r => ValueOf(rows[r], column)) ?? rowPos;
    }

    private static int? FindJumpItem(bool emptyStart, bool emptySide, List<int> items, Func<int, object?> value)
    {
        int? next = null;
        foreach (var item in items)
        {
            var truthy = JsValue.IsTruthy(value(item));
            if (emptyStart || emptySide)
            {
                next = item;
                if (truthy) break;
            }
            else
            {
                if (!truthy) break;
                next = item;
            }
        }

        return next;
    }

    private static object? ValueOf(Row row, Column column) => column.Field is null ? null : row.GetCell(column).Value;

    private static bool IsEmpty(object? value) => value is null || (value is string s && s.Length == 0);

    // ---------------- range list ----------------

    private CellRange AddRange()
    {
        if (_ranges.Count >= Table.Options.SelectableRange && _ranges.Count > 0)
        {
            var oldest = _ranges[0];
            _ranges.RemoveAt(0);
            Destroy(oldest);
        }

        var range = new CellRange(this);
        _ranges.Add(range);
        SetActive(range);
        return range;
    }

    private void SetActive(CellRange? range)
    {
        ActiveRange = range;
        ActiveCellChangedInternal?.Invoke();
        Table.Invalidate(InvalidationKind.Render);
    }

    private CellRange CreateDefaultRange()
    {
        var range = AddRange();
        if (CellAt(0, 0) is { } first) range.SetBounds(first);
        return range;
    }

    private void ClearRanges()
    {
        var old = _ranges.ToList();
        _ranges.Clear();
        ActiveRange = null;
        foreach (var r in old) Destroy(r);
    }

    private void SetDefaultRange()
    {
        ClearRanges();
        if (Table.Options.SelectableRangeInitializeDefault) CreateDefaultRange();
        else SetActive(null);
    }

    // Upstream rangeRemoved: the last remaining range becomes active, or a default range is made.
    internal void Remove(CellRange range)
    {
        _ranges.Remove(range);
        Destroy(range);
        if (ActiveRange != range) return;
        if (_ranges.Count > 0) SetActive(_ranges[_ranges.Count - 1]);
        else CreateDefaultRange();
    }

    private void Destroy(CellRange range)
    {
        range.MarkRemoved();
        if (range.IsInitialized) RangeRemoved?.Invoke(this, new CellRangeEventArgs(range));
        Table.Invalidate(InvalidationKind.Render);
    }

    private void CheckEnabled()
    {
        if (!IsEnabled) throw new InvalidOperationException("Range selection is off: set TableOptions.SelectableRange above 0 and leave SelectableRows off.");
    }

    internal void RaiseAdded(CellRange range)
    {
        RangeAdded?.Invoke(this, new CellRangeEventArgs(range));
        if (range == ActiveRange) ActiveCellChangedInternal?.Invoke();
        Table.Invalidate(InvalidationKind.Render);
    }

    internal void RaiseChanged(CellRange range)
    {
        RangeChanged?.Invoke(this, new CellRangeEventArgs(range));
        if (range == ActiveRange) ActiveCellChangedInternal?.Invoke();
        Table.Invalidate(InvalidationKind.Render);
    }

    internal void RaiseEdited(CellRange range) => RangeEdited?.Invoke(this, new CellRangeEventArgs(range));
}

/// <summary>Event data naming a cell range.</summary>
public sealed class CellRangeEventArgs : EventArgs
{
    /// <summary>Creates the event data.</summary>
    public CellRangeEventArgs(CellRange range) => Range = range ?? throw new ArgumentNullException(nameof(range));

    /// <summary>The range.</summary>
    public CellRange Range { get; }
}
