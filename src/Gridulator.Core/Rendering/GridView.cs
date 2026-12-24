// Geometry and virtualization replacing Tabulator's DOM renderers
// (src/js/core/rendering/renderers/VirtualDomVertical.js / BasicHorizontal.js).
using System.Globalization;
using Gridulator.Layout;
using Gridulator.Modules;

namespace Gridulator.Rendering;

/// <summary>Where a row should end up when scrolled to (Tabulator <c>scrollToRowPosition</c>).</summary>
public enum ScrollPosition
{
    /// <summary>Only scroll if needed, minimally.</summary>
    Nearest,

    /// <summary>Row at the top.</summary>
    Top,

    /// <summary>Row in the middle.</summary>
    Center,

    /// <summary>Row at the bottom.</summary>
    Bottom,
}

/// <summary>Part of the grid under a point.</summary>
internal enum HitArea
{
    /// <summary>Outside anything interactive.</summary>
    None,

    /// <summary>A column header (title area).</summary>
    Header,

    /// <summary>A column header's filter box.</summary>
    HeaderFilter,

    /// <summary>The resize handle at a column header's right edge.</summary>
    ColumnResizeHandle,

    /// <summary>A data cell.</summary>
    Cell,

    /// <summary>A group header row.</summary>
    GroupHeader,

    /// <summary>A calculation cell.</summary>
    CalcCell,

    /// <summary>A footer button.</summary>
    FooterButton,

    /// <summary>The footer outside buttons.</summary>
    Footer,

    /// <summary>The body below the last row.</summary>
    EmptyBody,
}

/// <summary>Result of <see cref="GridView.HitTest"/>.</summary>
internal sealed class HitTestResult
{
    internal HitTestResult(HitArea area) => Area = area;

    /// <summary>The area.</summary>
    public HitArea Area { get; internal set; }

    /// <summary>The column, for header/cell/calc hits.</summary>
    public Column? Column { get; internal set; }

    /// <summary>The display row, for body hits.</summary>
    public DisplayRow? DisplayRow { get; internal set; }

    /// <summary>The data row, for cell hits.</summary>
    public Row? Row => DisplayRow as Row;

    /// <summary>The cell, for cell hits.</summary>
    public Cell? Cell => Row is not null && Column is not null && Area == HitArea.Cell ? Row.GetCell(Column) : null;

    /// <summary>The group, for group header hits.</summary>
    public GroupRow? Group => DisplayRow as GroupRow;

    /// <summary>The footer button, for footer button hits.</summary>
    public FooterButton? Button { get; internal set; }

    /// <summary>Bounds of the hit element in view coordinates.</summary>
    public GridRect Bounds { get; internal set; }
}

/// <summary>A pagination button in the footer.</summary>
internal sealed class FooterButton
{
    internal FooterButton(string text, int page, bool enabled, bool active, string? tooltip)
    {
        Text = text;
        Page = page;
        Enabled = enabled;
        Active = active;
        Tooltip = tooltip;
    }

    /// <summary>Label.</summary>
    public string Text { get; }

    /// <summary>Page to go to.</summary>
    public int Page { get; }

    /// <summary>False when the button does nothing (first/prev on page 1).</summary>
    public bool Enabled { get; }

    /// <summary>True for the current page.</summary>
    public bool Active { get; }

    /// <summary>Tooltip text.</summary>
    public string? Tooltip { get; }

    /// <summary>Bounds in view coordinates.</summary>
    public GridRect Bounds { get; internal set; }
}

/// <summary>An in-progress column drag shown by the painter.</summary>
internal sealed class ColumnDragFeedback
{
    /// <summary>The column being moved or resized.</summary>
    public Column Column { get; internal set; } = null!;

    /// <summary>True when resizing, false when moving.</summary>
    public bool IsResize { get; internal set; }

    /// <summary>For moves: x of the drop indicator; for resizes: x of the guide line.</summary>
    public double IndicatorX { get; internal set; }

