// Interaction rules ported from Tabulator (MIT): Sort header clicks, ResizeColumns, MoveColumns,
// SelectRow, Edit triggers, GroupRows toggles, Page buttons, Keybindings, and when Menu / Popup open (src/js/modules/*).
using Gridulator.Data;
using Gridulator.Layout;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.Input;

/// <summary>
/// Turns platform-neutral pointer and keyboard input into table operations. Each platform control
/// forwards its events here, so behaviour is identical everywhere.
/// </summary>
internal sealed class GridController
{
    private const double DragThreshold = 4;

    private readonly IGridHost _host;
    private Pending _pending;
    private Column? _pressColumn;
    private double _pressX;
    private double _pressY;
    private Cell? _pressCell;
    private Cell? _contextCell;
    private HitArea _contextArea;
    private Column? _contextColumn;
    private GroupRow? _contextGroup;
    private int _pressClickCount;
    private Cell? _hoverCell;
    private int _pressTick;
    private Row? _resizeRow;
    private double _resizeRowTop;
    private double _resizeStartHeight;

    // Upstream .tabulator-row-resize-handle: 5px at the bottom of each row (and at the top, for the row above).
    private const double RowResizeHandle = 5;

    // Differs from Tabulator: upstream does not limit the height while dragging; a row cannot be made shorter than this.
    private const double MinRowHeight = 10;

    // Upstream MoveRows checkPeriod: without a handle column, a press on a row becomes a row drag after this long.
    private const int RowMoveDelay = 150;
    private Column? _hoverEventHeader;
    private DisplayRow? _pressRow;
    private FooterButton? _pressButton;
    private double _resizeStartWidth;
    private Row? _dragSelectLast;
    private Column? _moveTarget;
    private bool _moveAfter;
    private Cell? _clickEditCell;
    private int _clickEditTick;
    private int? _doubleClickTick;
    private bool _rangeDragged;
    private bool _rangeHeaderSelect;
    private int? _tabAnchorColumn;

    /// <summary>Creates a controller for a view.</summary>
    public GridController(GridView view, IGridHost host)
    {
        View = view ?? throw new ArgumentNullException(nameof(view));
        _host = host ?? throw new ArgumentNullException(nameof(host));
    }

    private enum Pending
    {
        None,
        Header,
        HeaderMove,
        Resize,
        Cell,
        Group,
        Button,
        HeaderMenuButton,
        InCellDrag,
        Fill,
        RowMove,
        RowResize,
    }

    /// <summary>The view.</summary>
    public GridView View { get; }

    /// <summary>The star or progress editor being edited in its cell, or null.</summary>
    private InCellEditor? InCell => Table.Edit.Current?.InCell;

    /// <summary>The table.</summary>
    public GridTable Table => View.Table;

    /// <summary>A link cell was clicked (the platform may open the URL).</summary>
    public event EventHandler<string>? LinkClicked;

    /// <summary>Milliseconds clock used to tell a double click on a just-opened editor (tests replace it).</summary>
    internal Func<int> Clock { get; set; } = () => Environment.TickCount;

    // ---------------- pointer ----------------

    /// <summary>Pointer pressed.</summary>
    public void PointerDown(double x, double y, PointerButton button, KeyModifiers modifiers, int clickCount)
    {
        _host.FocusGrid();
        if (PageSizeMenuPointerDown(x, y, button)) return;

        if (button == PointerButton.Right)
        {
            // Remembered for CellContextMenu / RowContextMenu and the context menus, raised on release over the same target.
            // A right click does not move the focus or change the selection (upstream selects rows on "click", which the
            // right button does not fire).
            var pressed = View.HitTest(x, y);
            _contextCell = pressed.Cell;
            _contextArea = pressed.Area;
            _contextColumn = pressed.Column;
            _contextGroup = pressed.Group;
            return;
        }

        if (button != PointerButton.Left) return;
        var hit = View.HitTest(x, y);
        _pending = Pending.None;
        _pressX = x;
        _pressY = y;
        _pressClickCount = clickCount;
        _pressTick = Clock();

        if (RowResizeTarget(x, y) is { } resizeRow)
        {
            // Upstream ResizeRows _mouseDown: stops the event, so the press does not reach the cell.
            if (Table.Edit.EditingCell is not null && !FinishEditor()) return;
            _pending = Pending.RowResize;
            _resizeRow = resizeRow;
            _resizeRowTop = RowViewTop(resizeRow);
            _resizeStartHeight = View.GetCellHeight(resizeRow);
            Table.RaiseRowResizing(resizeRow);
            if (Table.Options.ResizableRowGuide) View.RowResizeGuideY = _resizeRowTop + _resizeStartHeight;
            View.Invalidate();
            return;
        }

        if (Ranges && IsOnFillHandle(x, y))
        {
            // Upstream FillHandle.handleMouseDown: the press starts a fill and does not reach the cell.
            if (Table.Edit.EditingCell is not null && !FinishEditor()) return;
            if (Table.SelectRange.BeginFill())
            {
                _pending = Pending.Fill;
                return;
            }
        }

        switch (hit.Area)
        {
            case HitArea.ColumnResizeHandle:
                if (clickCount >= 2)
                {
                    // Double-click on a resize handle (ResizeColumns dblclick): column.reinitializeWidth(true) fits the
                    // column to its header and data, ignoring its Width (pixel or percentage) and MaxInitialWidth, and
                    // fixes that width. columnResized is raised only when the width changed.
                    var c = hit.Column!;
                    var fit = ColumnLayout.InitialWidth(Table, c, View.PercentBaseWidth, View.Measurer, force: true);
                    if (fit != c.Width) Table.Columns.SetWidth(c, fit);
                    else c.WidthFixed = true;
                    return;
                }

                _pending = Pending.Resize;
                _pressColumn = hit.Column;
                _resizeStartWidth = hit.Column!.Width;
                View.ColumnDrag = new ColumnDragFeedback { Column = hit.Column, IsResize = true, IndicatorX = View.GetColumnViewX(hit.Column) + hit.Column.Width };
                View.Invalidate();
                return;

            case HitArea.Header:
                _pending = Pending.Header;
                _pressColumn = hit.Column;
                _rangeDragged = false;
                _rangeHeaderSelect = Ranges && RangeHeaderPress(hit.Column!, modifiers);
                return;

            case HitArea.HeaderMenuButton:
                // Upstream stops propagation on the button: no sort, no column-click, no column move.
                _pending = Pending.HeaderMenuButton;
                _pressColumn = hit.Column;
                return;

            case HitArea.HeaderFilter:
                _headerFilterColumn = hit.Column;
                _headerFilterOriginal = hit.Column!.HeaderFilterValue;
                _host.ShowHeaderFilterEditor(hit.Column!, hit.Bounds);
                return;

            case HitArea.Cell:
                var cell = hit.Cell!;
                if (View.GetTreeControlRect(cell) is { IsEmpty: false } control && control.Deflate(-2, -2).Contains(x, y))
                {
                    // Upstream stops propagation on the tree control: it toggles without selecting or editing.
                    cell.Row.TreeToggle();
                    return;
                }

                if (cell.Column.Definition.Formatter == ResponsiveLayoutModule.CollapseFormatter && Table.Options.ResponsiveLayout == ResponsiveLayoutMode.Collapse)
                {
                    // Upstream's toggle stops the click: it opens or closes the row's list without selecting or editing.
                    Table.Responsive.Toggle(cell.Row);
                    return;
                }

                if (InCell is { } inCell && inCell.Request.Cell == cell)
                {
                    InCellPointerDown(inCell, x);
                    return;
                }

                if (Table.Edit.EditingCell is not null && Table.Edit.EditingCell != cell && !FinishEditor()) return;
                _rangeDragged = false;
                if (Ranges && clickCount < 2)
                {
                    // Upstream SelectRange newSelection: Shift extends the active range, Ctrl adds a range.
                    _tabAnchorColumn = null;
                    Table.SelectRange.NewSelection(cell, (modifiers & KeyModifiers.Shift) != 0, (modifiers & KeyModifiers.Control) != 0);
                    View.ScrollToCell(cell);
                }
                else
                {
                    SetFocusedCell(cell, scroll: true);
                }

                if (clickCount >= 2)
                {
                    RaiseDoubleClick(cell, modifiers);
                    _pending = Pending.None;

                    // Differs from Tabulator: a double-click menu or popup replaces the editor a double click would open.
                    if (OpenMenuOrPopup(MenuTrigger.DoubleClick, CellTargets(cell), x, y)) return;
                    if (Table.Options.EditTriggerEvent == EditTrigger.DoubleClick) BeginEdit(cell, null);
                    return;
                }

                if ((modifiers & KeyModifiers.Shift) != 0 && Table.Selection.IsEnabled && Table.Options.SelectableRowsRangeMode != "click"
                    && cell.Column.Definition.Formatter != "rowSelection")
                {
                    Table.Selection.BeginDragSelect(cell.Row);
                    _dragSelectLast = cell.Row;
                }

                _pending = Pending.Cell;
                _pressCell = cell;
                return;

            case HitArea.GroupHeader:
                _pending = Pending.Group;
                _pressRow = hit.DisplayRow;
                return;

            case HitArea.FooterButton:
                _pending = Pending.Button;
                _pressButton = hit.Button;
                return;
        }
    }

