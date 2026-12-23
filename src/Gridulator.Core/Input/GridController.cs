// Interaction rules ported from Tabulator (MIT): Sort header clicks, ResizeColumns, MoveColumns,
// SelectRow, Edit triggers, GroupRows toggles, Page buttons and Keybindings (src/js/modules/*).
using Gridulator.Data;
using Gridulator.Layout;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.Input;

/// <summary>
/// Turns platform-neutral pointer and keyboard input into table operations. Each platform control
/// forwards its events here, so behaviour is identical everywhere.
/// </summary>
public sealed class GridController
{
    private const double DragThreshold = 4;

    private readonly IGridHost _host;
    private Pending _pending;
    private Column? _pressColumn;
    private double _pressX;
    private double _pressY;
    private Cell? _pressCell;
    private DisplayRow? _pressRow;
    private FooterButton? _pressButton;
    private double _resizeStartWidth;
    private Row? _dragSelectLast;
    private Column? _moveTarget;
    private bool _moveAfter;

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
    }

    /// <summary>The view.</summary>
    public GridView View { get; }

    /// <summary>The table.</summary>
    public GridTable Table => View.Table;

    /// <summary>A cell was clicked.</summary>
    public event EventHandler<CellClickEventArgs>? CellClick;

    /// <summary>A cell was double-clicked.</summary>
    public event EventHandler<CellClickEventArgs>? CellDoubleClick;

    /// <summary>A header was clicked.</summary>
    public event EventHandler<HeaderClickEventArgs>? HeaderClick;

    /// <summary>A link cell was clicked (the platform may open the URL).</summary>
    public event EventHandler<string>? LinkClicked;

    /// <summary>The focused cell changed.</summary>
    public event EventHandler? FocusChanged;

    // ---------------- pointer ----------------

    /// <summary>Pointer pressed.</summary>
    public void PointerDown(double x, double y, PointerButton button, KeyModifiers modifiers, int clickCount)
    {
        _host.FocusGrid();
        if (button != PointerButton.Left) return;
        var hit = View.HitTest(x, y);
        _pending = Pending.None;
        _pressX = x;
        _pressY = y;

        switch (hit.Area)
        {
            case HitArea.ColumnResizeHandle:
                if (clickCount >= 2)
                {
                    // Double-click on a resize handle fits the column to its data (ResizeColumns).
                    var c = hit.Column!;
                    c.WidthFixed = false;
                    Table.Columns.SetWidth(c, ColumnLayout.InitialWidth(Table, c, View.ViewportWidth, View.Measurer));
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
                return;

            case HitArea.HeaderFilter:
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

                if (Table.Edit.EditingCell is not null && Table.Edit.EditingCell != cell && !_host.CommitActiveEditor()) return;
                SetFocusedCell(cell, scroll: true);
                if (clickCount >= 2)
                {
                    CellDoubleClick?.Invoke(this, new CellClickEventArgs(cell, modifiers));
                    if (Table.Options.EditTriggerEvent == EditTrigger.DoubleClick) BeginEdit(cell, null);
                    _pending = Pending.None;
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

    /// <summary>Pointer moved (with or without the primary button held).</summary>
    public void PointerMove(double x, double y, bool primaryDown, KeyModifiers modifiers)
    {
        if (primaryDown && _pending == Pending.Resize && _pressColumn is not null)
        {
            var width = ColumnManager.Clamp(_pressColumn, _resizeStartWidth + (x - _pressX));
            Table.Columns.SetWidth(_pressColumn, width);
            View.ColumnDrag = new ColumnDragFeedback { Column = _pressColumn, IsResize = true, IndicatorX = View.GetColumnViewX(_pressColumn) + _pressColumn.Width };
            _host.SetCursor(GridCursor.ResizeHorizontal);
            View.Invalidate();
            return;
        }

        if (primaryDown && _pending == Pending.Header && _pressColumn is not null && Table.Options.MovableColumns
            && _pressColumn.Definition.Movable && Math.Abs(x - _pressX) > DragThreshold)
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

        if (primaryDown && _dragSelectLast is not null && hit.Row is { } overRow && overRow != _dragSelectLast)
        {
            Table.Selection.DragSelectLeave(_dragSelectLast);
            Table.Selection.DragSelectEnter(overRow);
            _dragSelectLast = overRow;
        }

        UpdateHover(hit);
    }

    private void UpdateHover(HitTestResult hit)
    {
        var hoverRow = hit.Area is HitArea.Cell or HitArea.GroupHeader ? hit.DisplayRow : null;
        var hoverHeader = hit.Area == HitArea.Header ? hit.Column : null;
        var hoverButton = hit.Area == HitArea.FooterButton ? hit.Button : null;
        var changed = hoverRow != View.HoverRow || hoverHeader != View.HoverHeader || hoverButton != View.HoverButton;
        View.HoverRow = hoverRow;
        View.HoverHeader = hoverHeader;
        View.HoverButton = hoverButton;

        var cursor = hit.Area switch
        {
            HitArea.ColumnResizeHandle => GridCursor.ResizeHorizontal,
            HitArea.Header when hit.Column!.IsSortable => GridCursor.Hand,
            HitArea.GroupHeader when Table.Options.GroupToggleOnHeaderClick => GridCursor.Hand,
            HitArea.FooterButton when hit.Button!.Enabled => GridCursor.Hand,
            HitArea.Cell when hit.Row is { } r && Table.Selection.IsSelectable(r) => GridCursor.Hand,
            _ => GridCursor.Default,
        };
        _host.SetCursor(cursor);
        if (changed) View.Invalidate();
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
            case Pending.Resize:
                View.ColumnDrag = null;
                View.Invalidate();
                return;

            case Pending.HeaderMove:
                View.ColumnDrag = null;
                if (_moveTarget is not null && _moveTarget != _pressColumn) Table.Columns.MoveColumn(_pressColumn!, _moveTarget, _moveAfter);
                _moveTarget = null;
                View.Invalidate();
                return;

            case Pending.Header when hit.Area == HitArea.Header && hit.Column == _pressColumn:
                var column = _pressColumn!;
                if (column.Definition.Formatter == "rowSelection" && Table.Selection.IsEnabled)
                {
                    if (Table.Selection.HeaderCheckState() == true) Table.Selection.DeselectAll();
                    else Table.Selection.SelectAll();
                }
                else if (column.IsSortable)
                {
                    if (!_host.CommitActiveEditor()) return;
                    Table.Sort.HeaderClick(column, shift || ctrl);
                }

                HeaderClick?.Invoke(this, new HeaderClickEventArgs(column));
                return;

            case Pending.Cell when hit.Cell is { } cell && cell == _pressCell:
                OnCellClick(cell, modifiers, wasDragSelecting, shift, ctrl);
                return;

            case Pending.Group when hit.DisplayRow == _pressRow && _pressRow is GroupRow group:
                if (Table.Options.GroupToggleOnHeaderClick) group.Toggle();
                return;

            case Pending.Button when hit.Button is { } b && b.Text == _pressButton?.Text && b.Page == _pressButton.Page:
                if (b.Enabled && _host.CommitActiveEditor()) Table.Pages.SetPage(b.Page);
                return;
        }
    }

    private void OnCellClick(Cell cell, KeyModifiers modifiers, bool wasDragSelecting, bool shift, bool ctrl)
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

        CellClick?.Invoke(this, new CellClickEventArgs(cell, modifiers));

        if (!isSelectionColumn && Table.Options.EditTriggerEvent != EditTrigger.DoubleClick && Table.Edit.IsEditable(cell))
        {
            BeginEdit(cell, null);
            return;
        }

        if (Table.Format.Format(cell) is TextContent { Url: { } url }) LinkClicked?.Invoke(this, url);
    }

    /// <summary>The pointer left the control.</summary>
    public void PointerLeave()
    {
        if (View.HoverRow is null && View.HoverHeader is null && View.HoverButton is null) return;
        View.HoverRow = null;
        View.HoverHeader = null;
        View.HoverButton = null;
        _host.SetCursor(GridCursor.Default);
        View.Invalidate();
    }

    /// <summary>
    /// Mouse wheel, in notches (positive = towards the end). Shift turns vertical wheel into horizontal.
    /// </summary>
    public void Wheel(double deltaX, double deltaY, KeyModifiers modifiers)
    {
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
        if (!Table.Options.Keybindings) return false;
        var ctrl = (modifiers & KeyModifiers.Control) != 0;
        var shift = (modifiers & KeyModifiers.Shift) != 0;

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
                return MoveFocusLinear(shift ? -1 : 1, editableOnly: false) is not null;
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

    /// <summary>Printable text typed while the grid had focus: starts editing the focused cell with it.</summary>
    public bool TextInput(string text)
    {
        if (string.IsNullOrEmpty(text) || char.IsControl(text[0])) return false;
        if (View.FocusedCell is not { } cell || !Table.Edit.IsEditable(cell)) return false;
        if (cell.Column.Definition.Editor is "tickCross" or "list" or "star") return false;
        return BeginEdit(cell, text);
    }

    /// <summary>Copies to the clipboard: selected rows, else the focused cell, else the configured range.</summary>
    public void Copy()
    {
        string text;
        if (Table.Selection.SelectedRows.Count > 0) text = Table.Clipboard.CopyText("selected");
        else if (View.FocusedCell is { } cell) text = Table.Clipboard.CellText(cell);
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

    /// <summary>Starts editing a cell (tickCross editors toggle immediately instead of opening an editor).</summary>
    public bool BeginEdit(Cell cell, string? typedText)
    {
        if (cell is null) throw new ArgumentNullException(nameof(cell));
        if (!Table.Edit.IsEditable(cell)) return false;
        SetFocusedCell(cell, scroll: true);
        if (cell.Column.Definition.Editor == "tickCross")
        {
            if (!Table.Edit.BeginEdit(cell)) return false;
            var p = cell.Column.Definition.EditorParams;
            object? next;
            if (p is not null && p.ContainsKey("trueValue"))
                next = Equals(cell.Value, p["trueValue"]) ? p.Get<object>("falseValue") : p["trueValue"];
            else
                next = !JsValue.IsTruthy(cell.Value);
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
        View.FocusedCell = from;
        var next = MoveFocusLinear(direction, editableOnly: true);
        if (next is not null) BeginEdit(next, null);
    }

    /// <summary>Applies a header filter value typed in the platform's header filter editor.</summary>
    public void SetHeaderFilterValue(Column column, object? value) => Table.Filter.SetHeaderFilterValue(column, value);

    // ---------------- focus navigation ----------------

    /// <summary>Sets the focused cell.</summary>
    public void SetFocusedCell(Cell? cell, bool scroll)
    {
        if (View.FocusedCell == cell)
        {
            if (cell is not null && scroll) View.ScrollToCell(cell);
            return;
        }

        View.FocusedCell = cell;
        if (cell is not null && scroll) View.ScrollToCell(cell);
        FocusChanged?.Invoke(this, EventArgs.Empty);
        View.Invalidate();
    }

    private List<Row> DataRows() => View.Rows.OfType<Row>().ToList();

    private Cell? FirstCell()
    {
        var row = View.Rows.OfType<Row>().FirstOrDefault();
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
        var row = View.FocusedCell?.Row ?? View.Rows.OfType<Row>().FirstOrDefault();
        if (row is null || cols.Count == 0) return;
        SetFocusedCell(row.GetCell(cols[Math.Max(0, Math.Min(cols.Count - 1, index))]), scroll: true);
    }

    private Cell? MoveFocusLinear(int direction, bool editableOnly)
    {
        var rows = DataRows();
        var cols = Table.Columns.VisibleLeaves;
        if (rows.Count == 0 || cols.Count == 0) return null;
        var current = View.FocusedCell;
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
