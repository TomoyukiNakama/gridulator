using Gridulator.Input;
using Gridulator.Layout;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

internal sealed class RecordingCanvas : IGridCanvas
{
    public List<string> Texts { get; } = new();

    public List<(string Text, HorizontalAlign Align)> TextAligns { get; } = new();

    public int Fills { get; private set; }

    public int ClipDepth { get; private set; }

    public int MaxClipDepth { get; private set; }

    public double MeasureWidth(string text, GridFont font) => ApproximateTextMeasurer.Instance.MeasureWidth(text, font);

    public double LineHeight(GridFont font) => ApproximateTextMeasurer.Instance.LineHeight(font);

    public List<(GridRect Rect, GridColor Color)> FillList { get; } = new();

    public void FillRectangle(GridRect rect, GridColor color)
    {
        Fills++;
        FillList.Add((rect, color));
    }

    public void DrawRectangle(GridRect rect, GridColor color, double thickness) { }

    public void DrawLine(GridPoint startPoint, GridPoint endPoint, GridColor color, double thickness) { }

    public void FillPolygon(IReadOnlyList<GridPoint> points, GridColor color) { }

    public void DrawPolygon(IReadOnlyList<GridPoint> points, GridColor color, double thickness) { }

    public List<(GridRect Rect, GridColor Color)> Ellipses { get; } = new();

    public void FillEllipse(GridRect rect, GridColor color) => Ellipses.Add((rect, color));

    public void FillRoundedRectangle(GridRect rect, double radius, GridColor color) { }

    public void DrawText(string text, GridFont font, GridColor color, GridRect bounds, HorizontalAlign horizontal, VerticalAlign vertical, bool wrap = false, bool underline = false)
    {
        Texts.Add(text);
        TextAligns.Add((text, horizontal));
    }

    // A "decoded" image is 2 bytes: width and height in pixels. Anything else cannot be decoded.
    public bool TryGetImageSize(string key, byte[] data, out double width, out double height)
    {
        width = height = 0;
        if (data.Length != 2) return false;
        (width, height) = (data[0], data[1]);
        return true;
    }

    public void DrawImage(string key, byte[] data, GridRect bounds) => Images.Add((key, bounds));

    public double MeasureTextHeight(string text, GridFont font, double maxWidth) => ApproximateTextMeasurer.Instance.MeasureTextHeight(text, font, maxWidth);

    public List<(string Key, GridRect Bounds)> Images { get; } = new();

    public void PushClip(GridRect rect)
    {
        ClipDepth++;
        MaxClipDepth = Math.Max(MaxClipDepth, ClipDepth);
    }

    public void PopClip() => ClipDepth--;
}

internal sealed class FakeHost : IGridHost
{
    public string? Clipboard { get; set; }

    public GridCursor Cursor { get; private set; }

    public Column? HeaderFilterShown { get; private set; }

    public void SetCursor(GridCursor cursor) => Cursor = cursor;

    public string? GetClipboardText() => Clipboard;

    public void SetClipboardText(string text) => Clipboard = text;

    public void ShowHeaderFilterEditor(Column column, GridRect bounds) => HeaderFilterShown = column;

    public bool CommitActiveEditor() => CommitResult;

    public bool CommitResult { get; set; } = true;

    public void FocusGrid() { }

    public List<(Gridulator.Modules.GridMenu Menu, double X, double Y)> Menus { get; } = new();

    public List<(Gridulator.Modules.GridPopup Popup, double X, double Y)> Popups { get; } = new();

    public void ShowMenu(Gridulator.Modules.GridMenu menu, double x, double y) => Menus.Add((menu, x, y));

    public void ShowPopup(Gridulator.Modules.GridPopup popup, double x, double y) => Popups.Add((popup, x, y));
}

public class LayoutTests
{
    [Fact]
    public void FitColumns_shares_width_by_widthGrow()
    {
        var t = new GridTable(new TableOptions
        {
            Layout = LayoutMode.FitColumns,
            Columns = new List<ColumnDefinition> { new("A", "a"), new("B", "b") { WidthGrow = 3 }, new("C", "c") { Width = 100 } },
        });
        ColumnLayout.Apply(t, 500, ApproximateTextMeasurer.Instance, force: true);
        Assert.Equal(100, t.GetColumn("c")!.Width);
        Assert.Equal(100, t.GetColumn("a")!.Width);
        Assert.Equal(300, t.GetColumn("b")!.Width);
    }

