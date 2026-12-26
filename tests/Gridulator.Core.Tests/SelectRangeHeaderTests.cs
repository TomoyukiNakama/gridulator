// Behaviour checked against Tabulator (MIT) src/js/modules/SelectRange/SelectRange.js, Range.js, the export
// extensions (columnLookups.range, rowLookups.range) and src/js/core/ColumnManager.js (rowHeader).
using Gridulator.Input;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

public class SelectRangeHeaderTests
{
    // Columns: [row header] name age col dob rating, 100 wide each. Rows: ids 1-5.
    private static (GridTable T, GridView V, GridController C) Setup(Action<TableOptions>? configure = null, bool rowHeader = true)
    {
        var t = TestData.PeopleTable(o =>
        {
            foreach (var c in o.Columns)
            {
                c.Width = 100;
                c.Editor = "input";
                c.HeaderSort = false;
            }

            if (rowHeader) o.RowHeader = new ColumnDefinition { Formatter = "rownum", HeaderSort = false, Width = 100 };
            o.SelectableRange = int.MaxValue;
            o.SelectableRangeColumns = true;
            o.SelectableRangeRows = true;
            o.EditTriggerEvent = EditTrigger.Click;
            configure?.Invoke(o);
        });
        var v = new GridView(t);
        v.SetViewport(800, 300);
        return (t, v, new GridController(v, new FakeHost()));
    }

    private static (double X, double Y) CellAt(GridView v, int row, int column) =>
        ((column * 100) + 50, v.BodyRect.Y + (row * v.RowHeight) + 3);

    private static (double X, double Y) HeaderAt(GridView v, Column column)
    {
        var r = v.GetHeaderRect(column);
        return (r.X + (r.Width / 2), r.Y + (r.Height / 2));
    }

    private static void Press(GridController c, (double X, double Y) p, KeyModifiers m = KeyModifiers.None)
    {
        c.PointerDown(p.X, p.Y, PointerButton.Left, m, 1);
        c.PointerUp(p.X, p.Y, PointerButton.Left, m);
    }

    private static (int, int, int, int) Box(CellRange r) => (r.Top, r.Left, r.Bottom, r.Right);

    // ---- rowHeader option (ColumnManager) ----

    [Fact]
    public void Row_header_is_the_first_column_and_columns_stay_behind_it()
    {
        var (t, _, _) = Setup(o => o.SelectableRange = 0);
        var header = t.GetColumns()[0];
        Assert.True(header.IsRowHeader);
        Assert.Equal(6, t.GetColumns().Count);
        Assert.Equal("1", t.Format.FormatText(t.GetRow(1)!.GetCell(header)));

        // Upstream _addColumn: "prevent adding of rows in front of row header".
        var added = t.AddColumn(new ColumnDefinition("X", "x"), header, before: true);
        Assert.Same(added, t.GetColumns()[1]);

        // The row header is not dragged, and nothing is moved in front of it.
        t.MoveColumn(header, t.GetColumn("rating")!, after: true);
        Assert.Same(header, t.GetColumns()[0]);
        t.MoveColumn(t.GetColumn("rating")!, header, after: false);
        Assert.Same(header, t.GetColumns()[0]);
        Assert.Same(t.GetColumn("rating"), t.GetColumns()[1]);
    }

    [Fact]
    public void Row_header_is_not_persisted_and_auto_columns_still_appear()
    {
        var (t, _, _) = Setup(o => o.SelectableRange = 0);
        var saved = t.Persistence.Save(PersistenceParts.Columns);
        t.Persistence.Restore(saved, PersistenceParts.Columns);
        Assert.Equal(6, t.GetColumns().Count);
        Assert.Single(t.GetColumns(), c => c.IsRowHeader);

        var auto = new GridTable(new TableOptions { AutoColumns = true, RowHeader = new ColumnDefinition(), Data = TestData.People() });
        Assert.True(auto.GetColumns()[0].IsRowHeader);
        Assert.Contains(auto.GetColumns(), c => c.Field == "name");
    }

    // ---- row header cells (selecting "row") ----