    /// <summary>For moves: pointer x (the dragged header follows it).</summary>
    public double PointerX { get; internal set; }
}

/// <summary>
/// View state of a grid: viewport, scroll offsets, metrics, virtualization and hit testing.
/// Platform controls own one, feed it size/scroll/measurer, and paint it with <see cref="GridPainter"/>.
/// </summary>
internal sealed class GridView
{
    private readonly Dictionary<DisplayRow, int> _rowIndex = new();
    private IReadOnlyList<DisplayRow> _rows = Array.Empty<DisplayRow>();
    private double[] _offsets = { 0 };
    private readonly Dictionary<Column, double> _columnX = new();
    private bool _rowsDirty = true;
    private bool _columnsDirty = true;
    private bool _columnLayoutDirty = true;
    private bool _columnLayoutForced = true;
    private double _lastLayoutWidth = -1;
    private List<FooterButton> _footerButtons = new();

    /// <summary>Creates a view over a table.</summary>
    public GridView(GridTable table)
    {
        Table = table ?? throw new ArgumentNullException(nameof(table));
        Table.Invalidated += (_, e) => OnInvalidated(e.Kind);
    }

    /// <summary>The table.</summary>
    public GridTable Table { get; }

    /// <summary>The theme (from the table).</summary>
    public GridTheme Theme => Table.Theme;

    /// <summary>Text measurer (set by the platform; also assigned to the table).</summary>
    public ITextMeasurer Measurer
    {
        get => Table.TextMeasurer;
        set
        {
            Table.TextMeasurer = value;
            _columnLayoutDirty = true;
            _columnLayoutForced = true;
            _rowsDirty = true;
        }
    }

    /// <summary>Raised when the view must be repainted.</summary>
    public event EventHandler? RenderRequested;

    /// <summary>Raised when scroll ranges or offsets changed (update scrollbars).</summary>
    public event EventHandler? ScrollChanged;

    // ---- viewport ----

    /// <summary>Width of the drawing area (excluding platform scrollbars).</summary>
    public double ViewportWidth { get; private set; }

    /// <summary>Height of the drawing area (excluding platform scrollbars).</summary>
    public double ViewportHeight { get; private set; }

    /// <summary>Horizontal scroll offset of the non-frozen columns.</summary>
    public double ScrollX { get; private set; }

    /// <summary>Vertical scroll offset of the body.</summary>
    public double ScrollY { get; private set; }

    /// <summary>Largest valid <see cref="ScrollX"/>.</summary>
    public double MaxScrollX { get; private set; }

    /// <summary>Largest valid <see cref="ScrollY"/>.</summary>
    public double MaxScrollY { get; private set; }

    // ---- metrics ----

    /// <summary>Height of one header row.</summary>
    public double HeaderRowHeight { get; private set; }

    /// <summary>Height of the header filter strip (0 when no column has a header filter).</summary>
    public double HeaderFilterHeight { get; private set; }

    /// <summary>Total header height.</summary>
    public double HeaderHeight { get; private set; }

    /// <summary>Default data row height.</summary>
    public double RowHeight { get; private set; }

    /// <summary>Group header row height.</summary>
    public double GroupRowHeight { get; private set; }

    /// <summary>Table-level top calc row height (0 if none).</summary>
    public double TopCalcHeight { get; private set; }

    /// <summary>Table-level bottom calc row height (0 if none).</summary>
    public double BottomCalcHeight { get; private set; }

    /// <summary>Footer height (0 if none).</summary>
    public double FooterHeight { get; private set; }

    /// <summary>Width of left-frozen columns.</summary>
    public double FrozenLeftWidth { get; private set; }

    /// <summary>Width of right-frozen columns.</summary>
    public double FrozenRightWidth { get; private set; }

    /// <summary>Total width of non-frozen columns.</summary>
    public double ScrollableWidth { get; private set; }