    [Fact]
    public void FitColumns_respects_min_width()
    {
        var t = new GridTable(new TableOptions
        {
            Layout = LayoutMode.FitColumns,
            Columns = new List<ColumnDefinition> { new("A", "a") { MinWidth = 200 }, new("B", "b"), new("C", "c") },
        });
        ColumnLayout.Apply(t, 300, ApproximateTextMeasurer.Instance, force: true);
        Assert.Equal(200, t.GetColumn("a")!.Width);
        Assert.Equal(300, t.Columns.VisibleLeaves.Sum(c => c.Width));
    }

    [Fact]
    public void FitData_sizes_to_widest_value_and_percent_widths_resolve()
    {
        var t = TestData.PeopleTable(o => o.Columns[2].Width = "10%");
        ColumnLayout.Apply(t, 1000, ApproximateTextMeasurer.Instance, force: true);
        var name = t.GetColumn("name")!;
        var expected = ApproximateTextMeasurer.Instance.MeasureWidth("Christine Lobowski", t.Theme.CellFont) + 9;
        Assert.Equal(Math.Ceiling(expected), name.Width);
        Assert.Equal(100, t.GetColumn("col")!.Width);
    }

    [Fact]
    public void FitDataStretch_fills_last_column()
    {
        var t = TestData.PeopleTable(o => o.Layout = LayoutMode.FitDataStretch);
        ColumnLayout.Apply(t, 2000, ApproximateTextMeasurer.Instance, force: true);
        Assert.Equal(2000, t.Columns.VisibleLeaves.Sum(c => c.Width));
    }
}

