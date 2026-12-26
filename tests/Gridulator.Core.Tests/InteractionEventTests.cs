using Gridulator.Input;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

/// <summary>
/// Row events (Tabulator Interaction module: rowClick, rowDblClick, rowContext, rowMouseEnter/Leave), cellContext,
/// hit testing, focused-cell changes, column add/delete events and clipboardPasteError.
/// </summary>
public class InteractionEventTests
{
    private sealed class Host : IGridHost
    {
        public bool CommitResult { get; set; } = true;

        public void SetCursor(GridCursor cursor) { }

        public string? GetClipboardText() => null;

        public void SetClipboardText(string text) { }

        public void ShowHeaderFilterEditor(Column column, GridRect bounds) { }

        public bool CommitActiveEditor() => CommitResult;

        public void FocusGrid() { }

        public void ShowMenu(Gridulator.Modules.GridMenu menu, double x, double y) { }

        public void ShowPopup(Gridulator.Modules.GridPopup popup, double x, double y) { }
    }

    private static (GridTable T, GridView V, GridController C, Host H) Setup(Action<TableOptions>? configure = null)
    {
        var t = TestData.PeopleTable(o =>
        {
            foreach (var c in o.Columns) c.Width = 100;
            configure?.Invoke(o);
        });
        var v = new GridView(t);
        v.SetViewport(800, 400);
        var h = new Host();
        return (t, v, new GridController(v, h), h);
    }

    private static void Click(GridController c, double x, double y, PointerButton button = PointerButton.Left, KeyModifiers m = KeyModifiers.None)
    {
        c.PointerDown(x, y, button, m, 1);
        c.PointerUp(x, y, button, m);
    }

    private static double RowY(GridView v, int index) => v.GetRowViewTop(index) + 3;

    [Fact]
    public void RowClick_follows_CellClick_with_row_cell_and_modifiers()
    {
        var (t, v, c, _) = Setup();
        var log = new List<string>();
        RowClickEventArgs? args = null;
        t.CellClick += (_, e) => log.Add("cell:" + e.Cell.Field);
        t.RowClick += (_, e) =>
        {
            log.Add("row:" + e.Row.Index);
            args = e;
        };

        Click(c, 150, RowY(v, 2), m: KeyModifiers.Control);

        // Upstream dispatches cell-click before row-click for the same browser event.
        Assert.Equal(new[] { "cell:age", "row:3" }, log);
        Assert.Equal("age", args!.Cell.Field);
        Assert.Same(args.Cell.Row, args.Row);
        Assert.Equal(KeyModifiers.Control, args.Modifiers);
    }

    [Fact]
    public void RowClick_is_not_raised_for_group_headers_header_or_empty_area()
    {
        var (t, v, c, _) = Setup(o => o.GroupBy = new[] { "rating" });
        var clicks = 0;
        t.RowClick += (_, _) => clicks++;
        Click(c, 50, RowY(v, 0)); // group header
        Click(c, 50, 5); // column header
        Click(c, 600, RowY(v, 1)); // right of the last column
        Click(c, 50, 390); // below the rows
        Assert.Equal(0, clicks);
        Click(c, 50, RowY(v, 1)); // first data row of the first group
        Assert.Equal(1, clicks);
    }

    [Fact]
    public void RowClick_is_raised_when_the_click_opens_an_editor()
    {
        // Differs from Tabulator: upstream's editor stops the click event when it opens, so cellClick and rowClick are
        // not raised there. Gridulator raises CellClick (existing behaviour) and RowClick, then opens the editor.
        var (t, v, c, _) = Setup(o => o.Columns[0].Editor = "input");
        Row? clicked = null;
        t.RowClick += (_, e) => clicked = e.Row;
        Click(c, 50, RowY(v, 0));
        Assert.Equal(1, clicked!.Index);
        Assert.Equal("name", t.Edit.EditingCell!.Field);
    }

    [Fact]
    public void RowDoubleClick_follows_CellDoubleClick()
    {
        var (t, v, c, _) = Setup();
        var log = new List<string>();
        t.CellDoubleClick += (_, e) => log.Add("cell:" + e.Cell.Field);
        t.RowDoubleClick += (_, e) => log.Add("row:" + e.Row.Index + ":" + e.Cell.Field);
        c.PointerDown(250, RowY(v, 1), PointerButton.Left, KeyModifiers.None, 1);
        c.PointerUp(250, RowY(v, 1), PointerButton.Left, KeyModifiers.None);
        c.PointerDown(250, RowY(v, 1), PointerButton.Left, KeyModifiers.None, 2);
        c.PointerUp(250, RowY(v, 1), PointerButton.Left, KeyModifiers.None);
        Assert.Equal(new[] { "cell:col", "row:2:col" }, log);
    }