    /// <summary>Total width of all visible columns.</summary>
    public double ContentWidth => FrozenLeftWidth + ScrollableWidth + FrozenRightWidth;

    /// <summary>Total height of all display rows.</summary>
    public double ContentHeight => _offsets[_offsets.Length - 1];

    /// <summary>Header area.</summary>
    public GridRect HeaderRect => new(0, 0, ViewportWidth, HeaderHeight);

    /// <summary>Top calc area.</summary>
    public GridRect TopCalcRect => new(0, HeaderHeight, ViewportWidth, TopCalcHeight);

    /// <summary>Body area (scrolling rows).</summary>
    public GridRect BodyRect => new(0, HeaderHeight + TopCalcHeight, ViewportWidth, ViewportHeight - HeaderHeight - TopCalcHeight - BottomCalcHeight - FooterHeight);

    /// <summary>Bottom calc area.</summary>
    public GridRect BottomCalcRect => new(0, ViewportHeight - FooterHeight - BottomCalcHeight, ViewportWidth, BottomCalcHeight);

    /// <summary>Footer area.</summary>
    public GridRect FooterRect => new(0, ViewportHeight - FooterHeight, ViewportWidth, FooterHeight);

    /// <summary>Preferred size for "fitDataTable" style hosts: columns plus chrome.</summary>
    public double PreferredWidth => ContentWidth;

    /// <summary>Display rows as last laid out.</summary>
    public IReadOnlyList<DisplayRow> Rows => _rows;

    /// <summary>Footer buttons as last laid out.</summary>
    public IReadOnlyList<FooterButton> FooterButtons => _footerButtons;

    /// <summary>Footer counter text, if any.</summary>
    public string? FooterCounterText { get; private set; }

    // ---- interaction state (written by the controller, read by the painter) ----

    /// <summary>Row under the pointer.</summary>
    public DisplayRow? HoverRow { get; internal set; }

    /// <summary>Header under the pointer.</summary>
    public Column? HoverHeader { get; internal set; }

    /// <summary>Footer button under the pointer.</summary>
    public FooterButton? HoverButton { get; internal set; }

    /// <summary>The focused cell (keyboard navigation target).</summary>
    public Cell? FocusedCell { get; internal set; }

    /// <summary>Column move/resize feedback, if dragging.</summary>
    public ColumnDragFeedback? ColumnDrag { get; internal set; }

    /// <summary>True while the control has keyboard focus (focus outline is drawn only then).</summary>
    public bool HasFocus { get; set; } = true;

    // ---- updates ----