    [Fact]
    public void Default_range_and_navigation_skip_the_row_header()
    {
        var (t, _, c) = Setup();
        Assert.Equal((0, 1, 0, 1), Box(t.SelectRange.ActiveRange!));
        c.KeyDown(GridKey.Left, KeyModifiers.None);
        Assert.Equal((0, 1, 0, 1), Box(t.SelectRange.ActiveRange!));
        c.KeyDown(GridKey.End, KeyModifiers.None);
        c.KeyDown(GridKey.Home, KeyModifiers.None);
        Assert.Equal((0, 1, 0, 1), Box(t.SelectRange.ActiveRange!));
        c.KeyDown(GridKey.Left, KeyModifiers.Control);
        Assert.Equal((0, 1, 0, 1), Box(t.SelectRange.ActiveRange!));
    }

    [Fact]
    public void Pressing_the_row_header_selects_whole_rows_and_dragging_adds_rows()
    {
        var (t, v, c) = Setup();
        var start = CellAt(v, 1, 0);
        var end = CellAt(v, 3, 2);
        c.PointerDown(start.X, start.Y, PointerButton.Left, KeyModifiers.None, 1);
        Assert.Equal((1, 1, 1, 5), Box(t.SelectRange.ActiveRange!));
        Assert.Same(t.GetRow(2)!.GetCell("name"), t.SelectRange.ActiveCell);
        c.PointerMove(end.X, end.Y, primaryDown: true, KeyModifiers.None);
        Assert.Equal((1, 1, 3, 5), Box(t.SelectRange.ActiveRange!));
        c.PointerUp(end.X, end.Y, PointerButton.Left, KeyModifiers.None);
        Assert.Null(t.Edit.EditingCell);

        // Upstream navigate: whole rows do not grow sideways; a plain arrow goes back to cells.
        c.KeyDown(GridKey.Right, KeyModifiers.Shift);
        Assert.Equal((1, 1, 3, 5), Box(t.SelectRange.ActiveRange!));
        c.KeyDown(GridKey.Down, KeyModifiers.Shift);
        Assert.Equal((1, 1, 4, 5), Box(t.SelectRange.ActiveRange!));
        c.KeyDown(GridKey.Down, KeyModifiers.None);
        Assert.Equal((2, 1, 2, 1), Box(t.SelectRange.ActiveRange!));
        Assert.Equal(RangeSelecting.Cell, t.SelectRange.Selecting);
    }

    [Fact]
    public void Shift_click_on_the_row_header_extends_to_whole_rows()
    {
        var (t, v, c) = Setup();
        Press(c, CellAt(v, 1, 2));
        Press(c, CellAt(v, 3, 0), KeyModifiers.Shift);
        Assert.Equal((1, 2, 3, 5), Box(t.SelectRange.ActiveRange!));
    }