    // ---------------- page size selector ----------------

    // Upstream shows a <select> (paginationSizeSelector). Here the box and its drop-down list are drawn by GridPainter,
    // so the selector works the same on every platform. Returns true when the press was used by the selector.
    private bool PageSizeMenuPointerDown(double x, double y, PointerButton button)
    {
        var hit = View.HitTest(x, y);
        if (View.PageSizeMenuOpen)
        {
            // A press anywhere closes the list; a press on an item also picks it.
            var item = hit.Area == HitArea.PageSizeMenuItem && button == PointerButton.Left ? hit.MenuItem : -1;
            ClosePageSizeMenu();
            if (item >= 0) SelectPageSize(item);
            return true;
        }

        if (hit.Area != HitArea.PageSizeSelector || button != PointerButton.Left) return false;
        if (!FinishEditor()) return true;
        View.PageSizeMenuOpen = true;
        View.PageSizeMenuHighlight = IndexOfSize(View.Table.Pages.Size);
        View.Invalidate();
        return true;
    }

    private int IndexOfSize(int size)
    {
        for (var i = 0; i < View.PageSizes.Count; i++)
        {
            if (View.PageSizes[i] == size) return i;
        }

        return -1;
    }

    private void ClosePageSizeMenu()
    {
        if (!View.PageSizeMenuOpen) return;
        View.PageSizeMenuOpen = false;
        View.PageSizeMenuHighlight = -1;
        View.Invalidate();
    }

    private void SelectPageSize(int index)
    {
        if (index < 0 || index >= View.PageSizes.Count) return;
        var size = View.PageSizes[index];

        // Upstream "change" handler: setPageSize(value) then setPage(1).
        Table.Pages.SetPageSize(size);
    }

    private bool PageSizeMenuKeyDown(GridKey key)
    {
        if (!View.PageSizeMenuOpen) return false;
        var count = View.PageSizes.Count;
        switch (key)
        {
            case GridKey.Up:
                View.PageSizeMenuHighlight = Math.Max(0, View.PageSizeMenuHighlight - 1);
                break;
            case GridKey.Down:
                View.PageSizeMenuHighlight = Math.Min(count - 1, View.PageSizeMenuHighlight + 1);
                break;
            case GridKey.Home:
                View.PageSizeMenuHighlight = 0;
                break;
            case GridKey.End:
                View.PageSizeMenuHighlight = count - 1;
                break;
            case GridKey.Enter:
                var item = View.PageSizeMenuHighlight;
                ClosePageSizeMenu();
                SelectPageSize(item);
                return true;
            case GridKey.Escape:
            case GridKey.Tab:
                ClosePageSizeMenu();
                return true;
        }

        View.Invalidate();
        return true;
    }

    /// <summary>Pointer moved (with or without the primary button held).</summary>
    public void PointerMove(double x, double y, bool primaryDown, KeyModifiers modifiers)
    {
        if (View.PageSizeMenuOpen)
        {
            var over = View.HitTest(x, y);
            if (over.Area == HitArea.PageSizeMenuItem && over.MenuItem != View.PageSizeMenuHighlight)
            {
                View.PageSizeMenuHighlight = over.MenuItem;
                View.Invalidate();
            }

            _host.SetCursor(GridCursor.Default);
            return;
        }

        if (InCellPointerMove(x, y, primaryDown)) return;

        if (primaryDown && _pending == Pending.Resize && _pressColumn is not null)
        {
            var width = ColumnManager.Clamp(_pressColumn, _resizeStartWidth + (x - _pressX));
            Table.Columns.SetWidth(_pressColumn, width);
            View.ColumnDrag = new ColumnDragFeedback { Column = _pressColumn, IsResize = true, IndicatorX = View.GetColumnViewX(_pressColumn) + _pressColumn.Width };
            _host.SetCursor(GridCursor.ResizeHorizontal);
            View.Invalidate();
            return;
        }

        if (primaryDown && _pending == Pending.RowResize && _resizeRow is not null)
        {
            var height = Math.Max(MinRowHeight, _resizeStartHeight + (y - _pressY));
            if (Table.Options.ResizableRowGuide) View.RowResizeGuideY = _resizeRowTop + height;
            else _resizeRow.Height = height;
            _host.SetCursor(GridCursor.ResizeVertical);
            View.Invalidate();
            return;
        }

        if (primaryDown && _pending == Pending.Header && _rangeHeaderSelect)
        {
            // Upstream handleColumnMouseMove: dragging over the headers after selecting a column selects more columns.
            var over = View.HitTest(x, y);
            if (over.Column is { IsGroup: false } overColumn && over.Area is HitArea.Header or HitArea.HeaderMenuButton or HitArea.ColumnResizeHandle)
            {
                if (overColumn != _pressColumn) _rangeDragged = true;
                Table.SelectRange.DragToColumn(overColumn);
            }

            return;
        }

        if (primaryDown && _pending == Pending.Header && _pressColumn is not null && Table.Options.MovableColumns
            && _pressColumn.Definition.Movable && !_pressColumn.IsRowHeader && Math.Abs(x - _pressX) > DragThreshold)
        {
            _pending = Pending.HeaderMove;
        }

        if (primaryDown && _pending == Pending.HeaderMove && _pressColumn is not null)
        {
            UpdateMoveTarget(x);
            _host.SetCursor(GridCursor.Move);
            View.Invalidate();
            return;
        }

        var hit = View.HitTest(x, y);

        if (primaryDown && _pending == Pending.Cell && ShouldStartRowMove(x, y)) StartRowMove(y);

        if (primaryDown && _pending == Pending.RowMove)
        {
            UpdateRowMoveTarget(x, y);
            _host.SetCursor(GridCursor.Move);
            View.Invalidate();
            return;
        }

        if (primaryDown && _pending == Pending.Cell && Ranges && _pressCell is not null)
        {
            DragRange(x, y, hit);
            return;
        }

        if (primaryDown && _pending == Pending.Fill)
        {
            // Upstream the handle lies over the cells, so moving on the handle itself is not a move over a cell.
            if (!IsOnFillHandle(x, y, 0) && DragCell(x, y, hit) is { } fillCell) Table.SelectRange.FillTo(fillCell);
            _host.SetCursor(GridCursor.Crosshair);
            return;
        }

        if (primaryDown && _dragSelectLast is not null && hit.Row is { } overRow && overRow != _dragSelectLast)
        {
            Table.Selection.DragSelectLeave(_dragSelectLast);
            Table.Selection.DragSelectEnter(overRow);
            _dragSelectLast = overRow;
        }

        UpdateHover(hit, x, y);
    }