public class GridViewTests
{
    private static (GridTable Table, GridView View) Big(int rows = 10_000, Action<TableOptions>? configure = null)
    {
        var data = Enumerable.Range(1, rows).Select(i => TestData.Row(("id", i), ("name", "Name " + i), ("age", i % 90))).ToList();
        var o = new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("Name", "name") { Width = 200 }, new("Age", "age") { Width = 100 } },
            Data = data,
        };
        configure?.Invoke(o);
        var t = new GridTable(o);
        var v = new GridView(t);
        v.SetViewport(400, 300);
        return (t, v);
    }

    [Fact]
    public void Virtualization_only_lays_out_visible_rows()
    {
        var (_, v) = Big();
        var (first, last) = v.VisibleRowRange();
        Assert.Equal(0, first);
        Assert.True(last < 20, $"last={last}");
        Assert.Equal(10_000 * v.RowHeight, v.ContentHeight);
        v.SetScroll(0, 5000 * v.RowHeight);
        Assert.Equal(5000, v.VisibleRowRange().First);
        v.SetScroll(0, double.MaxValue);
        Assert.Equal(v.MaxScrollY, v.ScrollY);
        Assert.Equal(9999, v.VisibleRowRange().Last);
    }

    [Fact]
    public void HitTest_finds_header_cells_and_resize_handles()
    {
        var (t, v) = Big();
        var header = v.HitTest(50, 5);
        Assert.Equal(HitArea.Header, header.Area);
        Assert.Equal("name", header.Column!.Field);
        Assert.Equal(HitArea.ColumnResizeHandle, v.HitTest(200, 5).Area);
        var cell = v.HitTest(250, v.HeaderHeight + (v.RowHeight * 2) + 2);
        Assert.Equal(HitArea.Cell, cell.Area);
        Assert.Equal(3, cell.Row!.Index);
        Assert.Equal("age", cell.Column!.Field);
        Assert.Equal(HitArea.EmptyBody, v.HitTest(350, v.HeaderHeight + 5).Area);
    }

    [Fact]
    public void Horizontal_scroll_and_frozen_columns()
    {
        var t = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition>
            {
                new("F", "f") { Width = 100, Frozen = true },
                new("A", "a") { Width = 300 },
                new("B", "b") { Width = 300 },
            },
            Data = new[] { TestData.Row(("id", 1)) },
        });
        var v = new GridView(t);
        v.SetViewport(400, 200);
        Assert.Equal(300, v.MaxScrollX);
        v.SetScroll(100, 0);
        Assert.Equal(0, v.GetColumnViewX(t.GetColumn("f")!));
        Assert.Equal(0, v.GetColumnViewX(t.GetColumn("a")!));
        Assert.Equal("f", v.ColumnAt(50)!.Field); // frozen column stays on top
        v.ScrollToColumn(t.GetColumn("b")!);
        Assert.Equal(300, v.ScrollX);
    }

    [Fact]
    public void ScrollToRow_positions()
    {
        var (t, v) = Big();
        v.ScrollToRow(t.GetRow(100)!, ScrollPosition.Top);
        Assert.Equal(99 * v.RowHeight, v.ScrollY);
        v.ScrollToRow(t.GetRow(101)!); // already visible: no change
        Assert.Equal(99 * v.RowHeight, v.ScrollY);
    }

    [Fact]
    public void Painter_draws_only_visible_rows_and_balances_clips()
    {
        var (_, v) = Big();
        var canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        Assert.Equal(0, canvas.ClipDepth);
        Assert.Contains("Name 1", canvas.Texts);
        Assert.DoesNotContain("Name 500", canvas.Texts);
        Assert.Contains("Name", canvas.Texts); // header
        Assert.True(canvas.Texts.Count < 100);
    }

    [Fact]
    public void Painter_column_group_title_uses_HeaderHozAlign()
    {
        // Upstream Column._buildGroupHeader applies headerHozAlign to the group title; the CSS default is left.
        var t = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition>
            {
                new("Left group") { Columns = new List<ColumnDefinition> { new("A", "a") } },
                new("Right group") { HeaderHozAlign = HorizontalAlign.Right, Columns = new List<ColumnDefinition> { new("B", "b") } },
            },
        });
        var v = new GridView(t);
        v.SetViewport(800, 400);
        var canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        Assert.Contains(("Left group", HorizontalAlign.Left), canvas.TextAligns);
        Assert.Contains(("Right group", HorizontalAlign.Right), canvas.TextAligns);
    }

    [Fact]
    public void Painter_handles_groups_calcs_footer_and_placeholder()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.GroupBy = new[] { "rating" };
            o.ColumnCalcs = ColumnCalcsMode.Both; // the table-level total ("196") too while grouped
            o.Columns[1].BottomCalc = "sum";
            o.Pagination = true;
            o.PaginationSize = 3;
            o.PaginationCounter = "rows";
        });
        var v = new GridView(t);
        v.SetViewport(800, 400);
        var canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        Assert.Contains("5 (1 item)", canvas.Texts);
        Assert.Contains("196", canvas.Texts);
        Assert.Contains("Next", canvas.Texts);
        // Counter counts data rows only (upstream Page.js actualRows): page 1 = group "5" + 1 row + calc + group "4" (rows 2).
        Assert.Contains(canvas.Texts, x => x.StartsWith("Showing 1-", StringComparison.Ordinal) && x.EndsWith(" of 5 rows", StringComparison.Ordinal));

        var empty = new GridTable(new TableOptions { Placeholder = "No Data", Columns = TestData.PeopleColumns() });
        var ev = new GridView(empty);
        ev.SetViewport(300, 200);
        var c2 = new RecordingCanvas();
        GridPainter.Paint(c2, ev);
        Assert.Contains("No Data", c2.Texts);
    }

    [Fact]
    public void Tooltips_for_cells_headers_and_footer_buttons()
    {
        var t = TestData.PeopleTable(o =>
        {
            foreach (var c in o.Columns) c.Width = 100;
            o.Columns[0].Tooltip = ColumnDefinition.ValueTooltip; // upstream tooltip: true
            o.Columns[1].HeaderTooltip = "Age in years";
            o.Pagination = true;
        });
        var v = new GridView(t);
        v.SetViewport(800, 400);
        Assert.Equal("Oli Bob", v.GetTooltip(50, v.BodyRect.Y + 3));
        Assert.Null(v.GetTooltip(150, v.BodyRect.Y + 3)); // no tooltip on age cells
        Assert.Equal("Age in years", v.GetTooltip(150, 5));
        var next = v.FooterButtons.First(b => b.Text == "Next");
        Assert.Equal("Next Page", v.GetTooltip(next.Bounds.X + 2, next.Bounds.Y + 2));
    }

    [Fact]
    public void Group_rows_use_group_height()
    {
        var t = TestData.PeopleTable(o => o.GroupBy = new[] { "rating" });
        var v = new GridView(t);
        v.SetViewport(500, 500);
        Assert.Equal((4 * v.GroupRowHeight) + (5 * v.RowHeight), v.ContentHeight);
    }
}