    /// <summary>Sets the drawing area size.</summary>
    public void SetViewport(double width, double height)
    {
        if (width == ViewportWidth && height == ViewportHeight) return;
        var widthChanged = width != ViewportWidth;
        ViewportWidth = Math.Max(0, width);
        ViewportHeight = Math.Max(0, height);
        if (widthChanged && Table.Options.Layout is LayoutMode.FitColumns or LayoutMode.FitDataStretch) _columnLayoutDirty = true;
        _columnsDirty = true;
        Update();
        RenderRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Scrolls to absolute offsets (clamped).</summary>
    public void SetScroll(double x, double y)
    {
        Update();
        x = Math.Max(0, Math.Min(MaxScrollX, x));
        y = Math.Max(0, Math.Min(MaxScrollY, y));
        if (x == ScrollX && y == ScrollY) return;
        ScrollX = x;
        ScrollY = y;
        _columnsDirty = true;
        Update();
        ScrollChanged?.Invoke(this, EventArgs.Empty);
        RenderRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Scrolls by a delta.</summary>
    public void ScrollBy(double dx, double dy) => SetScroll(ScrollX + dx, ScrollY + dy);

    /// <summary>Requests a repaint.</summary>
    public void Invalidate() => RenderRequested?.Invoke(this, EventArgs.Empty);

    private void OnInvalidated(InvalidationKind kind)
    {
        if ((kind & InvalidationKind.Rows) != 0) _rowsDirty = true;
        if ((kind & InvalidationKind.Layout) != 0)
        {
            _columnsDirty = true;
            _rowsDirty = true;
        }

        if ((kind & InvalidationKind.ColumnLayout) != 0)
        {
            _columnLayoutDirty = true;
            _columnLayoutForced = true;
        }

        if (FocusedCell is { } f && (f.Row.IsDeleted || !Table.Columns.VisibleLeaves.Contains(f.Column))) FocusedCell = null;
        if (HoverRow is Row hr && hr.IsDeleted) HoverRow = null;

        var oldMaxX = MaxScrollX;
        var oldMaxY = MaxScrollY;
        Update();
        if (oldMaxX != MaxScrollX || oldMaxY != MaxScrollY) ScrollChanged?.Invoke(this, EventArgs.Empty);
        RenderRequested?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Recomputes everything that is out of date. Cheap when nothing changed.</summary>
    public void Update()
    {
        var measurer = Measurer;
        var theme = Theme;

        if (_rowsDirty || _columnLayoutDirty)
        {
            HeaderRowHeight = Math.Ceiling(measurer.LineHeight(theme.HeaderFont) + (2 * theme.HeaderPadding) + 4);
            HeaderFilterHeight = Table.Columns.VisibleLeaves.Any(FilterModule.HasHeaderFilter) ? theme.HeaderFilterHeight : 0;
            HeaderHeight = Table.Options.HeaderVisible ? (Table.Columns.HeaderDepth * HeaderRowHeight) + HeaderFilterHeight : 0;
            RowHeight = Table.Options.RowHeight ?? Math.Ceiling(measurer.LineHeight(theme.CellFont) + (2 * theme.CellPaddingY) + 1);
            GroupRowHeight = Math.Ceiling(measurer.LineHeight(theme.CellFont) + 12);
            TopCalcHeight = Table.Calcs.TopRow is not null ? RowHeight : 0;
            BottomCalcHeight = Table.Calcs.BottomRow is not null ? RowHeight : 0;
            FooterHeight = Table.Pages.IsEnabled ? theme.FooterHeight : 0;
        }

        if (_columnLayoutDirty && ViewportWidth > 0)
        {
            var width = ViewportWidth;
            if (_columnLayoutForced || width != _lastLayoutWidth || Table.Options.Layout is LayoutMode.FitColumns or LayoutMode.FitDataStretch)
            {
                ColumnLayout.Apply(Table, width, measurer, _columnLayoutForced);
            }

            _lastLayoutWidth = width;
            _columnLayoutDirty = false;
            _columnLayoutForced = false;
            _columnsDirty = true;
        }

        if (_rowsDirty)
        {
            _rows = Table.RowManager.DisplayRows;
            _rowIndex.Clear();
            _offsets = new double[_rows.Count + 1];
            double y = 0;
            for (var i = 0; i < _rows.Count; i++)
            {
                _rowIndex[_rows[i]] = i;
                _offsets[i] = y;
                y += GetRowHeight(_rows[i]);
            }

            _offsets[_rows.Count] = y;
            _rowsDirty = false;
            _columnsDirty = true;
        }

        if (_columnsDirty)
        {
            _columnX.Clear();
            double left = 0, normal = 0, right = 0;
            foreach (var c in Table.Columns.VisibleLeaves)
            {
                switch (c.Frozen)
                {
                    case FrozenSide.Left:
                        _columnX[c] = left;
                        left += c.Width;
                        break;
                    case FrozenSide.Right:
                        _columnX[c] = right;
                        right += c.Width;
                        break;
                    default:
                        _columnX[c] = normal;
                        normal += c.Width;
                        break;
                }
            }

            FrozenLeftWidth = left;
            FrozenRightWidth = right;
            ScrollableWidth = normal;
            MaxScrollX = Math.Max(0, normal - Math.Max(0, ViewportWidth - left - right));
            MaxScrollY = Math.Max(0, ContentHeight - BodyRect.Height);
            ScrollX = Math.Max(0, Math.Min(ScrollX, MaxScrollX));
            ScrollY = Math.Max(0, Math.Min(ScrollY, MaxScrollY));
            LayoutFooter();
            _columnsDirty = false;
        }
    }

    /// <summary>Height of a display row.</summary>
    public double GetRowHeight(DisplayRow row) => row switch
    {
        null => 0,
        { Height: { } h } => h,
        GroupRow => GroupRowHeight,
        _ => RowHeight,
    };

    // ---- rows ----

    /// <summary>Index of a display row, or -1.</summary>
    public int IndexOf(DisplayRow row) => row is not null && _rowIndex.TryGetValue(row, out var i) ? i : -1;

    /// <summary>Top of a row in content coordinates.</summary>
    public double GetRowOffset(int index) => _offsets[Math.Max(0, Math.Min(index, _offsets.Length - 1))];

    /// <summary>Top of a row in view coordinates.</summary>
    public double GetRowViewTop(int index) => BodyRect.Y + GetRowOffset(index) - ScrollY;

    /// <summary>Index of the row at a content y, or -1.</summary>
    public int RowIndexAtOffset(double y)
    {
        if (_rows.Count == 0 || y < 0 || y >= ContentHeight) return -1;
        int lo = 0, hi = _rows.Count - 1;
        while (lo < hi)
        {
            var mid = (lo + hi + 1) / 2;
            if (_offsets[mid] <= y) lo = mid;
            else hi = mid - 1;
        }

        return lo;
    }

    /// <summary>First and last display row index intersecting the body (inclusive), plus the buffer option.</summary>
    public (int First, int Last) VisibleRowRange()
    {
        if (_rows.Count == 0) return (0, -1);
        var first = RowIndexAtOffset(ScrollY);
        if (first < 0) first = 0;
        var last = RowIndexAtOffset(Math.Min(ContentHeight - 0.001, ScrollY + BodyRect.Height));
        if (last < 0) last = _rows.Count - 1;
        var buffer = Table.Options.RenderVerticalBuffer;
        return (Math.Max(0, first - buffer), Math.Min(_rows.Count - 1, last + buffer));
    }

    // ---- columns ----

    /// <summary>Left of a leaf column in view coordinates.</summary>
    public double GetColumnViewX(Column column)
    {
        if (column is null || !_columnX.TryGetValue(column, out var x)) return double.NaN;
        return column.Frozen switch
        {
            FrozenSide.Left => x,
            FrozenSide.Right => RightFrozenStart + x,
            _ => FrozenLeftWidth + x - ScrollX,
        };
    }

    /// <summary>Where right-frozen columns start (they follow the last column when the table is narrower than the view).</summary>
    public double RightFrozenStart => Math.Min(ViewportWidth - FrozenRightWidth, FrozenLeftWidth + ScrollableWidth - ScrollX);

    /// <summary>Horizontal clip of the scrolling (non-frozen) section.</summary>
    public GridRect ScrollingClip(double y, double height) =>
        new(FrozenLeftWidth, y, Math.Max(0, RightFrozenStart - FrozenLeftWidth), height);

    /// <summary>Bounds of a header cell (leaf or group) in view coordinates, including the filter strip for leaves.</summary>
    public GridRect GetHeaderRect(Column column)
    {
        if (column is null) throw new ArgumentNullException(nameof(column));
        var leaves = column.GetLeaves().Where(l => l.Visible).ToList();
        if (leaves.Count == 0) return default;
        var x = GetColumnViewX(leaves[0]);
        var w = leaves.Sum(l => l.Width);
        var top = column.Level * HeaderRowHeight;
        var height = column.IsGroup ? HeaderRowHeight : HeaderHeight - top;
        return new GridRect(x, top, w, height);
    }

    /// <summary>Bounds of the header filter box of a column.</summary>
    public GridRect GetHeaderFilterRect(Column column)
    {
        var r = GetHeaderRect(column);
        return new GridRect(r.X + 3, HeaderHeight - HeaderFilterHeight + 1, r.Width - 6, HeaderFilterHeight - 5);
    }

    /// <summary>Bounds of a cell in view coordinates (empty if its row is not laid out).</summary>
    public GridRect GetCellRect(Cell cell)
    {
        if (cell is null) throw new ArgumentNullException(nameof(cell));
        var i = IndexOf(cell.Row);
        if (i < 0) return default;
        return new GridRect(GetColumnViewX(cell.Column), GetRowViewTop(i), cell.Column.Width, GetRowHeight(cell.Row));
    }

    /// <summary>A cell's content area: the cell minus padding and its right border (what formatters draw into).</summary>
    public GridRect GetContentRect(GridRect cellRect) =>
        new(cellRect.X + Theme.CellPaddingX, cellRect.Y + Theme.CellPaddingY,
            cellRect.Width - (2 * Theme.CellPaddingX) - 1, cellRect.Height - (2 * Theme.CellPaddingY));

    /// <summary>Bounds of a data tree expand/collapse control in view coordinates (empty if the cell has none).</summary>
    public GridRect GetTreeControlRect(Cell cell)
    {
        if (cell is null || !Table.DataTree.IsEnabled || cell.Column != Table.DataTree.ElementColumn) return default;
        var rect = GetCellRect(cell);
        return rect.IsEmpty ? default : Table.DataTree.ControlRect(cell.Row, GetContentRect(rect));
    }

    /// <summary>The visible clip for a column's cells in the body (frozen columns are not clipped by scrolling).</summary>
    public GridRect GetColumnClip(Column column, GridRect area) => column.Frozen switch
    {
        FrozenSide.None => area.Intersect(ScrollingClip(area.Y, area.Height)),
        _ => area,
    };

    // ---- scrolling to targets ----

    /// <summary>Scrolls a row into view (Tabulator <c>scrollToRow</c>).</summary>
    public void ScrollToRow(DisplayRow row, ScrollPosition position = ScrollPosition.Nearest)
    {
        Update();
        var i = IndexOf(row);
        if (i < 0) return;
        var top = GetRowOffset(i);
        var h = GetRowHeight(row);
        var body = BodyRect.Height;
        double y = position switch
        {
            ScrollPosition.Top => top,
            ScrollPosition.Center => top - ((body - h) / 2),
            ScrollPosition.Bottom => top + h - body,
            _ => top < ScrollY ? top : top + h > ScrollY + body ? top + h - body : ScrollY,
        };
        SetScroll(ScrollX, y);
    }

    /// <summary>Scrolls a column into view (Tabulator <c>scrollToColumn</c>).</summary>
    public void ScrollToColumn(Column column)
    {
        Update();
        if (column is null || column.Frozen != FrozenSide.None || !_columnX.TryGetValue(column, out var x)) return;
        var visible = Math.Max(0, RightFrozenStart - FrozenLeftWidth);
        if (RightFrozenStart >= ViewportWidth - FrozenRightWidth) visible = ViewportWidth - FrozenLeftWidth - FrozenRightWidth;
        var target = ScrollX;
        if (x < ScrollX) target = x;
        else if (x + column.Width > ScrollX + visible) target = x + column.Width - visible;
        SetScroll(target, ScrollY);
    }

    /// <summary>Scrolls a cell into view.</summary>
    public void ScrollToCell(Cell cell)
    {
        if (cell is null) return;
        ScrollToRow(cell.Row);
        ScrollToColumn(cell.Column);
    }

    // ---- hit testing ----

    /// <summary>Finds what is under a point (view coordinates).</summary>
    public HitTestResult HitTest(double x, double y)
    {
        Update();
        if (x < 0 || y < 0 || x >= ViewportWidth || y >= ViewportHeight) return new HitTestResult(HitArea.None);

        if (y < HeaderHeight) return HitHeader(x, y);

        if (FooterHeight > 0 && y >= FooterRect.Y)
        {
            foreach (var b in _footerButtons)
            {
                if (b.Bounds.Contains(x, y)) return new HitTestResult(HitArea.FooterButton) { Button = b, Bounds = b.Bounds };
            }

            return new HitTestResult(HitArea.Footer) { Bounds = FooterRect };
        }

        var column = ColumnAt(x);
        if (TopCalcHeight > 0 && TopCalcRect.Contains(x, y))
            return new HitTestResult(HitArea.CalcCell) { Column = column, DisplayRow = Table.Calcs.TopRow, Bounds = TopCalcRect };
        if (BottomCalcHeight > 0 && BottomCalcRect.Contains(x, y))
            return new HitTestResult(HitArea.CalcCell) { Column = column, DisplayRow = Table.Calcs.BottomRow, Bounds = BottomCalcRect };

        var index = RowIndexAtOffset(y - BodyRect.Y + ScrollY);
        if (index < 0) return new HitTestResult(HitArea.EmptyBody) { Column = column };
        var row = _rows[index];
        var rowRect = new GridRect(0, GetRowViewTop(index), ViewportWidth, GetRowHeight(row));
        switch (row)
        {
            case GroupRow:
                return new HitTestResult(HitArea.GroupHeader) { DisplayRow = row, Bounds = rowRect };
            case CalcRow:
                return new HitTestResult(HitArea.CalcCell) { DisplayRow = row, Column = column, Bounds = rowRect };
        }

        if (column is null) return new HitTestResult(HitArea.EmptyBody) { DisplayRow = row };
        return new HitTestResult(HitArea.Cell)
        {
            DisplayRow = row,
            Column = column,
            Bounds = new GridRect(GetColumnViewX(column), rowRect.Y, column.Width, rowRect.Height),
        };
    }

    /// <summary>
    /// Tooltip text for a point (Tabulator Tooltip module): the column's <see cref="ColumnDefinition.Tooltip"/> for cells,
    /// <see cref="ColumnDefinition.HeaderTooltip"/> for headers, the button title in the footer. Null when none.
    /// </summary>
    public string? GetTooltip(double x, double y)
    {
        var hit = HitTest(x, y);
        string? text = hit.Area switch
        {
            HitArea.Cell when hit.Cell is { } cell && cell.Column.Definition.Tooltip is { } f => f(cell),
            HitArea.Header when hit.Column is { } c => c.Definition.HeaderTooltip,
            HitArea.FooterButton => hit.Button?.Tooltip,
            _ => null,
        };
        return string.IsNullOrEmpty(text) ? null : text;
    }

    /// <summary>The visible leaf column at a view x, or null.</summary>
    public Column? ColumnAt(double x)
    {
        // Frozen columns are on top of scrolling ones.
        foreach (var c in Table.Columns.VisibleLeaves.Where(c => c.Frozen != FrozenSide.None))
        {
            var cx = GetColumnViewX(c);
            if (x >= cx && x < cx + c.Width) return c;
        }

        if (x < FrozenLeftWidth || x >= RightFrozenStart) return null;
        foreach (var c in Table.Columns.VisibleLeaves.Where(c => c.Frozen == FrozenSide.None))
        {
            var cx = GetColumnViewX(c);
            if (x >= cx && x < cx + c.Width) return c;
        }

        return null;
    }

    private HitTestResult HitHeader(double x, double y)
    {
        var leaf = ColumnAt(x);
        var handle = Theme.ResizeHandleWidth / 2;

        // Resize handles: right edge of a column, or left edge of the next one.
        foreach (var c in Table.Columns.VisibleLeaves)
        {
            if (!c.IsResizable) continue;
            var right = GetColumnViewX(c) + c.Width;
            if (Math.Abs(x - right) <= handle)
            {
                if (c.Frozen == FrozenSide.None && (right < FrozenLeftWidth || right > RightFrozenStart + 0.5)) continue;
                return new HitTestResult(HitArea.ColumnResizeHandle) { Column = c, Bounds = GetHeaderRect(c) };
            }
        }

        if (leaf is null) return new HitTestResult(HitArea.None);

        // Walk up to the column whose header row contains y.
        Column hit = leaf;
        while (hit.Parent is not null && y < hit.Level * HeaderRowHeight) hit = hit.Parent;
        if (!hit.IsGroup && HeaderFilterHeight > 0 && y >= HeaderHeight - HeaderFilterHeight && FilterModule.HasHeaderFilter(hit))
            return new HitTestResult(HitArea.HeaderFilter) { Column = hit, Bounds = GetHeaderFilterRect(hit) };
        return new HitTestResult(HitArea.Header) { Column = hit, Bounds = GetHeaderRect(hit) };
    }

    // ---- footer ----

    private void LayoutFooter()
    {
        _footerButtons = new List<FooterButton>();
        FooterCounterText = null;
        if (FooterHeight <= 0) return;
        var pages = Table.Pages;
        var loc = Table.Localize;
        var buttons = new List<FooterButton>
        {
            new(loc.Text("pagination|first"), 1, pages.Page > 1, false, loc.Text("pagination|first_title")),
            new(loc.Text("pagination|prev"), pages.Page - 1, pages.Page > 1, false, loc.Text("pagination|prev_title")),
        };
        foreach (var p in pages.GetPageButtons())
        {
            buttons.Add(new FooterButton(p.ToString(CultureInfo.InvariantCulture), p, true, p == pages.Page, loc.Text("pagination|page_title") + " " + p.ToString(CultureInfo.InvariantCulture)));
        }

        buttons.Add(new FooterButton(loc.Text("pagination|next"), pages.Page + 1, pages.Page < pages.MaxPage, false, loc.Text("pagination|next_title")));
        buttons.Add(new FooterButton(loc.Text("pagination|last"), pages.MaxPage, pages.Page < pages.MaxPage, false, loc.Text("pagination|last_title")));

        var font = Theme.CellFont.With(bold: true);
        var h = Math.Ceiling(Measurer.LineHeight(font) + 6);
        var top = FooterRect.Y + Math.Floor((FooterHeight - h) / 2);
        var widths = buttons.Select(b => Math.Ceiling(Measurer.MeasureWidth(b.Text, font) + 12)).ToList();
        var x = ViewportWidth - 10 - widths.Sum() - (4 * buttons.Count);
        for (var i = 0; i < buttons.Count; i++)
        {
            x += 2;
            buttons[i].Bounds = new GridRect(x, top, widths[i], h);
            x += widths[i] + 2;
        }

        _footerButtons = buttons;

        switch (Table.Options.PaginationCounter)
        {
            case "rows":
                // Ported from Tabulator pageCounters/rows.js.
                FooterCounterText = pages.CounterTotalRows > 0
                    ? string.Format(CultureInfo.InvariantCulture, "{0} {1}-{2} {3} {4} {5}",
                        loc.Text("pagination|counter|showing"), pages.CounterStartRow,
                        Math.Min(pages.CounterStartRow + pages.CounterPageRows - 1, pages.CounterTotalRows),
                        loc.Text("pagination|counter|of"), pages.CounterTotalRows, loc.Text("pagination|counter|rows"))
                    : string.Format(CultureInfo.InvariantCulture, "{0} 0 {1}", loc.Text("pagination|counter|showing"), loc.Text("pagination|counter|rows"));
                break;
            case "pages":
                FooterCounterText = string.Format(CultureInfo.InvariantCulture, "{0} {1} {2} {3} {4}",
                    loc.Text("pagination|counter|showing"), pages.Page, loc.Text("pagination|counter|of"), pages.MaxPage, loc.Text("pagination|counter|pages"));
                break;
        }
    }
}