    // Dragging with the button held extends the active range to the cell under the pointer. Above or below the body
    // (or left or right of it) the view scrolls one step per move and the range follows the edge cell.
    private void DragRange(double x, double y, HitTestResult hit)
    {
        if (DragCell(x, y, hit) is not { } cell) return;
        if (cell != _pressCell) _rangeDragged = true;
        Table.SelectRange.DragTo(cell);
    }

    // ---------------- resizing rows ----------------

    // The data row whose height a press at the point changes: the bottom 5px of a data row, or the top 5px of the row
    // below a data row (upstream's "prev" handle). Body and frozen rows.
    private Row? RowResizeTarget(double x, double y)
    {
        if (!Table.Options.ResizableRows) return null;
        var hit = View.HitTest(x, y);
        if (hit.Area is not (HitArea.Cell or HitArea.GroupHeader) || hit.DisplayRow is not { } over) return null;
        var top = RowViewTop(over);
        var bottom = top + View.GetCellHeight(over);
        if (over is Row row && y >= bottom - RowResizeHandle) return row;
        if (y < top + RowResizeHandle)
        {
            var index = View.IndexOf(over);
            if (index > 0 && View.Rows[index - 1] is Row above) return above;
            var frozen = IndexOfFrozen(over);
            if (frozen > 0) return View.FrozenRows[frozen - 1];
        }

        return null;
    }

    private double RowViewTop(DisplayRow row)
    {
        var index = View.IndexOf(row);
        return index >= 0 ? View.GetRowViewTop(index) : View.GetFrozenRowViewTop(Math.Max(0, IndexOfFrozen(row)));
    }

    private int IndexOfFrozen(DisplayRow row)
    {
        for (var i = 0; i < View.FrozenRows.Count; i++)
        {
            if (View.FrozenRows[i] == row) return i;
        }

        return -1;
    }

    // ---------------- moving rows ----------------

    // Upstream MoveRows: a press on a handle cell (a column with rowHandle), or anywhere on the row when there is no
    // handle column, held for checkPeriod (150 ms), starts the drag. Differs from Tabulator: the drag starts on the first
    // move after that (upstream on the timer; nothing shows until the pointer moves either way), and a press on a handle
    // cell starts it on the first move without waiting.
    private bool ShouldStartRowMove(double x, double y)
    {
        var moves = Table.MoveRows;
        if (!moves.IsEnabled || _pressCell is not { } cell || _dragSelectLast is not null || !moves.CanMove(cell.Row)) return false;
        if (!View.BodyRect.Contains(_pressX, _pressY)) return false;
        if (moves.HasHandle) return cell.Column.Definition.RowHandle && (Math.Abs(x - _pressX) > 0 || Math.Abs(y - _pressY) > 0);
        return unchecked(Clock() - _pressTick) >= RowMoveDelay;
    }

    private void StartRowMove(double y)
    {
        var row = _pressCell!.Row;
        if (Ranges) Table.SelectRange.DragTo(_pressCell); // a range drag begun before the row drag ends where it began
        _pending = Pending.RowMove;
        var top = View.GetRowViewTop(View.IndexOf(row));
        View.RowDrag = new RowDragFeedback { Row = row, PointerY = y, OffsetY = _pressY - top };
        Table.RaiseRowMoving(row);
    }

    // Upstream binds mousemove on each row: over the lower half the row goes below it, over the upper half above it.
    // Outside the body the view scrolls one step per move (differs from Tabulator, which does not scroll).
    private void UpdateRowMoveTarget(double x, double y)
    {
        var drag = View.RowDrag!;
        drag.PointerY = y;
        var body = View.BodyRect;
        if (body.IsEmpty) return;
        if (y < body.Y) View.ScrollBy(0, -View.RowHeight);
        else if (y >= body.Bottom) View.ScrollBy(0, View.RowHeight);
        var cy = Math.Max(body.Y + 1, Math.Min(body.Bottom - 1, y));
        var over = View.HitTest(Math.Max(body.X + 1, Math.Min(body.Right - 1, x)), cy);
        if (over.DisplayRow is not { } target || over.Area is not (HitArea.Cell or HitArea.GroupHeader)) return;
        var index = View.IndexOf(target);
        if (index < 0) return; // a frozen row
        if (target == drag.Row)
        {
            drag.Target = null;
            return;
        }

        var top = View.GetRowViewTop(index);
        var after = cy - top > View.GetRowHeight(target) / 2;
        if (Table.MoveRows.ResolveTarget(drag.Row, target, after) is null) return;
        drag.Target = target;
        drag.After = after;
    }

    private void EndRowMove()
    {
        var drag = View.RowDrag;
        View.RowDrag = null;
        View.Invalidate();
        if (drag is null) return;
        if (drag.Target is { } target && Table.MoveRows.ResolveTarget(drag.Row, target, drag.After) is { } to)
        {
            Table.MoveRows.MoveByUser(drag.Row, to.To, to.After);
        }
        else
        {
            Table.RaiseRowMoveCancelled(drag.Row);
        }
    }

    // The cell under the pointer while dragging a range or the fill handle; outside the body, the view scrolls one step
    // and the cell at the nearest edge is used.
    private Cell? DragCell(double x, double y, HitTestResult hit)
    {
        if (hit.Cell is { } cell) return cell;
        var body = View.BodyRect;
        if (body.IsEmpty) return null;
        var dy = y < body.Y ? -View.RowHeight : y >= body.Bottom ? View.RowHeight : 0;
        var dx = x < body.X ? -48 : x >= body.Right ? 48 : 0;
        if (dx != 0 || dy != 0) View.ScrollBy(dx, dy);
        var cx = Math.Max(body.X + 1, Math.Min(body.Right - 1, x));
        var cy = Math.Max(body.Y + 1, Math.Min(body.Bottom - 1, y));
        return View.HitTest(cx, cy).Cell;
    }

    // Over the fill handle of the active range (with SelectableRangeFill), where it is visible.
    private bool IsOnFillHandle(double x, double y, double slop = 2)
    {
        if (Table.SelectRange.FillHandleCell is not { } cell) return false;
        var rect = View.GetCellRect(cell);
        if (rect.IsEmpty || !GridPainter.FillHandleRect(rect).Deflate(-slop, -slop).Contains(x, y)) return false;
        return View.BodyRect.Contains(x, y) || View.FrozenRowsRect.Contains(x, y);
    }

    // A press on a column header with range selection (upstream handleColumnMouseDown). When columns can be moved and
    // the column is already selected whole, the press keeps the selection so that dragging moves the columns.
    // Returns true when the press selected columns, so that dragging selects more columns instead of moving them.
    private bool RangeHeaderPress(Column column, KeyModifiers modifiers)
    {
        if (column.IsGroup) return false;
        var select = Table.SelectRange;
        if (Table.Options.MovableColumns && select.Selecting == RangeSelecting.Column && select.ActiveRange is { } active && active.OccupiesColumn(column))
        {
            return false;
        }

        if (!select.NewColumnSelection(column, (modifiers & KeyModifiers.Shift) != 0, (modifiers & KeyModifiers.Control) != 0)) return false;
        _tabAnchorColumn = null;
        return true;
    }

    private void UpdateHover(HitTestResult hit, double x, double y)
    {
        var hoverRow = hit.Area is HitArea.Cell or HitArea.GroupHeader ? hit.DisplayRow : null;
        var hoverHeader = hit.Area == HitArea.Header ? hit.Column : null;
        var hoverButton = hit.Area == HitArea.FooterButton ? hit.Button : null;
        var changed = hoverRow != View.HoverRow || hoverHeader != View.HoverHeader || hoverButton != View.HoverButton;
        var oldRow = View.HoverRow;
        View.HoverRow = hoverRow;
        View.HoverHeader = hoverHeader;
        View.HoverButton = hoverButton;

        var cursor = Ranges && IsOnFillHandle(x, y) ? GridCursor.Crosshair : RowResizeTarget(x, y) is not null ? GridCursor.ResizeVertical : hit.Area switch
        {
            HitArea.ColumnResizeHandle => GridCursor.ResizeHorizontal,
            HitArea.Header when hit.Column!.IsSortable => GridCursor.Hand,
            HitArea.HeaderMenuButton => GridCursor.Hand,
            HitArea.GroupHeader when Table.Options.GroupToggleOnHeaderClick => GridCursor.Hand,
            HitArea.FooterButton when hit.Button!.Enabled => GridCursor.Hand,
            HitArea.PageSizeSelector => GridCursor.Hand,
            HitArea.Cell when hit.Row is { } r && Table.Selection.IsSelectable(r) => GridCursor.Hand,
            _ => GridCursor.Default,
        };
        _host.SetCursor(cursor);
        if (changed) View.Invalidate();
        if (oldRow != hoverRow) RaiseRowHover(oldRow, hoverRow);
        SetEventHover(hit.Area == HitArea.Cell ? hit.Cell : null, IsHeaderEventArea(hit.Area) ? hit.Column : null);
    }