    [Fact]
    public void Dragging_cells_into_the_row_header_stops_at_the_first_column()
    {
        var (t, v, c) = Setup();
        var start = CellAt(v, 0, 3);
        var end = CellAt(v, 2, 0);
        c.PointerDown(start.X, start.Y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(end.X, end.Y, primaryDown: true, KeyModifiers.None);
        Assert.Equal((0, 1, 2, 3), Box(t.SelectRange.ActiveRange!));
    }

    [Fact]
    public void Without_a_row_header_option_the_first_column_is_the_range_row_header()
    {
        // Upstream updateHeaderColumn: rowHeader = getVisibleColumnsByIndex()[0] when selectableRangeRows is on.
        var (t, v, c) = Setup(rowHeader: false);
        Assert.Same(t.GetColumn("name"), t.SelectRange.RangeRowHeader);
        Press(c, CellAt(v, 2, 0));
        Assert.Equal((2, 1, 2, 4), Box(t.SelectRange.ActiveRange!));
    }

    // ---- column headers (selecting "column" and "all") ----

    [Fact]
    public void Pressing_a_column_header_selects_the_column_and_dragging_adds_columns()
    {
        var (t, v, c) = Setup();
        var age = HeaderAt(v, t.GetColumn("age")!);
        var dob = HeaderAt(v, t.GetColumn("dob")!);
        c.PointerDown(age.X, age.Y, PointerButton.Left, KeyModifiers.None, 1);
        Assert.Equal((0, 2, 4, 2), Box(t.SelectRange.ActiveRange!));
        Assert.Equal(RangeSelecting.Column, t.SelectRange.Selecting);
        c.PointerMove(dob.X, dob.Y, primaryDown: true, KeyModifiers.None);
        Assert.Equal((0, 2, 4, 4), Box(t.SelectRange.ActiveRange!));
        c.PointerUp(dob.X, dob.Y, PointerButton.Left, KeyModifiers.None);
        Assert.Equal((0, 2, 4, 4), Box(t.SelectRange.ActiveRange!));

        // Upstream navigate: whole columns do not grow up or down.
        c.KeyDown(GridKey.Down, KeyModifiers.Shift);
        Assert.Equal((0, 2, 4, 4), Box(t.SelectRange.ActiveRange!));
    }

    [Fact]
    public void Shift_and_ctrl_on_column_headers()
    {
        var (t, v, c) = Setup();
        Press(c, CellAt(v, 2, 1));
        Press(c, HeaderAt(v, t.GetColumn("col")!), KeyModifiers.Shift);
        Assert.Equal((2, 1, 4, 3), Box(t.SelectRange.ActiveRange!)); // the start stays at the cell
        Press(c, HeaderAt(v, t.GetColumn("rating")!), KeyModifiers.Control);
        Assert.Equal(2, t.SelectRange.Ranges.Count);
        Assert.Equal((0, 5, 4, 5), Box(t.SelectRange.ActiveRange!));
    }

    [Fact]
    public void The_row_headers_column_header_selects_every_cell()
    {
        var (t, v, c) = Setup();
        Press(c, HeaderAt(v, t.GetColumns()[0]));
        Assert.Equal((0, 1, 4, 5), Box(Assert.Single(t.SelectRange.Ranges)));
        Assert.Equal(RangeSelecting.All, t.SelectRange.Selecting);

        // Upstream handleCellMouseMove: no dragging after selecting all.
        var a = CellAt(v, 1, 1);
        var b = CellAt(v, 2, 2);
        c.PointerDown(a.X, a.Y, PointerButton.Left, KeyModifiers.None, 1);
        Assert.Equal(RangeSelecting.Cell, t.SelectRange.Selecting);
        c.PointerMove(b.X, b.Y, primaryDown: true, KeyModifiers.None);
        Assert.Equal((1, 1, 2, 2), Box(t.SelectRange.ActiveRange!));
    }

    [Fact]
    public void Column_headers_do_nothing_without_the_columns_option_and_still_sort()
    {
        var (t, v, c) = Setup(o =>
        {
            o.SelectableRangeColumns = false;
            o.Columns[1].HeaderSort = true;
        });
        Press(c, HeaderAt(v, t.GetColumn("age")!));
        Assert.Equal((0, 1, 0, 1), Box(t.SelectRange.ActiveRange!));
        Assert.Equal(SortDirection.Asc, t.GetColumn("age")!.SortDirection);
    }

    [Fact]
    public void Header_click_sorts_after_selecting_but_a_drag_over_headers_does_not()
    {
        // Upstream: the header's click sorts as well (a warning recommends headerSortClickElement "icon").
        var (t, v, c) = Setup(o => o.Columns[1].HeaderSort = true);
        var age = HeaderAt(v, t.GetColumn("age")!);
        var col = HeaderAt(v, t.GetColumn("col")!);
        Press(c, age);
        Assert.Equal(SortDirection.Asc, t.GetColumn("age")!.SortDirection);
        c.PointerDown(age.X, age.Y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(col.X, col.Y, primaryDown: true, KeyModifiers.None);
        c.PointerMove(age.X, age.Y, primaryDown: true, KeyModifiers.None);
        c.PointerUp(age.X, age.Y, PointerButton.Left, KeyModifiers.None);
        Assert.Equal(SortDirection.Asc, t.GetColumn("age")!.SortDirection);
    }

    [Fact]
    public void Resizing_a_selected_column_resizes_every_selected_column()
    {
        // Upstream handleColumnResized while selecting "column".
        var (t, v, c) = Setup();
        var age = HeaderAt(v, t.GetColumn("age")!);
        var col = HeaderAt(v, t.GetColumn("col")!);
        c.PointerDown(age.X, age.Y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(col.X, col.Y, primaryDown: true, KeyModifiers.None);
        c.PointerUp(col.X, col.Y, PointerButton.Left, KeyModifiers.None);
        t.GetColumn("age")!.SetWidth(150);
        t.SelectRange.ColumnResized(t.GetColumn("age")!);
        Assert.Equal(150, t.GetColumn("col")!.Width);
        Assert.Equal(100, t.GetColumn("dob")!.Width);
    }

    [Fact]
    public void Moving_a_column_selects_it()
    {
        var (t, v, c) = Setup(o => o.MovableColumns = true);
        var age = HeaderAt(v, t.GetColumn("age")!);
        var dob = HeaderAt(v, t.GetColumn("dob")!);
        Press(c, age); // selects the column; a second press keeps it, so dragging moves it
        c.PointerDown(age.X, age.Y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(dob.X + 30, dob.Y, primaryDown: true, KeyModifiers.None);
        c.PointerUp(dob.X + 30, dob.Y, PointerButton.Left, KeyModifiers.None);
        Assert.Equal(new[] { "name", "col", "dob", "age", "rating" }, t.GetColumns().Skip(1).Select(x => x.Field));
        Assert.Equal((0, 4, 4, 4), Box(t.SelectRange.ActiveRange!));
    }

    [Fact]
    public void Columns_rows_and_everything_can_be_selected_from_code()
    {
        // Gridulator addition: upstream selects whole columns and rows only with the mouse.
        var (t, _, _) = Setup();
        Assert.Equal((0, 2, 4, 3), Box(t.SelectRange.SelectColumns(t.GetColumn("age")!, t.GetColumn("col"))));
        Assert.Equal(RangeSelecting.Column, t.SelectRange.Selecting);
        Assert.Equal((1, 1, 2, 5), Box(t.SelectRange.SelectRows(t.GetRow(2)!, t.GetRow(3))));
        Assert.Equal(RangeSelecting.Row, t.SelectRange.Selecting);
        Assert.Single(t.SelectRange.Ranges);
        t.SelectRange.SelectAll();
        Assert.Equal((0, 1, 4, 5), Box(Assert.Single(t.SelectRange.Ranges)));
        Assert.Equal(RangeSelecting.All, t.SelectRange.Selecting);
        t.SelectRange.AddRange(t.GetRow(1)!.GetCell("age")!);
        Assert.Equal(RangeSelecting.Cell, t.SelectRange.Selecting);
        Assert.Throws<ArgumentException>(() => t.SelectRange.SelectColumns(new GridTable(new TableOptions { Columns = TestData.PeopleColumns() }).GetColumn("age")!));
    }

    // ---- export (columnLookups.range / rowLookups.range) ----

    [Fact]
    public void Range_export_uses_the_rows_and_columns_of_the_active_range()
    {
        var (t, _, _) = Setup();
        t.SelectRange.AddRange(t.GetRow(2)!.GetCell("age")!, t.GetRow(3)!.GetCell("col")!);
        var list = t.Export.GetExportList(new ExportOptions { Range = ExportRowRange.Range });
        Assert.Equal(new[] { "Age", "Color" }, list[0].Cells.Select(x => x!.Text));
        Assert.Equal(new object?[] { 1, "blue" }, list[1].Cells.Select(x => x!.Value));
        Assert.Equal(new object?[] { 42, "green" }, list[2].Cells.Select(x => x!.Value));
        Assert.Equal(3, list.Count);
    }

    [Fact]
    public void Range_export_puts_the_row_header_first_when_it_is_exported()
    {
        var (t, _, _) = Setup(o => o.RowHeader!.Download = true);
        t.SelectRange.AddRange(t.GetRow(1)!.GetCell("rating")!);
        var row = t.Export.GetExportList(new ExportOptions { Range = ExportRowRange.Range, ColumnHeaders = false }).Single();
        Assert.Equal(new[] { "1", "5" }, row.Cells.Select(x => x!.Text));

        var without = t.Export.GetExportList(new ExportOptions { Range = ExportRowRange.Range, ColumnHeaders = false, RowHeaders = false }).Single();
        Assert.Equal(new[] { "5" }, without.Cells.Select(x => x!.Text));
    }

    [Fact]
    public void Range_export_is_empty_without_ranges()
    {
        var (t, _, _) = Setup(o => o.SelectableRange = 0);
        Assert.Empty(t.Export.GetExportList(new ExportOptions { Range = ExportRowRange.Range, ColumnHeaders = false }));
    }

    // ---- painting ----

    [Fact]
    public void Painting_selected_headers_and_the_row_header()
    {
        var (t, v, c) = Setup();
        var theme = v.Theme;
        Press(c, CellAt(v, 1, 0));
        var canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        Assert.Contains(canvas.FillList, f => f.Color == theme.RangeHeaderSelectedBackground);
        Assert.Contains(canvas.FillList, f => f.Color == theme.RangeHeaderHighlightBackground);

        Press(c, CellAt(v, 1, 1));
        canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        Assert.DoesNotContain(canvas.FillList, f => f.Color == theme.RangeHeaderSelectedBackground);
        Assert.Equal(0, canvas.ClipDepth);
    }
}