    [Fact]
    public void Right_click_raises_CellContextMenu_then_RowContextMenu_without_selecting_or_focusing()
    {
        var (t, v, c, _) = Setup(o => o.SelectableRows = true);
        var log = new List<string>();
        t.CellContextMenu += (_, e) => log.Add("cell:" + e.Cell.Field);
        t.RowContextMenu += (_, e) => log.Add("row:" + e.Row.Index);
        t.CellClick += (_, _) => log.Add("click");
        t.RowClick += (_, _) => log.Add("rowclick");

        Click(c, 350, RowY(v, 3), PointerButton.Right);

        Assert.Equal(new[] { "cell:dob", "row:4" }, log);
        Assert.Empty(t.Selection.SelectedRows);
        Assert.Null(v.FocusedCell);
    }

    [Fact]
    public void Right_click_released_over_another_cell_raises_nothing()
    {
        var (t, v, c, _) = Setup();
        var raised = 0;
        t.CellContextMenu += (_, _) => raised++;
        t.RowContextMenu += (_, _) => raised++;
        c.PointerDown(50, RowY(v, 0), PointerButton.Right, KeyModifiers.None, 1);
        c.PointerUp(50, RowY(v, 2), PointerButton.Right, KeyModifiers.None);
        Click(c, 50, 5, PointerButton.Right); // header
        Assert.Equal(0, raised);
    }

    [Fact]
    public void RowMouseEnter_and_RowMouseLeave_follow_the_pointer()
    {
        var (t, v, c, _) = Setup(o => o.GroupBy = new[] { "rating" });
        var log = new List<string>();
        t.RowMouseEnter += (_, e) => log.Add("enter:" + e.Row.Index);
        t.RowMouseLeave += (_, e) => log.Add("leave:" + e.Row.Index);

        c.PointerMove(50, RowY(v, 0), false, KeyModifiers.None); // group header: not a data row
        c.PointerMove(50, RowY(v, 1), false, KeyModifiers.None); // first data row (id 1, rating 5)
        c.PointerMove(150, RowY(v, 1), false, KeyModifiers.None); // same row, another cell
        c.PointerMove(50, RowY(v, 2), false, KeyModifiers.None); // next group header
        c.PointerMove(50, RowY(v, 3), false, KeyModifiers.None);
        c.PointerLeave();

        var first = (int)v.Rows.OfType<Row>().First().Index!;
        var second = (int)v.Rows.OfType<Row>().ElementAt(1).Index!;
        Assert.Equal(new[] { "enter:" + first, "leave:" + first, "enter:" + second, "leave:" + second }, log);
    }