    private static bool IsHeaderEventArea(HitArea area) =>
        area is HitArea.Header or HitArea.HeaderMenuButton or HitArea.HeaderFilter or HitArea.ColumnResizeHandle;

    // Upstream cellMouseEnter/Leave and headerMouseEnter/Leave: leave is raised before enter.
    private void SetEventHover(Cell? cell, Column? header)
    {
        if (cell != _hoverCell)
        {
            var left = _hoverCell;
            _hoverCell = cell;
            if (left is not null && !left.Row.IsDeleted) Table.RaiseCellMouseLeave(left);
            if (cell is not null) Table.RaiseCellMouseEnter(cell);
        }

        if (header != _hoverEventHeader)
        {
            var left = _hoverEventHeader;
            _hoverEventHeader = header;
            if (left is not null) Table.RaiseHeaderMouseLeave(left);
            if (header is not null) Table.RaiseHeaderMouseEnter(header);
        }
    }

    // Upstream rowMouseEnter / rowMouseLeave for data rows, groupMouseEnter / groupMouseLeave for group headers.
    private void RaiseRowHover(DisplayRow? oldRow, DisplayRow? newRow)
    {
        if (oldRow is Row left && !left.IsDeleted) Table.RaiseRowMouseLeave(left);
        else if (oldRow is GroupRow leftGroup) Table.RaiseGroupMouseLeave(leftGroup);
        if (newRow is Row entered) Table.RaiseRowMouseEnter(entered);
        else if (newRow is GroupRow enteredGroup) Table.RaiseGroupMouseEnter(enteredGroup);
    }

    private void UpdateMoveTarget(double x)
    {
        var from = _pressColumn!;
        var siblings = (from.Parent?.Children ?? Table.Columns.Roots).Where(c => c.Visible && c.Frozen == from.Frozen).ToList();
        _moveTarget = null;
        double indicator = View.GetHeaderRect(from).X;
        foreach (var s in siblings)
        {
            var r = View.GetHeaderRect(s);
            if (x >= r.X && x < r.Right)
            {
                _moveTarget = s;
                _moveAfter = x > r.X + (r.Width / 2);
                indicator = _moveAfter ? r.Right : r.X;
                break;
            }
        }

        if (_moveTarget is null && siblings.Count > 0)
        {
            var lastRect = View.GetHeaderRect(siblings[siblings.Count - 1]);
            var firstRect = View.GetHeaderRect(siblings[0]);
            if (x >= lastRect.Right)
            {
                _moveTarget = siblings[siblings.Count - 1];
                _moveAfter = true;
                indicator = lastRect.Right;
            }
            else if (x < firstRect.X)
            {
                _moveTarget = siblings[0];
                _moveAfter = false;
                indicator = firstRect.X;
            }
        }

        View.ColumnDrag = new ColumnDragFeedback { Column = from, IsResize = false, IndicatorX = indicator, PointerX = x };
    }

    /// <summary>Pointer released.</summary>
    public void PointerUp(double x, double y, PointerButton button, KeyModifiers modifiers)
    {
        if (button == PointerButton.Right)
        {
            var pressed = _contextCell;
            var pressedArea = _contextArea;
            var pressedColumn = _contextColumn;
            var pressedGroup = _contextGroup;
            _contextCell = null;
            _contextColumn = null;
            _contextGroup = null;
            _contextArea = HitArea.None;
            var released = View.HitTest(x, y);
            if (pressed is not null && released.Cell == pressed)
            {
                // Upstream dispatches cell-contextmenu, then row-contextmenu, for the same browser event.
                Table.RaiseCellContextMenu(new CellClickEventArgs(pressed, modifiers));
                Table.RaiseRowContextMenu(new RowClickEventArgs(pressed.Row, pressed, modifiers));
                OpenMenuOrPopup(MenuTrigger.Context, CellTargets(pressed), x, y);
            }
            else if (pressedColumn is not null && IsHeaderArea(pressedArea) && IsHeaderArea(released.Area) && released.Column == pressedColumn)
            {
                Table.RaiseHeaderContextMenu(pressedColumn);
                OpenMenuOrPopup(MenuTrigger.Context, new[] { GridComponent.ForColumn(pressedColumn) }, x, y);
            }
            else if (pressedGroup is not null && pressedArea == HitArea.GroupHeader && released.Group == pressedGroup)
            {
                Table.RaiseGroupContextMenu(pressedGroup);
                OpenMenuOrPopup(MenuTrigger.Context, new[] { GridComponent.ForGroup(pressedGroup) }, x, y);
            }

            return;
        }

        if (button != PointerButton.Left) return;
        var pending = _pending;
        _pending = Pending.None;
        var wasDragSelecting = Table.Selection.EndDragSelect();
        _dragSelectLast = null;
        var hit = View.HitTest(x, y);
        var shift = (modifiers & KeyModifiers.Shift) != 0;
        var ctrl = (modifiers & KeyModifiers.Control) != 0;

        switch (pending)
        {
            case Pending.InCellDrag:
                if (InCell is { Dragging: true } dragged)
                {
                    dragged.Dragging = false;
                    CommitInCell(dragged);
                }

                return;

            case Pending.Fill:
                Table.SelectRange.EndFill();
                return;

            case Pending.RowMove:
                EndRowMove();
                return;

            case Pending.RowResize when _resizeRow is { } resized:
                if (View.RowResizeGuideY is { } guide) resized.Height = Math.Max(MinRowHeight, guide - _resizeRowTop);
                View.RowResizeGuideY = null;
                _resizeRow = null;
                View.Invalidate();
                Table.RaiseRowResized(resized);
                return;

            case Pending.Resize:
                View.ColumnDrag = null;
                if (Ranges && _pressColumn is not null) Table.SelectRange.ColumnResized(_pressColumn);
                View.Invalidate();
                return;

            case Pending.HeaderMove:
                View.ColumnDrag = null;
                if (_moveTarget is not null && _moveTarget != _pressColumn)
                {
                    Table.Columns.MoveColumn(_pressColumn!, _moveTarget, _moveAfter);
                    if (Ranges) Table.SelectRange.ColumnMoved(_pressColumn!);
                }

                _moveTarget = null;
                View.Invalidate();
                return;

            case Pending.Header when hit.Area == HitArea.Header && hit.Column == _pressColumn && !(_rangeHeaderSelect && _rangeDragged):
                var column = _pressColumn!;
                if (column.Definition.Formatter == "rowSelection" && Table.Selection.IsEnabled)
                {
                    // Upstream rowSelection header checkbox: deselect when any row is selected, else select all.
                    // (Comparing with "all selected" never clears when SelectableRowsCheck blocks some rows.)
                    if (Table.Selection.SelectedRows.Count > 0) Table.Selection.DeselectAll();
                    else Table.Selection.SelectAll();
                }
                else if (column.IsSortable)
                {
                    if (!FinishEditor()) return;
                    Table.Sort.HeaderClick(column, shift || ctrl);
                }

                Table.RaiseHeaderClick(new HeaderClickEventArgs(column));
                if (_pressClickCount >= 2) Table.RaiseHeaderDoubleClick(column);
                OpenClickMenuOrPopup(new[] { GridComponent.ForColumn(column) }, x, y);
                return;

            case Pending.HeaderMenuButton when hit.Area == HitArea.HeaderMenuButton && hit.Column == _pressColumn:
                OpenMenuOrPopup(MenuTrigger.HeaderButton, new[] { GridComponent.ForColumn(_pressColumn!) }, x, y);
                return;

            case Pending.Cell when hit.Cell is { } cell && cell == _pressCell:
                OnCellClick(cell, modifiers, wasDragSelecting || (Ranges && (_rangeDragged || shift || ctrl)), shift, ctrl, x, y);
                return;

            case Pending.Group when hit.DisplayRow == _pressRow && _pressRow is GroupRow group:
                // Upstream toggles the group from its own click listener and opens groupClickMenu from group-click: both happen.
                if (Table.Options.GroupToggleOnHeaderClick) group.Toggle();
                Table.RaiseGroupClick(group);
                if (_pressClickCount >= 2) Table.RaiseGroupDoubleClick(group);
                OpenClickMenuOrPopup(new[] { GridComponent.ForGroup(group) }, x, y);
                return;

            case Pending.Button when hit.Button is { } b && b.Text == _pressButton?.Text && b.Page == _pressButton.Page:
                if (b.Enabled && FinishEditor()) Table.Pages.SetPage(b.Page);
                return;
        }
    }

