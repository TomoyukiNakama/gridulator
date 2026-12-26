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

    /// <summary>The menu button of a column header (<c>headerMenu</c> / <c>headerPopup</c>).</summary>
    HeaderMenuButton,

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

    /// <summary>The page size selector in the footer.</summary>
    PageSizeSelector,

    /// <summary>An item of the open page size list.</summary>
    PageSizeMenuItem,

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

    /// <summary>Index into <see cref="GridView.PageSizes"/>, for page size list hits.</summary>
    public int MenuItem { get; internal set; } = -1;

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

/// <summary>A row being dragged to a new place (MoveRows), shown by the painter.</summary>
internal sealed class RowDragFeedback
{
    /// <summary>The row being moved.</summary>
    public Row Row { get; internal set; } = null!;

    /// <summary>Pointer y; the dragged row follows it.</summary>
    public double PointerY { get; internal set; }

    /// <summary>Where the pointer was within the row when the drag started.</summary>
    public double OffsetY { get; internal set; }

    /// <summary>The display row the drop is next to, or null when the drop does not move the row.</summary>
    public DisplayRow? Target { get; internal set; }

    /// <summary>The drop goes below <see cref="Target"/> (else above).</summary>
    public bool After { get; internal set; }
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
    private IReadOnlyList<Row> _frozenRows = Array.Empty<Row>();
    private double[] _frozenOffsets = { 0 };
    private readonly Dictionary<Column, double> _columnX = new();
    private bool _rowsDirty = true;

    // Rows may carry Row.AutoHeight (see MeasureAutoHeights); text heights by (text, font, width).
    private bool _hasAutoHeights;
    private readonly Dictionary<(string Text, GridFont Font, double Width), double> _textHeights = new();
    private bool _columnsDirty = true;
    private bool _columnLayoutDirty = true;
    private bool _columnLayoutForced = true;
    private double _lastLayoutWidth = -1;
    private double _lastPercentBase = -1;
    private double _lastDesiredWidth = -1;
    private List<FooterButton> _footerButtons = new();

    /// <summary>Creates a view over a table.</summary>
    public GridView(GridTable table)
    {
        Table = table ?? throw new ArgumentNullException(nameof(table));
        Table.Invalidated += (_, e) => OnInvalidated(e.Kind);
        Table.ScrollResetInternal += ResetScroll;

        // A new value can need another row height; the repaint that follows the change measures it again.
        Table.CellValueChangedInternal += _ =>
        {
            if (_hasAutoHeights) _rowsDirty = true;
        };

        // With range selection the focused cell is the active cell (the start of the active range).
        Table.SelectRange.ActiveCellChangedInternal += SyncFocusToRange;
        if (Table.SelectRange.IsEnabled) _focusedCell = Table.SelectRange.ActiveCell;
    }