    [Fact]
    public void Header_events_double_click_right_click_and_hover()
    {
        // Upstream headerClick (each click), headerDblClick, headerContext, headerMouseEnter/Leave.
        var (t, v, c, _) = Setup();
        var log = new List<string>();
        t.HeaderClick += (_, e) => log.Add("click:" + e.Column.Field);
        t.HeaderDoubleClick += (_, e) => log.Add("dbl:" + e.Column.Field);
        t.HeaderContextMenu += (_, e) => log.Add("context:" + e.Column.Field);
        t.HeaderMouseEnter += (_, e) => log.Add("enter:" + e.Column.Field);
        t.HeaderMouseLeave += (_, e) => log.Add("leave:" + e.Column.Field);

        c.PointerMove(50, 5, false, KeyModifiers.None);
        c.PointerDown(50, 5, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerUp(50, 5, PointerButton.Left, KeyModifiers.None);
        c.PointerDown(50, 5, PointerButton.Left, KeyModifiers.None, 2);
        c.PointerUp(50, 5, PointerButton.Left, KeyModifiers.None);
        Click(c, 150, 5, PointerButton.Right); // no move between: the hover follows the move only
        c.PointerMove(150, 5, false, KeyModifiers.None);
        c.PointerMove(50, RowY(v, 0), false, KeyModifiers.None);

        Assert.Equal(new[] { "enter:name", "click:name", "click:name", "dbl:name", "context:age", "leave:name", "enter:age", "leave:age" }, log);
    }

    [Fact]
    public void CellMouseEnter_and_CellMouseLeave_follow_the_pointer()
    {
        var (t, v, c, _) = Setup();
        var log = new List<string>();
        t.CellMouseEnter += (_, e) => log.Add("enter:" + e.Cell.Field);
        t.CellMouseLeave += (_, e) => log.Add("leave:" + e.Cell.Field);

        c.PointerMove(50, RowY(v, 0), false, KeyModifiers.None);
        c.PointerMove(60, RowY(v, 0), false, KeyModifiers.None); // same cell
        c.PointerMove(150, RowY(v, 0), false, KeyModifiers.None);
        c.PointerLeave();

        Assert.Equal(new[] { "enter:name", "leave:name", "enter:age", "leave:age" }, log);
    }

    [Fact]
    public void Group_events_click_double_click_right_click_and_hover()
    {
        // Upstream groupClick, groupDblClick, groupContext, groupMouseEnter/Leave.
        var (t, v, c, _) = Setup(o => o.GroupBy = new[] { "rating" });
        var log = new List<string>();
        t.GroupClick += (_, e) => log.Add("click:" + e.Group.Key);
        t.GroupDoubleClick += (_, e) => log.Add("dbl:" + e.Group.Key);
        t.GroupContextMenu += (_, e) => log.Add("context:" + e.Group.Key);
        t.GroupMouseEnter += (_, e) => log.Add("enter:" + e.Group.Key);
        t.GroupMouseLeave += (_, e) => log.Add("leave:" + e.Group.Key);
        var key = ((GroupRow)v.Rows[0]).Key;

        c.PointerMove(50, RowY(v, 0), false, KeyModifiers.None);
        c.PointerDown(50, RowY(v, 0), PointerButton.Left, KeyModifiers.None, 1);
        c.PointerUp(50, RowY(v, 0), PointerButton.Left, KeyModifiers.None);
        c.PointerDown(50, RowY(v, 0), PointerButton.Left, KeyModifiers.None, 2);
        c.PointerUp(50, RowY(v, 0), PointerButton.Left, KeyModifiers.None);
        Click(c, 50, RowY(v, 0), PointerButton.Right);
        c.PointerLeave();

        Assert.Equal(new[] { "enter:" + key, "click:" + key, "click:" + key, "dbl:" + key, "context:" + key, "leave:" + key }, log);
    }

    [Fact]
    public void FocusedCellChanged_reports_old_and_new_cell()
    {
        var (t, v, c, _) = Setup();
        var log = new List<FocusedCellChangedEventArgs>();
        t.FocusedCellChanged += (_, e) => log.Add(e);

        Click(c, 50, RowY(v, 0));
        Click(c, 50, RowY(v, 0)); // same cell: no event
        c.KeyDown(GridKey.Right, KeyModifiers.None);

        Assert.Equal(2, log.Count);
        Assert.Null(log[0].OldCell);
        Assert.Equal((1, "name"), ((int)log[0].NewCell!.Row.Index!, log[0].NewCell!.Field));
        Assert.Same(log[0].NewCell, log[1].OldCell);
        Assert.Equal("age", log[1].NewCell!.Field);
    }

    [Fact]
    public void FocusedCellChanged_is_raised_when_the_focused_row_is_deleted_or_column_hidden()
    {
        var (t, v, c, _) = Setup();
        c.FocusCell(t.GetRow(2)!.GetCell("age"));
        var log = new List<FocusedCellChangedEventArgs>();
        t.FocusedCellChanged += (_, e) => log.Add(e);

        t.GetColumn("age")!.Hide();
        Assert.Single(log);
        Assert.Equal("age", log[0].OldCell!.Field);
        Assert.Null(log[0].NewCell);
        Assert.Null(v.FocusedCell);

        c.FocusCell(t.GetRow(2)!.GetCell("name"));
        t.DeleteRow(t.GetRow(2)!);
        Assert.Equal(3, log.Count);
        Assert.Null(log[2].NewCell);
    }

    [Fact]
    public void FocusCell_validates_the_cell_and_commits_the_editor()
    {
        var (t, v, c, h) = Setup(o =>
        {
            o.Columns[0].Editor = "input";
            o.Pagination = true;
            o.PaginationSize = 2;
        });
        var other = TestData.PeopleTable();
        Assert.Throws<ArgumentException>(() => c.FocusCell(other.GetRow(1)!.GetCell("name")));
        Assert.Throws<ArgumentException>(() => c.FocusCell(t.GetRow(5)!.GetCell("name"))); // not on the current page

        Assert.True(c.FocusCell(t.GetRow(2)!.GetCell("age")));
        Assert.Equal("age", v.FocusedCell!.Field);

        c.BeginEdit(t.GetRow(1)!.GetCell("name")!, null);
        h.CommitResult = false; // blocking validation keeps the editor
        Assert.False(c.FocusCell(t.GetRow(2)!.GetCell("age")));
        Assert.Equal("name", v.FocusedCell!.Field);

        h.CommitResult = true;
        Assert.True(c.FocusCell(null));
        Assert.Null(v.FocusedCell);
    }

    [Fact]
    public void Hit_testing_returns_cell_row_and_column()
    {
        var (t, v, _, _) = Setup(o => o.GroupBy = new[] { "rating" });
        var firstRow = v.Rows.OfType<Row>().First();

        Assert.Same(firstRow.GetCell("age"), v.GetCellAt(150, RowY(v, 1)));
        Assert.Same(firstRow, v.GetRowAt(150, RowY(v, 1)));
        Assert.Equal("age", v.GetColumnAt(150, RowY(v, 1))!.Field);

        // Right of the last column: still the row, but no cell or column.
        Assert.Null(v.GetCellAt(600, RowY(v, 1)));
        Assert.Same(firstRow, v.GetRowAt(600, RowY(v, 1)));
        Assert.Null(v.GetColumnAt(600, RowY(v, 1)));

        // Header: the column only.
        Assert.Null(v.GetCellAt(150, 5));
        Assert.Null(v.GetRowAt(150, 5));
        Assert.Equal("age", v.GetColumnAt(150, 5)!.Field);

        // Group header: nothing.
        Assert.Null(v.GetCellAt(150, RowY(v, 0)));
        Assert.Null(v.GetRowAt(150, RowY(v, 0)));
        Assert.Null(v.GetColumnAt(150, RowY(v, 0)));

        // Outside the control.
        Assert.Null(v.GetCellAt(-1, -1));
        Assert.Null(v.GetColumnAt(900, 5));
    }

    [Fact]
    public void Hit_testing_follows_scrolling()
    {
        var (t, v, _, _) = Setup(o =>
        {
            o.Data = Enumerable.Range(1, 100).Select(i => TestData.Row(("id", i), ("name", "N" + i))).ToList();
        });
        v.SetScroll(0, v.RowHeight * 10);
        Assert.Equal(11, v.GetRowAt(50, v.BodyRect.Y + 3)!.Index);
    }

    [Fact]
    public void AddColumn_and_DeleteColumn_raise_events()
    {
        // Tabulator has no columnAdded / columnDeleted events; Gridulator adds them.
        var t = TestData.PeopleTable();
        var log = new List<string>();
        t.ColumnAdded += (_, e) => log.Add("added:" + e.Column.Field);
        t.ColumnDeleted += (_, e) => log.Add("deleted:" + e.Column.Field);

        var extra = t.AddColumn(new ColumnDefinition("Extra", "extra"));
        t.DeleteColumn(extra);
        t.DeleteColumn(extra); // no longer in the table: no event

        Assert.Equal(new[] { "added:extra", "deleted:extra" }, log);
    }

    [Theory]
    [InlineData("insert")]
    [InlineData("update")]
    [InlineData("replace")]
    public void PasteError_is_raised_for_a_single_value_with_a_row_action(string action)
    {
        // Upstream: the "table" paste parser returns false for a single value and clipboardPasteError is dispatched.
        var t = TestData.PeopleTable(o => o.ClipboardPasteAction = action);
        string? error = null;
        var pasted = false;
        t.Clipboard.PasteError += (_, text) => error = text;
        t.Clipboard.Pasted += (_, _) => pasted = true;

        Assert.Empty(t.Clipboard.Paste("single"));

        Assert.Equal("single", error);
        Assert.False(pasted);
        Assert.Equal(5, t.RowManager.Rows.Count);
    }

    [Fact]
    public void PasteError_is_raised_for_range_paste_without_a_focused_cell()
    {
        // Upstream's "range" parser returns false when there is no start cell.
        var t = TestData.PeopleTable(o => o.ClipboardPasteAction = "range");
        string? error = null;
        t.Clipboard.PasteError += (_, text) => error = text;

        Assert.Empty(t.Clipboard.Paste("x"));
        Assert.Equal("x", error);

        error = null;
        Assert.Single(t.Clipboard.Paste("x", t.GetRow(1)!.GetCell("name")));
        Assert.Null(error);
        Assert.Equal("x", t.GetRow(1)!.GetValue("name"));
    }

    [Fact]
    public void PasteError_is_not_raised_for_table_text()
    {
        var t = TestData.PeopleTable(o => o.ClipboardPasteAction = "insert");
        var errors = 0;
        t.Clipboard.PasteError += (_, _) => errors++;
        Assert.Single(t.Clipboard.Paste("Name\tAge\nNew\t3"));
        Assert.Equal(0, errors);
    }
}