public class ControllerTests
{
    private static (GridTable T, GridView V, GridController C, FakeHost H) Setup(Action<TableOptions>? configure = null)
    {
        var t = TestData.PeopleTable(o =>
        {
            foreach (var c in o.Columns) c.Width = 100;
            configure?.Invoke(o);
        });
        var v = new GridView(t);
        v.SetViewport(800, 400);
        var h = new FakeHost();
        return (t, v, new GridController(v, h), h);
    }

    private static void Click(GridController c, double x, double y, KeyModifiers m = KeyModifiers.None)
    {
        c.PointerDown(x, y, PointerButton.Left, m, 1);
        c.PointerUp(x, y, PointerButton.Left, m);
    }

    private static double RowY(GridView v, int index) => v.BodyRect.Y + (index * v.RowHeight) + 3;

    [Fact]
    public void Header_click_sorts_and_shift_click_adds()
    {
        var (t, v, c, _) = Setup();
        Click(c, 150, 5); // Age header
        Assert.Equal(SortDirection.Asc, t.GetColumn("age")!.SortDirection);
        Click(c, 150, 5);
        Assert.Equal(SortDirection.Desc, t.GetColumn("age")!.SortDirection);
        Click(c, 450, 5, KeyModifiers.Shift); // Rating
        Assert.Equal(2, t.Sort.GetSorters().Count);
    }