    private void SyncFocusToRange()
    {
        if (!Table.SelectRange.IsEnabled) return;
        FocusedCell = Table.SelectRange.ActiveCell;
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

    /// <summary>Height of the frozen rows band below the header and top calc row (0 if no row is frozen).</summary>
    public double FrozenRowsHeight => _frozenOffsets[_frozenOffsets.Length - 1];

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

    /// <summary>
    /// Width the table occupies in the view. It is the viewport width, except with <see cref="LayoutMode.FitDataTable"/>,
    /// where (like upstream, whose table element shrinks to its columns) the table ends after the last column and the
    /// rest of the view is left unpainted.
    /// </summary>
    public double TableWidth => Table.Options.Layout == LayoutMode.FitDataTable ? Math.Min(ViewportWidth, ContentWidth) : ViewportWidth;

    /// <summary>
    /// Width of the whole control, including a vertical scroll bar (the table element's <c>clientWidth</c> upstream).
    /// Percentage widths are taken of it, except with <see cref="LayoutMode.FitColumns"/>.
    /// </summary>
    public double OuterWidth { get; private set; }

    /// <summary>Header area.</summary>
    public GridRect HeaderRect => new(0, 0, TableWidth, HeaderHeight);

    /// <summary>Top calc area.</summary>
    public GridRect TopCalcRect => new(0, HeaderHeight, TableWidth, TopCalcHeight);

    /// <summary>Frozen rows area (upstream puts the frozen rows holder in the header, after the top calc row).</summary>
    public GridRect FrozenRowsRect => new(0, HeaderHeight + TopCalcHeight, TableWidth, FrozenRowsHeight);

    /// <summary>Body area (scrolling rows).</summary>
    public GridRect BodyRect
    {
        get
        {
            var top = HeaderHeight + TopCalcHeight + FrozenRowsHeight;
            return new(0, top, TableWidth, Math.Max(0, ViewportHeight - top - BottomCalcHeight - FooterHeight));
        }
    }

    /// <summary>Bottom calc area.</summary>
    public GridRect BottomCalcRect => new(0, ViewportHeight - FooterHeight - BottomCalcHeight, TableWidth, BottomCalcHeight);

    /// <summary>Footer area.</summary>
    public GridRect FooterRect => new(0, ViewportHeight - FooterHeight, TableWidth, FooterHeight);

    /// <summary>Preferred size for "fitDataTable" style hosts: columns plus chrome.</summary>
    public double PreferredWidth => ContentWidth;

    /// <summary>Width percentage column widths ("20%") are taken of.</summary>
    internal double PercentBaseWidth => Table.Options.Layout == LayoutMode.FitColumns ? ViewportWidth : Math.Max(OuterWidth, ViewportWidth);

    /// <summary>
    /// Width the control would like with <see cref="LayoutMode.FitDataTable"/>: the total column width (sizing columns
    /// from their data first if they have no width yet). Platforms return it from their measure pass, so a parent that
    /// sizes the grid to its content (for example <c>HorizontalAlignment="Left"</c>) shrinks it to the columns.
    /// </summary>
    /// <param name="availableWidth">Width offered by the parent (may be infinite); percentage widths use it before the first layout.</param>
    public double GetDesiredWidth(double availableWidth)
    {
        if (ViewportWidth > 0)
        {
            Update();
        }
        else if (Table.Columns.VisibleLeaves.Any(c => !c.WidthFixed && c.Width <= 0))
        {
            var basis = double.IsInfinity(availableWidth) || double.IsNaN(availableWidth) ? 0 : availableWidth;
            ColumnLayout.Apply(Table, basis, Measurer, force: false);
        }

        return Table.Columns.VisibleLeaves.Sum(c => c.Width);
    }

    /// <summary>Raised when <see cref="PreferredWidth"/> changed with <see cref="LayoutMode.FitDataTable"/> (remeasure the control).</summary>
    public event EventHandler? DesiredWidthChanged;

    /// <summary>Display rows as last laid out (the scrolling rows; frozen rows are not included).</summary>
    public IReadOnlyList<DisplayRow> Rows => _rows;

    /// <summary>Frozen rows as last laid out, top to bottom.</summary>
    public IReadOnlyList<Row> FrozenRows => _frozenRows;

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

    /// <summary>The focused cell (keyboard navigation target). Setting a different cell raises <see cref="GridTable.FocusedCellChanged"/>.</summary>
    public Cell? FocusedCell
    {
        get => _focusedCell;
        internal set
        {
            if (_focusedCell == value) return;
            var old = _focusedCell;
            _focusedCell = value;
            Table.RaiseFocusedCellChanged(old, value);
        }
    }

    private Cell? _focusedCell;

    /// <summary>Column move/resize feedback, if dragging.</summary>
    public ColumnDragFeedback? ColumnDrag { get; internal set; }

    /// <summary>Row move feedback, if dragging a row.</summary>
    public RowDragFeedback? RowDrag { get; internal set; }

    /// <summary>With <see cref="TableOptions.ResizableRowGuide"/>: y of the guide line while resizing a row.</summary>
    public double? RowResizeGuideY { get; internal set; }

    /// <summary>True while the control has keyboard focus (focus outline is drawn only then). Losing it closes the page size list.</summary>
    public bool HasFocus
    {
        get => _hasFocus;
        set
        {
            _hasFocus = value;
            if (!value) PageSizeMenuOpen = false;
        }
    }

    private bool _hasFocus = true;

    // ---- updates ----

    /// <summary>Sets the drawing area size.</summary>
    public void SetViewport(double width, double height) => SetViewport(width, height, width);

    /// <summary>Sets the drawing area size and the control's whole width (including a vertical scroll bar).</summary>
    /// <param name="width">Drawing area width, without scroll bars.</param>
    /// <param name="height">Drawing area height, without scroll bars.</param>
    /// <param name="outerWidth">Width of the whole control; percentage column widths are taken of it.</param>
    public void SetViewport(double width, double height, double outerWidth)
    {
        outerWidth = Math.Max(Math.Max(0, width), outerWidth);
        if (width == ViewportWidth && height == ViewportHeight && outerWidth == OuterWidth) return;
        var widthChanged = width != ViewportWidth || outerWidth != OuterWidth;
        ViewportWidth = Math.Max(0, width);
        ViewportHeight = Math.Max(0, height);
        OuterWidth = outerWidth;
        // Upstream's responsive layout updates on every table redraw (resize), whatever the layout mode.
        if (widthChanged && (Table.Options.Layout is LayoutMode.FitColumns or LayoutMode.FitDataStretch or LayoutMode.FitDataFill or LayoutMode.FitDataTable
            || Table.Options.ResponsiveLayout != ResponsiveLayoutMode.None))
            _columnLayoutDirty = true;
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

    // Upstream RowManager.resetScroll (setData, not replaceData): scrollLeft = scrollTop = 0.
    private void ResetScroll()
    {
        if (ScrollX == 0 && ScrollY == 0) return;
        ScrollX = 0;
        ScrollY = 0;
        _columnsDirty = true;
        RenderRequested?.Invoke(this, EventArgs.Empty);
        ScrollChanged?.Invoke(this, EventArgs.Empty);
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

        // The focus is dropped silently here and FocusedCellChanged raised once the view is up to date again.
        Cell? lostFocus = null;
        if (_focusedCell is { } f && (f.Row.IsDeleted || !Table.Columns.VisibleLeaves.Contains(f.Column)))
        {
            lostFocus = f;
            _focusedCell = null;
        }

        if (HoverRow is Row hr && hr.IsDeleted) HoverRow = null;

        var oldMaxX = MaxScrollX;
        var oldMaxY = MaxScrollY;
        Update();
        if (oldMaxX != MaxScrollX || oldMaxY != MaxScrollY) ScrollChanged?.Invoke(this, EventArgs.Empty);
        RenderRequested?.Invoke(this, EventArgs.Empty);
        if (lostFocus is not null) Table.RaiseFocusedCellChanged(lostFocus, null);

        // Sorting or filtering puts other rows at the range's positions: the focus follows the active cell.
        SyncFocusToRange();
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

        // A column shown for the first time (defined with Visible = false) has no width yet. Upstream Column.show()
        // calls reinitializeWidth() when width is null; here the layout pass sizes columns whose width is still 0.
        var unsized = (_columnsDirty || _columnLayoutDirty) && ViewportWidth > 0
            && Table.Columns.VisibleLeaves.Any(c => !c.WidthFixed && c.Width <= 0);
        if ((_columnLayoutDirty || unsized) && ViewportWidth > 0)
        {
            var width = ViewportWidth;
            if (_columnLayoutForced || unsized || width != _lastLayoutWidth || PercentBaseWidth != _lastPercentBase
                || Table.Options.Layout is LayoutMode.FitColumns or LayoutMode.FitDataStretch)
            {
                ColumnLayout.Apply(Table, width, measurer, _columnLayoutForced, PercentBaseWidth);
                if (Table.Responsive.Changed)
                {
                    // The responsive layout showed or hid columns: other columns, other row heights (collapse lists).
                    Table.Responsive.Changed = false;
                    _rowsDirty = true;
                    if (_focusedCell is { } focused && !Table.Columns.VisibleLeaves.Contains(focused.Column))
                    {
                        _focusedCell = null;
                        Table.RaiseFocusedCellChanged(focused, null);
                    }
                }
            }

            _lastLayoutWidth = width;
            _lastPercentBase = PercentBaseWidth;
            _columnLayoutDirty = false;
            _columnLayoutForced = false;
            _columnsDirty = true;
            if (_hasAutoHeights) _rowsDirty = true; // wrapped text needs other heights at other widths
        }

        if (_rowsDirty)
        {
            _rows = Table.RowManager.DisplayRows;
            _frozenRows = Table.FrozenRows.Rows.ToList();
            CollapsedColumns = Table.Responsive.CollapsedColumns;
            MeasureAutoHeights(measurer);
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

            _frozenOffsets = new double[_frozenRows.Count + 1];
            y = 0;
            for (var i = 0; i < _frozenRows.Count; i++)
            {
                _frozenOffsets[i] = y;
                y += GetRowHeight(_frozenRows[i]);
            }

            _frozenOffsets[_frozenRows.Count] = y;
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

            if (Table.Options.Layout == LayoutMode.FitDataTable && ContentWidth != _lastDesiredWidth)
            {
                _lastDesiredWidth = ContentWidth;
                DesiredWidthChanged?.Invoke(this, EventArgs.Empty);
            }
        }
    }

    /// <summary>Height of a display row, with the list of hidden columns under it (responsive collapse).</summary>
    public double GetRowHeight(DisplayRow row) => row is Row data ? GetCellHeight(data) + CollapseHeight(data) : GetCellHeight(row);

    /// <summary>Height of the cells of a display row (the row without the list of hidden columns).</summary>
    public double GetCellHeight(DisplayRow row) => row switch
    {
        null => 0,
        { Height: { } h } => h,
        { AutoHeight: { } a } => a,
        GroupRow => GroupRowHeight,
        _ => RowHeight,
    };

    // Upstream .tabulator-responsive-collapse: 5px padding and a border above and below, around a table of title and value.
    internal const double CollapsePadding = 5;

    /// <summary>The columns listed under each row in responsive collapse mode (updated with the rows).</summary>
    internal IReadOnlyList<Column> CollapsedColumns { get; private set; } = Array.Empty<Column>();

    /// <summary>Height of the list of hidden columns under a row, 0 when there is none or it is closed.</summary>
    internal double CollapseHeight(Row row) =>
        CollapsedColumns.Count == 0 || !Table.Responsive.IsOpen(row) ? 0 : (CollapsedColumns.Count * RowHeight) + (2 * CollapsePadding) + 1;

    // Upstream Row.normalizeHeight(): without rowHeight a row is as tall as its tallest cell. Cells here are drawn
    // one line high unless their content needs more: wrapped text (textarea, multiline json) and images. Only the
    // columns that can produce such content are measured, so tables without them cost nothing.
    // Differs from upstream: every row is measured when the rows change (upstream measures rows as they render).
    private void MeasureAutoHeights(ITextMeasurer measurer)
    {
        var columns = Table.Options.RowHeight is null
            ? Table.Columns.VisibleLeaves.Where(CanGrowRow).ToList()
            : new List<Column>();
        if (columns.Count == 0 && !_hasAutoHeights) return;
        _hasAutoHeights = columns.Count > 0;
        if (_textHeights.Count > 20000) _textHeights.Clear();
        foreach (var row in _rows.Concat(_frozenRows))
        {
            if (row is not Row data) continue;
            double needed = 0;
            foreach (var column in columns)
            {
                var cell = data.GetCell(column);
                if (cell is not null) needed = Math.Max(needed, MeasureCellHeight(cell, measurer));
            }

            data.AutoHeight = needed > RowHeight ? needed : null;
        }
    }

    private static bool CanGrowRow(Column column)
    {
        var def = column.Definition;
        if (def.FormatterFunction is not null) return true;
        return def.Formatter is "textarea" or "json" or "image";
    }

    // The height the cell needs: content plus the padding, as RowHeight is a line plus the padding.
    private double MeasureCellHeight(Cell cell, ITextMeasurer measurer)
    {
        var width = GetContentRect(new GridRect(0, 0, cell.Column.Width, RowHeight)).Width;
        if (width <= 0) return 0;
        double content;
        switch (Table.Format.Format(cell))
        {
            case TextContent { Wrap: true } t when t.Text.Length > 0:
                var font = Theme.CellFont.With(bold: t.Bold ? true : null, italic: t.Italic ? true : null);
                var key = (t.Text, font, width);
                if (!_textHeights.TryGetValue(key, out content))
                {
                    content = measurer.MeasureTextHeight(t.Text, font, width);
                    _textHeights[key] = content;
                }

                break;
            case ImageContent img:
                if (Table.Images.Get(img.Source, out var bytes) != ImageLoadState.Loaded || bytes is null
                    || !measurer.TryGetImageSize(img.Source, bytes, out var naturalWidth, out var naturalHeight)) return 0;
                content = ImageCache.Fit(img.Width, img.Height, naturalWidth, naturalHeight, width, double.PositiveInfinity).Height;
                break;
            default:
                return 0;
        }

        return Math.Ceiling(content + (2 * Theme.CellPaddingY) + 1);
    }

    // ---- rows ----

    /// <summary>Index of a display row, or -1.</summary>
    public int IndexOf(DisplayRow row) => row is not null && _rowIndex.TryGetValue(row, out var i) ? i : -1;

    /// <summary>Top of a row in content coordinates.</summary>
    public double GetRowOffset(int index) => _offsets[Math.Max(0, Math.Min(index, _offsets.Length - 1))];

    /// <summary>Top of a row in view coordinates.</summary>
    public double GetRowViewTop(int index) => BodyRect.Y + GetRowOffset(index) - ScrollY;

    /// <summary>Index of a frozen row in <see cref="FrozenRows"/>, or -1.</summary>
    public int FrozenIndexOf(DisplayRow row)
    {
        for (var i = 0; i < _frozenRows.Count; i++)
        {
            if (_frozenRows[i] == row) return i;
        }

        return -1;
    }

    /// <summary>Top of a frozen row in view coordinates.</summary>
    public double GetFrozenRowViewTop(int index) => FrozenRowsRect.Y + _frozenOffsets[Math.Max(0, Math.Min(index, _frozenOffsets.Length - 1))];

    /// <summary>True if the row is laid out, either in the body or among the frozen rows.</summary>
    public bool IsRowShown(DisplayRow row) => IndexOf(row) >= 0 || FrozenIndexOf(row) >= 0;

    /// <summary>Index of the frozen row at a view y, or -1.</summary>
    private int FrozenRowIndexAt(double y)
    {
        var offset = y - FrozenRowsRect.Y;
        if (offset < 0 || offset >= FrozenRowsHeight) return -1;
        for (var i = 0; i < _frozenRows.Count; i++)
        {
            if (offset < _frozenOffsets[i + 1]) return i;
        }

        return -1;
    }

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

    /// <summary>
    /// Bounds of the menu button of a column header (empty when the column has none). Upstream inserts the button
    /// before the title, so it is drawn at the left of the title area.
    /// </summary>
    public GridRect GetHeaderMenuButtonRect(Column column)
    {
        if (column is null) throw new ArgumentNullException(nameof(column));
        var width = MenuModule.HeaderButtonWidth(column, Theme, Measurer);
        if (width <= 0) return default;
        var r = GetHeaderRect(column);
        if (r.IsEmpty) return default;
        var height = column.IsGroup ? r.Height : HeaderRowHeight;
        return new GridRect(r.X + Theme.HeaderPadding, r.Y, Math.Min(width, Math.Max(0, r.Width - (2 * Theme.HeaderPadding))), height);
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
        if (i >= 0) return new GridRect(GetColumnViewX(cell.Column), GetRowViewTop(i), cell.Column.Width, GetCellHeight(cell.Row));
        var f = FrozenIndexOf(cell.Row);
        if (f < 0) return default;
        return new GridRect(GetColumnViewX(cell.Column), GetFrozenRowViewTop(f), cell.Column.Width, GetCellHeight(cell.Row));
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

    /// <summary>Scrolls a row into view (Tabulator <c>scrollToRow</c>). Frozen rows are always in view: nothing scrolls.</summary>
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
        if (PageSizeMenuOpen && GetPageSizeMenuRect().Contains(x, y))
        {
            var item = (int)Math.Floor((y - GetPageSizeMenuRect().Y - 1) / PageSizeMenuItemHeight);
            item = Math.Max(0, Math.Min(_pageSizes.Count - 1, item));
            return new HitTestResult(HitArea.PageSizeMenuItem) { MenuItem = item, Bounds = GetPageSizeMenuItemRect(item) };
        }

        if (x < 0 || y < 0 || x >= TableWidth || y >= ViewportHeight) return new HitTestResult(HitArea.None);

        if (y < HeaderHeight) return HitHeader(x, y);

        if (FooterHeight > 0 && y >= FooterRect.Y)
        {
            foreach (var b in _footerButtons)
            {
                if (b.Bounds.Contains(x, y)) return new HitTestResult(HitArea.FooterButton) { Button = b, Bounds = b.Bounds };
            }

            if (!PageSizeSelectorRect.IsEmpty && PageSizeSelectorRect.Contains(x, y))
                return new HitTestResult(HitArea.PageSizeSelector) { Bounds = PageSizeSelectorRect };

            return new HitTestResult(HitArea.Footer) { Bounds = FooterRect };
        }

        var column = ColumnAt(x);
        if (TopCalcHeight > 0 && TopCalcRect.Contains(x, y))
            return new HitTestResult(HitArea.CalcCell) { Column = column, DisplayRow = Table.Calcs.TopRow, Bounds = TopCalcRect };
        if (BottomCalcHeight > 0 && BottomCalcRect.Contains(x, y))
            return new HitTestResult(HitArea.CalcCell) { Column = column, DisplayRow = Table.Calcs.BottomRow, Bounds = BottomCalcRect };

        if (FrozenRowsHeight > 0 && y < BodyRect.Y)
        {
            var fi = FrozenRowIndexAt(y);
            if (fi < 0) return new HitTestResult(HitArea.None);
            var frozen = _frozenRows[fi];
            var frozenRect = new GridRect(0, GetFrozenRowViewTop(fi), TableWidth, GetCellHeight(frozen));
            if (column is null || y >= frozenRect.Bottom) return new HitTestResult(HitArea.EmptyBody) { DisplayRow = frozen };
            return new HitTestResult(HitArea.Cell)
            {
                DisplayRow = frozen,
                Column = column,
                Bounds = new GridRect(GetColumnViewX(column), frozenRect.Y, column.Width, frozenRect.Height),
            };
        }

        var index = RowIndexAtOffset(y - BodyRect.Y + ScrollY);
        if (index < 0) return new HitTestResult(HitArea.EmptyBody) { Column = column };
        var row = _rows[index];
        var rowRect = new GridRect(0, GetRowViewTop(index), TableWidth, GetRowHeight(row));
        switch (row)
        {
            case GroupRow:
                return new HitTestResult(HitArea.GroupHeader) { DisplayRow = row, Bounds = rowRect };
            case CalcRow:
                return new HitTestResult(HitArea.CalcCell) { DisplayRow = row, Column = column, Bounds = rowRect };
        }

        if (column is null || y >= rowRect.Y + GetCellHeight(row)) return new HitTestResult(HitArea.EmptyBody) { DisplayRow = row };
        return new HitTestResult(HitArea.Cell)
        {
            DisplayRow = row,
            Column = column,
            Bounds = new GridRect(GetColumnViewX(column), rowRect.Y, column.Width, GetCellHeight(row)),
        };
    }

    /// <summary>The data cell at a view point, or null (public hit testing: <c>GridControl.GetCellAt</c>).</summary>
    public Cell? GetCellAt(double x, double y) => HitTest(x, y).Cell;

    /// <summary>
    /// The data row at a view point, or null: the row of a cell, including the empty part of the row right of the last
    /// column. Group headers and calculation rows are not data rows (public hit testing: <c>GridControl.GetRowAt</c>).
    /// </summary>
    public Row? GetRowAt(double x, double y) => HitTest(x, y) is { Area: HitArea.Cell or HitArea.EmptyBody } hit ? hit.Row : null;

    /// <summary>
    /// The column at a view point, or null: the column (or column group) whose header, header filter or resize handle
    /// is there, or the leaf column under the point in the body and calculation rows. Null over group headers, the
    /// footer and outside the columns (public hit testing: <c>GridControl.GetColumnAt</c>).
    /// </summary>
    public Column? GetColumnAt(double x, double y) => HitTest(x, y) is { Area: not (HitArea.GroupHeader or HitArea.Footer or HitArea.FooterButton) } hit ? hit.Column : null;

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
            HitArea.PageSizeSelector => Table.Localize.Text("pagination|page_size"),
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
        if (GetHeaderMenuButtonRect(hit) is { IsEmpty: false } button && button.Contains(x, y))
            return new HitTestResult(HitArea.HeaderMenuButton) { Column = hit, Bounds = button };
        return new HitTestResult(HitArea.Header) { Column = hit, Bounds = GetHeaderRect(hit) };
    }

    // ---- footer ----

    /// <summary>Width of the drop-down arrow area of the page size selector.</summary>
    internal const double PageSizeArrowWidth = 14;

    private IReadOnlyList<int> _pageSizes = Array.Empty<int>();

    /// <summary>Choices of the page size selector as last laid out (0 = "All"); empty when there is no selector.</summary>
    public IReadOnlyList<int> PageSizes => _pageSizes;

    /// <summary>Label drawn in front of the page size selector, or null.</summary>
    public string? PageSizeLabel { get; private set; }

    /// <summary>Bounds of the page size label.</summary>
    public GridRect PageSizeLabelRect { get; private set; }

    /// <summary>Bounds of the page size selector box (empty when there is none).</summary>
    public GridRect PageSizeSelectorRect { get; private set; }

    /// <summary>True while the page size list is open.</summary>
    public bool PageSizeMenuOpen { get; internal set; }

    /// <summary>Highlighted item of the open page size list (pointer hover or arrow keys).</summary>
    public int PageSizeMenuHighlight { get; internal set; } = -1;

    /// <summary>Height of one item of the page size list.</summary>
    public double PageSizeMenuItemHeight { get; private set; } = 20;

    /// <summary>Text for a page size choice ("All" for 0).</summary>
    public string PageSizeText(int size) =>
        size <= 0 ? Table.Localize.Text("pagination|all") : size.ToString(CultureInfo.InvariantCulture);

    /// <summary>Bounds of the open page size list: above the selector, as wide as it, kept inside the view.</summary>
    public GridRect GetPageSizeMenuRect()
    {
        var box = PageSizeSelectorRect;
        if (box.IsEmpty || _pageSizes.Count == 0) return default;
        var height = (_pageSizes.Count * PageSizeMenuItemHeight) + 2;
        var y = Math.Max(0, box.Y - height);
        return new GridRect(box.X, y, box.Width, Math.Min(height, box.Y - y));
    }

    /// <summary>Bounds of one item of the open page size list.</summary>
    public GridRect GetPageSizeMenuItemRect(int index)
    {
        var menu = GetPageSizeMenuRect();
        return new GridRect(menu.X + 1, menu.Y + 1 + (index * PageSizeMenuItemHeight), menu.Width - 2, PageSizeMenuItemHeight);
    }

    private void LayoutFooter()
    {
        _footerButtons = new List<FooterButton>();
        FooterCounterText = null;
        PageSizeLabel = null;
        PageSizeLabelRect = default;
        PageSizeSelectorRect = default;
        _pageSizes = Array.Empty<int>();
        if (FooterHeight <= 0)
        {
            PageSizeMenuOpen = false;
            return;
        }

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
        var x = TableWidth - 10 - widths.Sum() - (4 * buttons.Count);

        // Page size selector (upstream puts a label and a <select> in front of the "First" button).
        _pageSizes = pages.GetPageSizeChoices();
        if (_pageSizes.Count > 0)
        {
            PageSizeLabel = loc.Text("pagination|page_size");
            var labelWidth = Math.Ceiling(Measurer.MeasureWidth(PageSizeLabel, font));
            var boxWidth = Math.Ceiling(_pageSizes.Max(z => Measurer.MeasureWidth(PageSizeText(z), font)) + 12 + PageSizeArrowWidth);
            x -= labelWidth + 4 + boxWidth + 8;
            PageSizeLabelRect = new GridRect(x, top, labelWidth, h);
            PageSizeSelectorRect = new GridRect(x + labelWidth + 4, top, boxWidth, h);
            PageSizeMenuItemHeight = h;
            x += labelWidth + 4 + boxWidth + 8;
        }
        else
        {
            PageSizeMenuOpen = false;
        }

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
