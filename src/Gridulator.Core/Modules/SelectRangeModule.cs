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
        Selecting = RangeSelecting.Cell;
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
        Selecting = RangeSelecting.Cell;
        return Reset();
    }

    /// <summary>
    /// Selects whole columns, from <paramref name="first"/> to <paramref name="last"/> (or the one column), as a press on
    /// a column header and a drag to another does: the range covers every row, and the column headers are drawn as
    /// selected. Other ranges are removed. Gridulator addition: upstream selects columns only with the mouse.
    /// </summary>
    /// <exception cref="InvalidOperationException">Range selection is off.</exception>
    /// <exception cref="ArgumentException">A column is not shown by the table.</exception>
    public CellRange SelectColumns(Column first, Column? last = null)
    {
        if (first is null) throw new ArgumentNullException(nameof(first));
        CheckEnabled();
        var c1 = ColumnPosition(first);
        var c2 = last is null ? c1 : ColumnPosition(last);
        if (first.Table != Table || c1 < 0) throw new ArgumentException("The column is not shown by the table.", nameof(first));
        if (last is not null && (last.Table != Table || c2 < 0)) throw new ArgumentException("The column is not shown by the table.", nameof(last));
        Selecting = RangeSelecting.Column;
        var range = Reset();
        if (RangeRows().Count > 0) range.Set(0, c1, RangeRows().Count - 1, c2);
        return range;
    }

    /// <summary>
    /// Selects whole rows, from <paramref name="first"/> to <paramref name="last"/> (or the one row), as a press on the
    /// range row header does (<see cref="TableOptions.SelectableRangeRows"/>): the range covers every column after the
    /// row header. Other ranges are removed. Gridulator addition.
    /// </summary>
    /// <exception cref="InvalidOperationException">Range selection is off.</exception>
    /// <exception cref="ArgumentException">A row is not shown by the table (filtered out, or on another page).</exception>
    public CellRange SelectRows(Row first, Row? last = null)
    {
        if (first is null) throw new ArgumentNullException(nameof(first));
        CheckEnabled();
        var r1 = RowPosition(first);
        var r2 = last is null ? r1 : RowPosition(last);
        if (r1 < 0) throw new ArgumentException("The row is not shown by the table.", nameof(first));
        if (r2 < 0) throw new ArgumentException("The row is not shown by the table.", nameof(last));
        Selecting = RangeSelecting.Row;
        var range = Reset();
        if (FirstColumn < RangeColumns().Count) range.Set(r1, FirstColumn, r2, RangeColumns().Count - 1);
        return range;
    }

    /// <summary>
    /// Selects every cell (after the range row header), as a press on the row header's column header does. Other ranges
    /// are removed. Gridulator addition.
    /// </summary>
    /// <exception cref="InvalidOperationException">Range selection is off.</exception>
    public CellRange SelectAll()
    {
        CheckEnabled();
        Selecting = RangeSelecting.All;
        var range = Reset();
        if (RangeRows().Count > 0 && FirstColumn < RangeColumns().Count) range.Set(0, FirstColumn, RangeRows().Count - 1, RangeColumns().Count - 1);
        return range;
    }

    private CellRange Reset()
    {
        ClearRanges();
        return CreateDefaultRange();
    }

    /// <summary>
    /// What the last press selected (upstream <c>selecting</c>): cells, whole columns (column header), whole rows
    /// (range row header) or every cell (the row header's column header). Decides how dragging and Shift extend the
    /// range and which headers are drawn as selected.
    /// </summary>
    internal RangeSelecting Selecting { get; private set; }

    /// <summary>
    /// The range row header (upstream <c>rowHeader</c> of SelectRange): with <see cref="TableOptions.SelectableRangeRows"/>,
    /// the first visible column. Its cells select whole rows, and ranges never start in it.
    /// </summary>
    internal Column? RangeRowHeader => Table.Options.SelectableRangeRows && RangeColumns() is { Count: > 0 } columns ? columns[0] : null;

    // The first column position a range can use.
    private int FirstColumn => RangeRowHeader is null ? 0 : 1;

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
        if (RowPosition(cell.Row) < 0 || ColumnPosition(cell.Column) < 0) return;

        // A press on the range row header selects whole rows (upstream selecting "row").
        Selecting = cell.Column == RangeRowHeader ? RangeSelecting.Row : RangeSelecting.Cell;
        if (shift && ActiveRange is { IsInitialized: true } active)
        {
            var (er, ec) = EndPosition(cell);
            active.Set(active.StartRow, active.StartColumn, er, ec);
            return;
        }

        var range = ctrl ? AddRange() : Reset();
        var (sr, sc) = StartPosition(cell);
        var (r, c) = EndPosition(cell);
        range.Set(sr, sc, r, c);
    }

    /// <summary>
    /// A press on a column header (upstream newSelection for a column), when <see cref="TableOptions.SelectableRangeColumns"/>
    /// is on: the column is selected from the first row to the last. Shift extends the active range to the column, Ctrl
    /// adds a range. The column header of the range row header selects every cell. Returns false when nothing changed.
    /// </summary>
    internal bool NewColumnSelection(Column column, bool shift, bool ctrl)
    {
        if (!Table.Options.SelectableRangeColumns) return false;
        var col = ColumnPosition(column);
        var last = RangeRows().Count - 1;
        if (col < 0 || last < 0) return false;
        if (column == RangeRowHeader)
        {
            SelectAll();
            return true;
        }

        Selecting = RangeSelecting.Column;
        if (shift && ActiveRange is { IsInitialized: true } active)
        {
            active.Set(active.StartRow, active.StartColumn, last, col);
            return true;
        }

        (ctrl ? AddRange() : Reset()).Set(0, col, last, col);
        return true;
    }

    /// <summary>Dragging over a column header after a press on one: the active range ends at that column (upstream handleColumnMouseMove).</summary>
    internal void DragToColumn(Column column)
    {
        if (Selecting != RangeSelecting.Column || column == RangeRowHeader || ActiveRange is not { IsInitialized: true } active) return;
        var col = ColumnPosition(column);
        if (col < 0) return;
        active.Set(active.StartRow, active.StartColumn, RangeRows().Count - 1, col);
    }

    /// <summary>Dragging over a cell with the button held: the active range ends there.</summary>
    internal void DragTo(Cell cell)
    {
        if (Selecting == RangeSelecting.All || ActiveRange is not { IsInitialized: true } active) return;
        if (RowPosition(cell.Row) < 0 || ColumnPosition(cell.Column) < 0) return;
        var (r, c) = EndPosition(cell);
        active.Set(active.StartRow, active.StartColumn, r, c);
    }

    // Upstream Range.setStartBound for a cell: a range never starts in the range row header.
    private (int Row, int Column) StartPosition(Cell cell)
    {
        var row = RowPosition(cell.Row);
        return (row, cell.Column == RangeRowHeader ? FirstColumn : ColumnPosition(cell.Column));
    }

    // Upstream Range.setEndBound for a cell: whole rows end in the last column, whole columns in the last row.
    private (int Row, int Column) EndPosition(Cell cell)
    {
        var row = RowPosition(cell.Row);
        var col = ColumnPosition(cell.Column);
        return Selecting switch
        {
            RangeSelecting.Row => (row, RangeColumns().Count - 1),

            // Differs from upstream: dragging cells into the range row header stops at the first column after it
            // (upstream the range then takes in the row header column).
            _ when cell.Column == RangeRowHeader => (row, FirstColumn),
            RangeSelecting.Column => (RangeRows().Count - 1, col),
            _ => (row, col),
        };
    }

    /// <summary>
    /// A column was resized with the mouse (upstream handleColumnResized): while whole columns are selected and the
    /// column is one of them, every selected column gets its width.
    /// </summary>
    internal void ColumnResized(Column column)
    {
        if (Selecting is not (RangeSelecting.Column or RangeSelecting.All)) return;
        if (!_ranges.Any(r => r.OccupiesColumn(column))) return;
        foreach (var other in _ranges.SelectMany(r => r.GetColumns()).Distinct().Where(c => c != column).ToList())
        {
            Table.Columns.SetWidth(other, column.Width);
        }
    }

    /// <summary>A column was dragged to a new place (upstream handleColumnMoving / handleColumnMoved): with column selection on, it becomes the selected column.</summary>
    internal void ColumnMoved(Column column)
    {
        if (!Table.Options.SelectableRangeColumns) return;
        var col = ColumnPosition(column);
        var last = RangeRows().Count - 1;
        if (col < 0 || last < 0) return;
        Selecting = RangeSelecting.Column;
        Reset().Set(0, col, last, col);
    }

    /// <summary>The focus was moved to a cell some other way (code, editing, a click on an open editor): the cell becomes the only range.</summary>
    internal void CollapseTo(Cell cell)
    {
        if (RowPosition(cell.Row) < 0 || ColumnPosition(cell.Column) < 0) return;
        var (r, c) = StartPosition(cell);
        if (c >= RangeColumns().Count) return;
        if (_ranges.Count == 1 && ActiveRange is { IsInitialized: true } only && only.StartRow == r && only.StartColumn == c
            && only.Top == only.Bottom && only.Left == only.Right)
        {
            return;
        }

        Selecting = RangeSelecting.Cell;
        Reset().Set(r, c, r, c);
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
            // Upstream: whole rows do not grow sideways, whole columns do not grow up or down.
            if (expand && ((Selecting == RangeSelecting.Row && dx != 0) || (Selecting == RangeSelecting.Column && dy != 0))) return false;
            nextColumn = Math.Max(0, Math.Min(columns.Count - 1, nextColumn + dx));
            nextRow = Math.Max(0, Math.Min(rows.Count - 1, nextRow + dy));
        }

        if (RangeRowHeader is not null && nextColumn == 0) nextColumn = FirstColumn;
        if (nextColumn >= columns.Count) return false;
        if (expand) range.Set(range.StartRow, range.StartColumn, nextRow, nextColumn);
        else range.Set(nextRow, nextColumn, nextRow, nextColumn);
        if (!expand) Selecting = RangeSelecting.Cell;
        return top != range.Top || bottom != range.Bottom || left != range.Left || right != range.Right;
    }

    /// <summary>Moves the range to a position (Page Up/Down, Home/End, Tab): collapsed, or with <paramref name="expand"/> only its end.</summary>
    internal void MoveTo(int row, int column, bool expand)
    {
        var rows = RangeRows();
        var columns = RangeColumns();
        if (rows.Count == 0 || columns.Count == 0) return;
        row = Math.Max(0, Math.Min(rows.Count - 1, row));
        column = Math.Max(FirstColumn, Math.Min(columns.Count - 1, column));
        if (column >= columns.Count) return;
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
        for (var c = colPos + step; c >= FirstColumn && c < columns.Count; c += step) items.Add(c);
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

    // ---------------- fill handle (upstream FillHandle.js) ----------------

    private RangeRect? _fillSource;
    private int _fillRow;
    private int _fillColumn;

    /// <summary>The cell at the bottom right of the active range, where the fill handle is drawn; null when there is none.</summary>
    internal Cell? FillHandleCell =>
        Table.Options.SelectableRangeFill && IsEnabled && ActiveRange is { IsInitialized: true, IsRemoved: false } range
            ? CellAt(range.Bottom, range.Right)
            : null;

    /// <summary>The cells a fill drag would cover (drawn with a dashed border), or null when no fill is in progress.</summary>
    internal RangeRect? FillPreview { get; private set; }

    /// <summary>The fill handle was pressed (upstream handleMouseDown): the active range is the source of the fill.</summary>
    internal bool BeginFill()
    {
        if (FillHandleCell is null) return false;
        var range = ActiveRange!;
        _fillSource = new RangeRect(range.Top, range.Bottom, range.Left, range.Right);
        _fillRow = range.Bottom;
        _fillColumn = range.Right;
        FillPreview = _fillSource;
        Table.Invalidate(InvalidationKind.Render);
        return true;
    }

    /// <summary>The pointer is over a cell while filling (upstream handleCellMouseMove).</summary>
    internal void FillTo(Cell cell)
    {
        if (_fillSource is not { } source || cell.Column == RangeRowHeader) return;
        var row = RowPosition(cell.Row);
        var column = ColumnPosition(cell.Column);
        if (row < 0 || column < 0 || (row == _fillRow && column == _fillColumn)) return;
        _fillRow = row;
        _fillColumn = column;
        FillPreview = ExtendAlongAxis(source, row, column);
        Table.Invalidate(InvalidationKind.Render);
    }

    /// <summary>
    /// The button was released (upstream handleMouseUp): the ranges are replaced by one range over the filled cells, and
    /// the source's values are written into it with <see cref="CellRange.SetData"/>.
    /// </summary>
    internal void EndFill()
    {
        if (_fillSource is not { } source) return;
        var target = ExtendAlongAxis(source, _fillRow, _fillColumn);
        var data = BuildFillData(source, _fillRow, _fillColumn);
        _fillSource = null;
        FillPreview = null;
        Selecting = RangeSelecting.Cell;
        ClearRanges();
        var range = AddRange();
        range.Set(target.Top, target.Left, target.Bottom, target.Right);
        range.SetData(data);
    }

    /// <summary>
    /// The cells a fill from <paramref name="source"/> covers when the pointer is over (<paramref name="row"/>,
    /// <paramref name="column"/>). Like a spreadsheet, it grows along one axis only: the one the pointer is further out on
    /// (rows when equal).
    /// </summary>
    internal static RangeRect ExtendAlongAxis(RangeRect source, int row, int column)
    {
        var rowDelta = row < source.Top ? source.Top - row : row > source.Bottom ? row - source.Bottom : 0;
        var columnDelta = column < source.Left ? source.Left - column : column > source.Right ? column - source.Right : 0;
        if (rowDelta > 0 && rowDelta >= columnDelta) return new RangeRect(Math.Min(source.Top, row), Math.Max(source.Bottom, row), source.Left, source.Right);
        if (columnDelta > 0) return new RangeRect(source.Top, source.Bottom, Math.Min(source.Left, column), Math.Max(source.Right, column));
        return source;
    }

    /// <summary>The values for every cell of the fill target, repeating the source as a pattern (also backwards, when filling up or left).</summary>
    internal List<IReadOnlyList<object?>> BuildFillData(RangeRect source, int row, int column)
    {
        var target = ExtendAlongAxis(source, row, column);
        var height = source.Bottom - source.Top + 1;
        var width = source.Right - source.Left + 1;
        var rows = RangeRows();
        var columns = RangeColumns();
        var data = new List<IReadOnlyList<object?>>();
        for (var y = target.Top; y <= target.Bottom; y++)
        {
            var values = new List<object?>();
            for (var x = target.Left; x <= target.Right; x++)
            {
                var sourceRow = source.Top + ((((y - source.Top) % height) + height) % height);
                var sourceColumn = source.Left + ((((x - source.Left) % width) + width) % width);
                values.Add(ValueOf(rows[sourceRow], columns[sourceColumn]));
            }

            data.Add(values);
        }

        return data;
    }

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
        if (CellAt(0, FirstColumn) is not null) range.Set(0, FirstColumn, 0, FirstColumn);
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
        Selecting = RangeSelecting.Cell;
        _fillSource = null;
        FillPreview = null;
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

/// <summary>Range positions, as upstream's Rect: rows top to bottom and columns left to right, all inclusive.</summary>
internal readonly record struct RangeRect(int Top, int Bottom, int Left, int Right)
{
    public bool Contains(int row, int column) => Top <= row && row <= Bottom && Left <= column && column <= Right;
}

/// <summary>What the last press selected (upstream SelectRange <c>selecting</c>).</summary>
internal enum RangeSelecting
{
    /// <summary>Cells.</summary>
    Cell,

    /// <summary>Whole columns, from a column header.</summary>
    Column,

    /// <summary>Whole rows, from the range row header.</summary>
    Row,

    /// <summary>Every cell, from the column header of the range row header.</summary>
    All,
}

/// <summary>Event data naming a cell range.</summary>
public sealed class CellRangeEventArgs : EventArgs
{
    /// <summary>Creates the event data.</summary>
    public CellRangeEventArgs(CellRange range) => Range = range ?? throw new ArgumentNullException(nameof(range));

    /// <summary>The range.</summary>
    public CellRange Range { get; }
}