    [Fact]
    public void Dragging_resize_handle_changes_width()
    {
        var (t, v, c, h) = Setup();
        c.PointerMove(100, 5, false, KeyModifiers.None);
        Assert.Equal(GridCursor.ResizeHorizontal, h.Cursor);
        c.PointerDown(100, 5, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(150, 5, true, KeyModifiers.None);
        Assert.NotNull(v.ColumnDrag);
        c.PointerUp(150, 5, PointerButton.Left, KeyModifiers.None);
        Assert.Equal(150, t.GetColumn("name")!.Width);
        Assert.Null(v.ColumnDrag);
        Assert.Null(t.Sort.GetSorters().FirstOrDefault()); // resizing does not sort
    }

    [Fact]
    public void Dragging_header_moves_column_when_movable()
    {
        var (t, v, c, _) = Setup(o => o.MovableColumns = true);
        c.PointerDown(50, 5, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(180, 5, true, KeyModifiers.None);
        c.PointerMove(260, 5, true, KeyModifiers.None);
        c.PointerUp(260, 5, PointerButton.Left, KeyModifiers.None);
        Assert.Equal(new[] { "age", "col", "name", "dob", "rating" }, t.Columns.VisibleLeaves.Select(x => x.Field));
        Assert.Empty(t.Sort.GetSorters());
    }

    [Fact]
    public void Cell_click_focuses_selects_and_starts_editing()
    {
        var (t, v, c, _) = Setup(o =>
        {
            o.SelectableRows = true;
            o.Columns[0].Editor = "input";
        });
        EditorRequest? started = null;
        t.Edit.EditStarted += (_, r) => started = r;
        Click(c, 150, RowY(v, 1));
        Assert.Equal("age", v.FocusedCell!.Field);
        Assert.True(t.GetRow(2)!.IsSelected);
        Assert.Null(started); // age is not editable
        Click(c, 50, RowY(v, 0));
        Assert.Equal("name", started!.Cell.Field);
        Assert.True(c.CommitEditor("Edited", EditorExit.Commit));
        Assert.Equal("Edited", t.GetRow(1)!.GetValue("name"));
    }

    [Fact]
    public void TickCross_editor_toggles_on_click()
    {
        var (t, v, c, _) = Setup(o =>
        {
            o.Data = new[] { TestData.Row(("id", 1), ("ok", true)) };
            o.Columns = new List<ColumnDefinition> { new("OK", "ok") { Width = 80, Editor = "tickCross", Formatter = "tickCross" } };
        });
        Click(c, 40, RowY(v, 0));
        Assert.Equal(false, t.GetRow(1)!.GetValue("ok"));
        Assert.Null(t.Edit.EditingCell);
    }

    [Fact]
    public void Keyboard_navigation_and_tab_editing()
    {
        var (t, v, c, _) = Setup(o =>
        {
            o.Columns[0].Editor = "input";
            o.Columns[2].Editor = "input";
        });
        Assert.True(c.KeyDown(GridKey.Down, KeyModifiers.None)); // focuses first cell
        Assert.Equal(1, v.FocusedCell!.Row.Index);
        c.KeyDown(GridKey.Down, KeyModifiers.None);
        c.KeyDown(GridKey.Right, KeyModifiers.None);
        Assert.Equal((2, "age"), ((int)v.FocusedCell!.Row.Index!, v.FocusedCell.Field));
        c.KeyDown(GridKey.End, KeyModifiers.Control);
        Assert.Equal(5, v.FocusedCell!.Row.Index);
        c.KeyDown(GridKey.Home, KeyModifiers.Control);
        c.KeyDown(GridKey.Home, KeyModifiers.None);
        Assert.True(c.KeyDown(GridKey.Enter, KeyModifiers.None));
        Assert.Equal("name", t.Edit.EditingCell!.Field);
        c.CommitEditor("X", EditorExit.Next); // tab to next editable cell (col)
        Assert.Equal("col", t.Edit.EditingCell!.Field);
        c.CancelEditor();
        Assert.True(c.TextInput("z"));
        Assert.Equal("z", t.Edit.Current!.TypedText);
    }

    [Fact]
    public void Ctrl_c_on_the_focused_cell_raises_copied_like_the_other_copy_paths()
    {
        // #35: every copy raises Clipboard.Copied (upstream clipboardCopied) with the text put on the clipboard.
        var (t, v, c, h) = Setup(o => o.SelectableRows = true);
        var copied = new List<string>();
        t.Clipboard.Copied += (_, text) => copied.Add(text);

        Click(c, 50, RowY(v, 0));
        t.Selection.DeselectAll();
        c.KeyDown(GridKey.C, KeyModifiers.Control); // focused cell only
        Assert.Equal(new[] { "Oli Bob" }, copied);
        Assert.Equal("Oli Bob", h.Clipboard);

        t.GetRow(1)!.Select();
        c.KeyDown(GridKey.C, KeyModifiers.Control); // selected rows
        Assert.Equal(2, copied.Count);
        Assert.Equal(h.Clipboard, copied[1]);
    }

    [Fact]
    public void Copy_paste_undo_shortcuts()
    {
        var (t, v, c, h) = Setup(o =>
        {
            o.History = true;
            o.SelectableRows = true;
            o.ClipboardPasteAction = "range";
        });
        Click(c, 50, RowY(v, 0));
        t.Selection.DeselectAll();
        c.KeyDown(GridKey.C, KeyModifiers.Control);
        Assert.Equal("Oli Bob", h.Clipboard);
        h.Clipboard = "Pasted";
        c.KeyDown(GridKey.V, KeyModifiers.Control);
        Assert.Equal("Pasted", t.GetRow(1)!.GetValue("name"));
        c.KeyDown(GridKey.Z, KeyModifiers.Control);
        Assert.Equal("Oli Bob", t.GetRow(1)!.GetValue("name"));
        c.KeyDown(GridKey.A, KeyModifiers.Control);
        Assert.Equal(5, t.Selection.SelectedRows.Count);
    }

    [Fact]
    public void Group_header_click_toggles_and_footer_buttons_page()
    {
        var (t, v, c, _) = Setup(o =>
        {
            o.GroupBy = new[] { "rating" };
            o.Pagination = true;
            o.PaginationSize = 4;
        });
        Click(c, 300, v.BodyRect.Y + 3);
        Assert.False(t.Groups.Groups[0].IsVisible);
        var next = v.FooterButtons.First(b => b.Text == "Next");
        Click(c, next.Bounds.X + 2, next.Bounds.Y + 2);
        Assert.Equal(2, t.Pages.Page);
    }

    [Fact]
    public void Header_filter_click_asks_host_for_editor()
    {
        var (t, v, c, h) = Setup(o => o.Columns[0].HeaderFilter = "input");
        Click(c, 50, v.HeaderHeight - 5);
        Assert.Equal("name", h.HeaderFilterShown!.Field);
        c.SetHeaderFilterValue(h.HeaderFilterShown, "mar");
        Assert.Equal(2, t.RowManager.DisplayRows.Count);
    }

    [Fact]
    public void Wheel_scrolls_and_shift_wheel_scrolls_horizontally()
    {
        var (t, v, c, _) = Setup(o => o.Data = Enumerable.Range(1, 200).Select(i => TestData.Row(("id", i))).ToList());
        v.SetViewport(300, 300);
        c.Wheel(0, 1, KeyModifiers.None);
        Assert.Equal(3 * v.RowHeight, v.ScrollY);
        c.Wheel(0, 1, KeyModifiers.Shift);
        Assert.Equal(48, v.ScrollX);
    }
}