    private void OnCellClick(Cell cell, KeyModifiers modifiers, bool wasDragSelecting, bool shift, bool ctrl, double x, double y)
    {
        var isSelectionColumn = cell.Column.Definition.Formatter == "rowSelection";
        if (isSelectionColumn)
        {
            if (Table.Selection.IsEnabled) Table.Selection.Toggle(cell.Row);
        }
        else if (!wasDragSelecting && Table.Selection.IsEnabled)
        {
            Table.Selection.HandleRowClick(cell.Row, shift, ctrl);
        }

        // Upstream dispatches cell-click, then row-click, for the same browser event. Differs from Tabulator: upstream's
        // editor stops the click when it opens the editor, so neither event fires there; Gridulator raises both first.
        Table.RaiseCellClick(new CellClickEventArgs(cell, modifiers));
        Table.RaiseRowClick(new RowClickEventArgs(cell.Row, cell, modifiers));

        // Differs from Tabulator: upstream opens a click menu and the editor for the same click; Gridulator opens only the menu.
        if (OpenMenuOrPopup(MenuTrigger.Click, CellTargets(cell), x, y)) return;

        // Differs from upstream: with range selection, a Shift or Ctrl click and the end of a drag only change the
        // ranges (upstream the click can also open the editor, which collapses the range to the cell).
        var rangeGesture = Ranges && (wasDragSelecting || cell.Column == Table.SelectRange.RangeRowHeader);
        if (!isSelectionColumn && !rangeGesture && Table.Options.EditTriggerEvent != EditTrigger.DoubleClick && Table.Edit.IsEditable(cell))
        {
            if (BeginEdit(cell, null) && Table.Edit.EditingCell == cell)
            {
                // The editor now covers the cell: a second click lands on it (see EditorPointerDown).
                _clickEditCell = cell;
                _clickEditTick = Clock();
            }

            return;
        }

        if (Table.Format.Format(cell) is TextContent { Url: { } url }) LinkClicked?.Invoke(this, url);
    }

    private void RaiseDoubleClick(Cell cell, KeyModifiers modifiers)
    {
        _doubleClickTick = Clock();
        Table.RaiseCellDoubleClick(new CellClickEventArgs(cell, modifiers));
        Table.RaiseRowDoubleClick(new RowClickEventArgs(cell.Row, cell, modifiers));
    }

    /// <summary>
    /// The left button was pressed on the open cell editor. <paramref name="clickCount"/> is the platform's click count
    /// for the press (2 for the second press of a double click inside the editor); <paramref name="doubleClickTime"/> is
    /// the system double-click time in milliseconds.
    /// <para>
    /// Upstream the editor is an input inside the cell element. Its click, mousedown and mouseup listeners stop
    /// propagation, but dblclick bubbles to the cell, so cellDblClick and rowDblClick fire for a double click on an
    /// editable cell even though the first click opened the editor (and for a double click inside an open editor).
    /// Here the editor is a separate control that receives the second press, so the platform reports it: it counts as
    /// the second click of a double click when the platform says so, or when it comes within the double-click time after
    /// the click that opened this editor (the platform may not count presses on different controls together).
    /// </para>
    /// </summary>
    internal void EditorPointerDown(int clickCount, KeyModifiers modifiers, int doubleClickTime)
    {
        var cell = Table.Edit.EditingCell;
        var now = Clock();
        var afterOpeningClick = _clickEditCell is not null && _clickEditCell == cell && unchecked(now - _clickEditTick) <= doubleClickTime;
        _clickEditCell = null;
        if (cell is null || !(clickCount == 2 || (clickCount <= 1 && afterOpeningClick))) return;

        // A double click raises the events once (the platform may report the same press again as a double click).
        if (_doubleClickTick is { } last && unchecked(now - last) <= doubleClickTime) return;
        RaiseDoubleClick(cell, modifiers);
    }

    // ---------------- menus and popups ----------------

    private static bool IsHeaderArea(HitArea area) => area is HitArea.Header or HitArea.HeaderMenuButton;

    // Upstream dispatches cell-* before row-* for the same event; the cell's menu wins (Menu's nestedMenuBlock).
    private static GridComponent[] CellTargets(Cell cell) => new[] { GridComponent.ForCell(cell), GridComponent.ForRow(cell.Row, cell) };

    // The second click of a double click opens the double-click menu when there is one, otherwise the click menu.
    private void OpenClickMenuOrPopup(GridComponent[] targets, double x, double y)
    {
        if (_pressClickCount >= 2 && OpenMenuOrPopup(MenuTrigger.DoubleClick, targets, x, y)) return;
        OpenMenuOrPopup(MenuTrigger.Click, targets, x, y);
    }

    /// <summary>
    /// Opens the first menu or popup that applies, trying the targets in order and, for each, the menu before the popup.
    /// Differs from Tabulator: upstream can open a cell menu and a row popup (or a menu and a popup) for one click;
    /// Gridulator opens one. An open cell editor is committed first; nothing opens when validation blocks that.
    /// Returns true when something was opened.
    /// </summary>
    internal bool OpenMenuOrPopup(MenuTrigger trigger, IEnumerable<GridComponent> targets, double x, double y)
    {
        foreach (var target in targets)
        {
            if (Table.Menu.Build(target, trigger) is { } menu)
            {
                if (!FinishEditor()) return false;
                ClosePageSizeMenu();
                Table.Menu.OnOpened(menu);
                _host.ShowMenu(menu, x, y);
                return true;
            }

            if (Table.Popup.Build(target, trigger) is { } popup)
            {
                if (!FinishEditor()) return false;
                ClosePageSizeMenu();
                Table.Popup.OnOpened(popup);
                _host.ShowPopup(popup, x, y);
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The context-menu key or Shift+F10: opens the cell (or row) context menu or popup of the focused cell below the
    /// cell. Upstream has no keyboard access to menus; Gridulator adds it.
    /// </summary>
    private bool OpenFocusedCellMenu()
    {
        if (View.FocusedCell is not { } cell || cell.Row.IsDeleted || View.IndexOf(cell.Row) < 0) return false;
        View.ScrollToCell(cell);
        var rect = View.GetCellRect(cell);
        if (rect.IsEmpty) return false;
        return OpenMenuOrPopup(MenuTrigger.Context, CellTargets(cell), rect.X, rect.Bottom);
    }

    /// <summary>The pointer left the control.</summary>
    public void PointerLeave()
    {
        SetEventHover(null, null);
        if (View.HoverRow is null && View.HoverHeader is null && View.HoverButton is null) return;
        var oldRow = View.HoverRow;
        View.HoverRow = null;
        View.HoverHeader = null;
        View.HoverButton = null;
        _host.SetCursor(GridCursor.Default);
        View.Invalidate();
        RaiseRowHover(oldRow, null);
    }

    /// <summary>
    /// Mouse wheel, in notches (positive = towards the end). Shift turns vertical wheel into horizontal.
    /// </summary>
    public void Wheel(double deltaX, double deltaY, KeyModifiers modifiers)
    {
        ClosePageSizeMenu();
        if ((modifiers & KeyModifiers.Shift) != 0 && deltaX == 0)
        {
            deltaX = deltaY;
            deltaY = 0;
        }

        View.ScrollBy(deltaX * 48, deltaY * 3 * View.RowHeight);
    }

    // ---------------- keyboard ----------------

    /// <summary>A key was pressed while the grid (not an editor) had focus. Returns true if handled.</summary>
    public bool KeyDown(GridKey key, KeyModifiers modifiers)
    {
        if (PageSizeMenuKeyDown(key)) return true;
        if (key == GridKey.ContextMenu) return OpenFocusedCellMenu();
        if (InCell is { } inCell && InCellKeyDown(inCell, key, modifiers)) return true;
        if (!Table.Options.Keybindings) return false;
        var ctrl = (modifiers & KeyModifiers.Control) != 0;
        var shift = (modifiers & KeyModifiers.Shift) != 0;

        if (Ranges && RangeKeyDown(key, ctrl, shift, out var rangeHandled)) return rangeHandled;

        if (ctrl)
        {
            switch (key)
            {
                case GridKey.C when Table.Options.Clipboard:
                    Copy();
                    return true;
                case GridKey.V when Table.Options.Clipboard && Table.Options.ClipboardPaste:
                    Paste();
                    return true;
                case GridKey.Z when Table.Options.History:
                    if (shift) Table.History.Redo();
                    else Table.History.Undo();
                    return true;
                case GridKey.Y when Table.Options.History:
                    Table.History.Redo();
                    return true;
                case GridKey.A when Table.Selection.IsEnabled:
                    Table.Selection.SelectAll();
                    return true;
                case GridKey.Home:
                    MoveFocusToRow(0);
                    return true;
                case GridKey.End:
                    MoveFocusToRow(int.MaxValue);
                    return true;
            }
        }

        switch (key)
        {
            case GridKey.Up:
                MoveFocus(0, -1);
                return true;
            case GridKey.Down:
                MoveFocus(0, 1);
                return true;
            case GridKey.Left:
                MoveFocus(-1, 0);
                return true;
            case GridKey.Right:
                MoveFocus(1, 0);
                return true;
            case GridKey.Tab:
                if (MoveFocusLinear(shift ? -1 : 1, editableOnly: false) is not { } tabbed) return false;
                EditOnFocus(tabbed);
                return true;
            case GridKey.PageUp:
                MoveFocus(0, -PageRows());
                return true;
            case GridKey.PageDown:
                MoveFocus(0, PageRows());
                return true;
            case GridKey.Home:
                MoveFocusToColumn(0);
                return true;
            case GridKey.End:
                MoveFocusToColumn(int.MaxValue);
                return true;
            case GridKey.Enter:
            case GridKey.F2:
                if (View.FocusedCell is { } fc && Table.Edit.IsEditable(fc))
                {
                    BeginEdit(fc, null);
                    return true;
                }

                return false;
            case GridKey.Space:
                if (View.FocusedCell is { } sc)
                {
                    if (Table.Edit.IsEditable(sc) && sc.Column.Definition.Editor == "tickCross")
                    {
                        BeginEdit(sc, null);
                        return true;
                    }

                    if (Table.Selection.IsSelectable(sc.Row))
                    {
                        Table.Selection.HandleRowClick(sc.Row, shift, true);
                        return true;
                    }
                }

                return false;
        }

        return false;
    }

    private bool Ranges => Table.SelectRange.IsEnabled;

    // Upstream SelectRange keybindings: arrows move the active range, Shift+arrows extend it, Ctrl+arrows jump to the
    // edge of the filled cells and Ctrl+Shift+arrows extend to there. Tab moves right (Shift+Tab left) and remembers
    // the column it started from: Enter in the editor goes back to it on the next row. Delete and Backspace clear the
    // range with SelectableRangeClearCells. Returns true when the key belongs to range selection.
    private bool RangeKeyDown(GridKey key, bool ctrl, bool shift, out bool handled)
    {
        handled = true;
        var select = Table.SelectRange;
        switch (key)
        {
            case GridKey.Up:
            case GridKey.Down:
            case GridKey.Left:
            case GridKey.Right:
                _tabAnchorColumn = null;
                var dx = key == GridKey.Left ? -1 : key == GridKey.Right ? 1 : 0;
                var dy = key == GridKey.Up ? -1 : key == GridKey.Down ? 1 : 0;
                select.Navigate(dx, dy, jump: ctrl, expand: shift);
                ScrollToRangeEnd();
                return true;
            case GridKey.PageUp:
            case GridKey.PageDown:
                _tabAnchorColumn = null;
                MoveRange(select.ActiveRange is { } pr ? (shift ? pr.EndRow : pr.StartRow) + (key == GridKey.PageUp ? -PageRows() : PageRows()) : 0, null, shift);
                return true;
            case GridKey.Home:
            case GridKey.End:
                _tabAnchorColumn = null;
                if (ctrl) MoveRange(key == GridKey.Home ? 0 : int.MaxValue, null, shift);
                else MoveRange(null, key == GridKey.Home ? 0 : int.MaxValue, shift);
                return true;
            case GridKey.Tab:
                if (select.ActiveRange is not { IsInitialized: true } tr) return handled = false;
                if (!shift) _tabAnchorColumn ??= tr.StartColumn;
                else _tabAnchorColumn = null;
                // Upstream: when the range cannot move, the key is not used and the focus leaves the table.
                handled = select.Navigate(shift ? -1 : 1, 0, jump: false, expand: false);
                if (handled) ScrollToRangeEnd();
                return true;
            case GridKey.Delete:
            case GridKey.Backspace:
                if (!Table.Options.SelectableRangeClearCells || select.ActiveRange is not { IsInitialized: true } cr) return handled = false;
                cr.ClearValues();
                return true;
        }

        return false;
    }

    // Page Up/Down and Home/End: null keeps the row (or column) of the edge being moved.
    private void MoveRange(int? row, int? column, bool expand)
    {
        var select = Table.SelectRange;
        var range = select.ActiveRange;
        if (range is not { IsInitialized: true })
        {
            select.ResetRanges();
            return;
        }

        var r = row ?? (expand ? range.EndRow : range.StartRow);
        var c = column ?? (expand ? range.EndColumn : range.StartColumn);
        select.MoveTo(Math.Max(0, Math.Min(select.RangeRows().Count - 1, r)), c, expand);
        ScrollToRangeEnd();
    }

    private void ScrollToRangeEnd()
    {
        if (Table.SelectRange.ActiveRange?.EndCell is { } end) View.ScrollToCell(end);
        View.Invalidate();
    }

    // Upstream navigateToTabAnchor: after Tab, Enter in the editor goes to the column where the Tab run started, on
    // the next row (Shift+Enter: the row above).
    private void NavigateToTabAnchor(int dy)
    {
        var select = Table.SelectRange;
        if (select.ActiveRange is not { IsInitialized: true } range) return;
        if (_tabAnchorColumn is { } anchor)
        {
            range.Set(range.StartRow, anchor, range.StartRow, anchor);
            _tabAnchorColumn = null;
        }

        select.Navigate(0, dy, jump: false, expand: false);
        ScrollToRangeEnd();
    }

    /// <summary>Printable text typed while the grid had focus: starts editing the focused cell with it.</summary>
    public bool TextInput(string text)
    {
        if (string.IsNullOrEmpty(text) || char.IsControl(text[0])) return false;
        if (View.FocusedCell is not { } cell || !Table.Edit.IsEditable(cell)) return false;
        if (cell.Column.Definition.Editor is "tickCross" or "list" or "star" or "progress") return false;
        return BeginEdit(cell, text);
    }

    /// <summary>Copies to the clipboard: selected rows, else the focused cell, else the configured range.</summary>
    public void Copy()
    {
        string text;
        if (Ranges && Table.SelectRange.ActiveRange is { IsInitialized: true } range) text = Table.Clipboard.CopyRangeText(range);
        else if (Table.Selection.SelectedRows.Count > 0) text = Table.Clipboard.CopyText("selected");
        else if (View.FocusedCell is { } cell) text = Table.Clipboard.CopyCellText(cell);
        else text = Table.Clipboard.CopyText();
        _host.SetClipboardText(text);
    }

    /// <summary>Pastes from the clipboard.</summary>
    public void Paste() => PasteText(_host.GetClipboardText());

    /// <summary>
    /// Pastes text the platform read from the clipboard itself (for platforms whose clipboard is asynchronous,
    /// such as Avalonia). Respects the <c>clipboard</c> / <c>clipboardPaste</c> options.
    /// </summary>
    public void PasteText(string? text)
    {
        if (string.IsNullOrEmpty(text) || !Table.Options.Clipboard || !Table.Options.ClipboardPaste) return;
        Table.Clipboard.Paste(text!, View.FocusedCell);
    }

    // ---------------- editing ----------------

    /// <summary>
    /// Ends the open editor before another action: the platform commits its editor; the star and progress editors drawn
    /// in the cell are cancelled, as upstream cancels them when the cell loses focus. False if validation blocked it.
    /// </summary>
    private bool FinishEditor()
    {
        if (InCell is not null)
        {
            Table.Edit.Cancel();
            View.Invalidate();
            return true;
        }

        return _host.CommitActiveEditor();
    }

    /// <summary>
    /// The grid lost the keyboard focus to something outside it: the star and progress editors are cancelled (upstream
    /// blur). Editors shown as controls handle their own focus.
    /// </summary>
    public void FocusLost()
    {
        if (InCell is null || _pending == Pending.InCellDrag) return;
        Table.Edit.Cancel();
        View.Invalidate();
    }

    // Upstream star editor: a click on star i commits i, a click beside the stars commits 0.
    // Differs from upstream: the progress bar follows a press anywhere in the cell (upstream: only on its 5px handle).
    private void InCellPointerDown(InCellEditor editor, double x)
    {
        var area = GridPainter.ContentArea(View, editor.Request.Cell);
        if (editor.IsStar)
        {
            editor.Value = StarAt(editor, area, x);
            editor.Hover = null;
            CommitInCell(editor);
            return;
        }

        _pending = Pending.InCellDrag;
        editor.Dragging = true;
        SetProgressFrom(editor, area, x);
    }

    private bool InCellPointerMove(double x, double y, bool primaryDown)
    {
        if (InCell is not { } editor) return false;
        var area = GridPainter.ContentArea(View, editor.Request.Cell);
        if (editor.Dragging)
        {
            if (primaryDown) SetProgressFrom(editor, area, x);
            _host.SetCursor(GridCursor.ResizeHorizontal);
            return true;
        }

        if (!area.Contains(x, y))
        {
            if (editor.Hover is not null)
            {
                editor.Hover = null;
                View.Invalidate();
            }

            return false;
        }

        if (editor.IsStar)
        {
            // Upstream: entering a star shows that many, the space beside them shows none.
            var shown = StarAt(editor, area, x);
            if (editor.Hover != shown)
            {
                editor.Hover = shown;
                View.Invalidate();
            }

            _host.SetCursor(GridCursor.Hand);
        }
        else
        {
            _host.SetCursor(GridCursor.ResizeHorizontal);
        }

        return true;
    }

    private int StarAt(InCellEditor editor, GridRect area, double x)
    {
        var first = GridPainter.StarBox(View, editor.Request.Cell.Column, area, editor.StarCount);
        if (x < first.X) return 0;
        var index = (int)Math.Floor((x - first.X) / GridPainter.StarPitch);
        return index < editor.StarCount ? index + 1 : 0;
    }

    private void SetProgressFrom(InCellEditor editor, GridRect area, double x)
    {
        var track = GridPainter.ProgressTrack(View, area);
        var percent = track.Width <= 0 ? 0 : (x - track.X) / track.Width * 100;
        editor.Value = Math.Round(Math.Max(0, Math.Min(100, percent)));
        View.Invalidate();
    }

    private bool InCellKeyDown(InCellEditor editor, GridKey key, KeyModifiers modifiers)
    {
        var cell = editor.Request.Cell;
        switch (key)
        {
            case GridKey.Left:
            case GridKey.Right:
                editor.Step(key == GridKey.Right ? 1 : -1);
                View.Invalidate();
                return true;
            case GridKey.Enter:
                CommitInCell(editor);
                return true;
            case GridKey.Escape:
                CancelEditor();
                View.Invalidate();
                return true;
            case GridKey.Tab:
                // Upstream progress commits on Tab. Differs from upstream: star also commits (upstream loses the value
                // when the focus moves on).
                if (CommitInCell(editor)) EditNext(cell, (modifiers & KeyModifiers.Shift) != 0 ? -1 : 1);
                return true;
            default:
                // Other keys (arrows Up/Down, Page, Home/End) move the focus: the editor is cancelled, as on blur.
                Table.Edit.Cancel();
                View.Invalidate();
                return false;
        }
    }

    private bool CommitInCell(InCellEditor editor)
    {
        var ok = Table.Edit.Commit(editor.Result());
        View.Invalidate();
        return ok;
    }

    /// <summary>Starts editing a cell (tickCross editors toggle immediately instead of opening an editor).</summary>
    public bool BeginEdit(Cell cell, string? typedText)
    {
        if (cell is null) throw new ArgumentNullException(nameof(cell));
        if (!Table.Edit.IsEditable(cell)) return false;
        SetFocusedCell(cell, scroll: true);
        if (cell.Column.Definition.Editor == "tickCross")
        {
            if (!Table.Edit.BeginEdit(cell)) return false;
            // Upstream tickCross editor: flip the checkbox (tristate: checked -> unchecked -> indeterminate -> checked);
            // EditModule maps the state to trueValue / falseValue.
            var next = EditModule.NextTickCrossValue(cell.Column.Definition.EditorParams, cell.Value);
            Table.Edit.Commit(next);
            return true;
        }

        return Table.Edit.BeginEdit(cell, typedText);
    }

    /// <summary>The platform editor committed a value. Returns false if validation blocked it.</summary>
    public bool CommitEditor(object? value, EditorExit exit)
    {
        var cell = Table.Edit.EditingCell;
        if (cell is null) return true;
        if (!Table.Edit.Commit(value)) return false;
        if (Ranges)
        {
            // Range selection disables the editor's own navigation (upstream "edit-nav-disabled"): the keys move the
            // active range instead and no other editor opens.
            switch (exit)
            {
                case EditorExit.Next:
                case EditorExit.Previous:
                    if (exit == EditorExit.Next) _tabAnchorColumn ??= Table.SelectRange.ActiveRange?.StartColumn;
                    else _tabAnchorColumn = null;
                    Table.SelectRange.Navigate(exit == EditorExit.Next ? 1 : -1, 0, jump: false, expand: false);
                    ScrollToRangeEnd();
                    break;
                case EditorExit.Up:
                case EditorExit.Down:
                    _tabAnchorColumn = null;
                    Table.SelectRange.Navigate(0, exit == EditorExit.Up ? -1 : 1, jump: false, expand: false);
                    ScrollToRangeEnd();
                    break;
                case EditorExit.Enter:
                case EditorExit.ShiftEnter:
                    NavigateToTabAnchor(exit == EditorExit.Enter ? 1 : -1);
                    break;
            }

            _host.FocusGrid();
            return true;
        }

        switch (exit)
        {
            case EditorExit.Next:
                EditNext(cell, 1);
                break;
            case EditorExit.Previous:
                EditNext(cell, -1);
                break;
            case EditorExit.Up:
            case EditorExit.Down:
                var target = Neighbour(cell, 0, exit == EditorExit.Up ? -1 : 1);
                if (target is not null && Table.Edit.IsEditable(target)) BeginEdit(target, null);
                else if (target is not null) SetFocusedCell(target, scroll: true);
                break;
        }

        _host.FocusGrid();
        return true;
    }

    /// <summary>The platform editor was cancelled (Escape).</summary>
    public void CancelEditor()
    {
        Table.Edit.Cancel();
        _host.FocusGrid();
    }

    private void EditNext(Cell from, int direction)
    {
        var next = MoveFocusLinear(direction, editableOnly: true, from);
        if (next is not null) BeginEdit(next, null);
    }

    /// <summary>Applies a header filter value typed in the platform's header filter editor.</summary>
    public void SetHeaderFilterValue(Column column, object? value) => Table.Filter.SetHeaderFilterValue(column, value);

    private Column? _headerFilterColumn;
    private object? _headerFilterOriginal;

    /// <summary>
    /// Applies the value of the open header filter editor if it differs from the current one (empty text means no
    /// filter). Used for live filtering, Enter and leaving the editor.
    /// </summary>
    internal void UpdateHeaderFilterValue(Column column, object? value)
    {
        if (value is string s && s.Length == 0) value = null;
        var current = column.HeaderFilterValue;
        if (!JsValue.LooseEquals(value, current) || (value is null) != (current is null)) SetHeaderFilterValue(column, value);
    }

    /// <summary>
    /// Esc in a header filter editor: restores the value the header filter had when the editor was opened, so the
    /// typed text (even if live filtering already applied it) is discarded. The platform then closes the editor
    /// without applying it. Upstream's header filter <c>cancel</c> is a no-op and the browser's search box clears
    /// itself on Esc; Gridulator reverts instead, like Esc in a cell editor.
    /// </summary>
    internal void CancelHeaderFilterEdit(Column column)
    {
        if (column == _headerFilterColumn) UpdateHeaderFilterValue(column, _headerFilterOriginal);
        _headerFilterColumn = null;
        _headerFilterOriginal = null;
    }

    // ---------------- focus navigation ----------------

    /// <summary>Sets the focused cell.</summary>
    public void SetFocusedCell(Cell? cell, bool scroll)
    {
        // With range selection the focused cell is the active cell: moving the focus makes the cell the only range
        // (upstream: starting to edit a cell sets the active range to it).
        if (cell is not null && Ranges) Table.SelectRange.CollapseTo(cell);
        if (View.FocusedCell == cell)
        {
            if (cell is not null && scroll) View.ScrollToCell(cell);
            return;
        }

        View.FocusedCell = cell;
        if (cell is not null && scroll) View.ScrollToCell(cell);
        View.Invalidate();
    }

    /// <summary>
    /// Moves the focus for the platform controls' public <c>FocusedCell</c> property and scrolls the cell into view.
    /// Null removes the focus. An open editor on another cell is committed first; returns false (focus unchanged)
    /// when validation blocks that.
    /// </summary>
    /// <exception cref="ArgumentException">The cell is not shown by this view (another table, a deleted or filtered-out
    /// row, or a hidden column).</exception>
    public bool FocusCell(Cell? cell)
    {
        if (cell is not null && (cell.Table != Table || cell.Row.IsDeleted || !View.IsRowShown(cell.Row) || !Table.Columns.VisibleLeaves.Contains(cell.Column)))
            throw new ArgumentException("The cell is not displayed by this grid.", nameof(cell));
        if (Table.Edit.EditingCell is { } editing && editing != cell && !FinishEditor()) return false;
        var moved = View.FocusedCell != cell;
        SetFocusedCell(cell, scroll: true);
        if (moved && cell is not null) EditOnFocus(cell);
        return true;
    }

    /// <summary>
    /// Upstream <c>editTriggerEvent: "focus"</c> also binds the cell element's focus event: the editor opens whenever the
    /// cell gets focus (a click, the browser's Tab, or code focusing the element), while "click" opens it only on a click.
    /// Here the focus moves to a cell by Tab / Shift+Tab or by <see cref="FocusCell"/> (the controls' FocusedCell). The
    /// arrow keys, Page Up/Down and Home/End move the focus without editing in every mode (upstream they do not move
    /// the focus at all; opening an editor there would trap the keys). tickCross cells are not toggled by focus: they
    /// have no editor here, and toggling is reserved for a click, Enter, F2 or Space.
    /// </summary>
    private void EditOnFocus(Cell cell)
    {
        if (Table.Options.EditTriggerEvent != EditTrigger.Focus || Table.Edit.EditingCell == cell) return;
        if (cell.Column.Definition.Editor == "tickCross" || cell.Column.Definition.Formatter == "rowSelection") return;
        if (Table.Edit.IsEditable(cell)) BeginEdit(cell, null);
    }

    // Keyboard navigation order: the frozen rows (top to bottom), then the data rows of the body.
    // Differs from Tabulator: its navigation (Row.nextDisplayRow) only walks the display rows, so the arrow keys can
    // neither reach nor leave a frozen row; here they move between the frozen rows and the body.
    private List<Row> DataRows() => View.FrozenRows.Concat(View.Rows.OfType<Row>()).ToList();

    private Cell? FirstCell()
    {
        var row = DataRows().FirstOrDefault();
        var col = Table.Columns.VisibleLeaves.Count > 0 ? Table.Columns.VisibleLeaves[0] : null;
        return row is null || col is null ? null : row.GetCell(col);
    }

    private Cell? Neighbour(Cell cell, int dx, int dy)
    {
        var rows = DataRows();
        var cols = Table.Columns.VisibleLeaves;
        var ri = rows.IndexOf(cell.Row);
        var ci = IndexOf(cols, cell.Column);
        if (ri < 0 || ci < 0) return null;
        ri = Math.Max(0, Math.Min(rows.Count - 1, ri + dy));
        ci = Math.Max(0, Math.Min(cols.Count - 1, ci + dx));
        return rows[ri].GetCell(cols[ci]);
    }

    private static int IndexOf(IReadOnlyList<Column> list, Column c)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (list[i] == c) return i;
        }

        return -1;
    }

    private void MoveFocus(int dx, int dy)
    {
        var current = View.FocusedCell;
        if (current is null || current.Row.IsDeleted)
        {
            SetFocusedCell(FirstCell(), scroll: true);
            return;
        }

        var next = Neighbour(current, dx, dy);
        if (next is not null) SetFocusedCell(next, scroll: true);
    }

    private void MoveFocusToRow(int index)
    {
        var rows = DataRows();
        if (rows.Count == 0) return;
        var col = View.FocusedCell?.Column ?? (Table.Columns.VisibleLeaves.Count > 0 ? Table.Columns.VisibleLeaves[0] : null);
        if (col is null) return;
        SetFocusedCell(rows[Math.Max(0, Math.Min(rows.Count - 1, index))].GetCell(col), scroll: true);
    }

    private void MoveFocusToColumn(int index)
    {
        var cols = Table.Columns.VisibleLeaves;
        var row = View.FocusedCell?.Row ?? DataRows().FirstOrDefault();
        if (row is null || cols.Count == 0) return;
        SetFocusedCell(row.GetCell(cols[Math.Max(0, Math.Min(cols.Count - 1, index))]), scroll: true);
    }

    private Cell? MoveFocusLinear(int direction, bool editableOnly, Cell? from = null)
    {
        var rows = DataRows();
        var cols = Table.Columns.VisibleLeaves;
        if (rows.Count == 0 || cols.Count == 0) return null;
        var current = from ?? View.FocusedCell;
        var pos = current is null ? (direction > 0 ? -1 : rows.Count * cols.Count)
            : (rows.IndexOf(current.Row) * cols.Count) + IndexOf(cols, current.Column);
        var total = rows.Count * cols.Count;
        for (var p = pos + direction; p >= 0 && p < total; p += direction)
        {
            var cell = rows[p / cols.Count].GetCell(cols[p % cols.Count]);
            if (editableOnly && !Table.Edit.IsEditable(cell)) continue;
            SetFocusedCell(cell, scroll: true);
            return cell;
        }

        return null;
    }

    private int PageRows() => Math.Max(1, (int)(View.BodyRect.Height / Math.Max(1, View.RowHeight)) - 1);
}
