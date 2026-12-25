using Gridulator.Input;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

/// <summary>
/// FrozenRows module (upstream src/js/modules/FrozenRows/FrozenRows.js, test/unit/modules/FrozenRows*.spec.js).
/// </summary>
public class FrozenRowsTests
{
    private static List<object?> FrozenIds(GridTable t) => t.FrozenRows.Rows.Select(r => r.Index).ToList();

    private static (GridTable T, GridView V, GridController C) Setup(Action<TableOptions>? configure = null)
    {
        var t = TestData.PeopleTable(o =>
        {
            foreach (var c in o.Columns) c.Width = 100;
            configure?.Invoke(o);
        });
        var v = new GridView(t);
        v.SetViewport(800, 300);
        return (t, v, new GridController(v, new FakeHost()));
    }

    // ---- module (FrozenRows.spec.js) ----

    [Fact]
    public void Defaults_freeze_nothing_and_field_is_id()
    {
        var o = new TableOptions();
        Assert.Equal(0, o.FrozenRows);
        Assert.Null(o.FrozenRowsValues);
        Assert.Null(o.FrozenRowsFunction);
        Assert.Equal("id", o.FrozenRowsField);

        var t = TestData.PeopleTable();
        Assert.False(t.FrozenRows.HasFrozenRows);
        Assert.Equal("frozenRows", t.FrozenRows.Name);
    }

    [Fact]
    public void Freeze_adds_row_and_removes_it_from_display_rows()
    {
        var t = TestData.PeopleTable();
        var row = t.GetRow(2)!;

        row.Freeze();

        Assert.True(row.IsFrozen);
        Assert.True(t.FrozenRows.HasFrozenRows);
        Assert.Equal(new object?[] { 2 }, FrozenIds(t));
        // Upstream getRows display handler (priority 10) filters frozen rows out of the display data.
        Assert.Equal(new object?[] { 1, 3, 4, 5 }, t.Ids());
        // Display positions skip the frozen row.
        Assert.Equal(0, row.Position);
        Assert.Equal(2, t.GetRow(3)!.Position);
    }

    [Fact]
    public void Freezing_an_already_frozen_row_does_nothing()
    {
        // Upstream: console.warn("Freeze Error - Row is already frozen") and no change.
        var t = TestData.PeopleTable();
        var row = t.GetRow(1)!;
        row.Freeze();
        row.Freeze();
        Assert.Equal(new object?[] { 1 }, FrozenIds(t));
    }

    [Fact]
    public void Unfreeze_returns_row_to_display_rows_in_its_place()
    {
        var t = TestData.PeopleTable();
        var row = t.GetRow(3)!;
        row.Freeze();
        row.Unfreeze();

        Assert.False(row.IsFrozen);
        Assert.False(t.FrozenRows.HasFrozenRows);
        Assert.Equal(new object?[] { 1, 2, 3, 4, 5 }, t.Ids());

        // Upstream: console.warn("Freeze Error - Row is already unfrozen") and no change.
        row.Unfreeze();
        Assert.Equal(new object?[] { 1, 2, 3, 4, 5 }, t.Ids());
    }

    [Fact]
    public void Frozen_rows_keep_the_order_they_were_frozen_in()
    {
        var t = TestData.PeopleTable();
        t.GetRow(4)!.Freeze();
        t.GetRow(2)!.Freeze();
        Assert.Equal(new object?[] { 4, 2 }, FrozenIds(t));
    }

    [Fact]
    public void Deleting_a_frozen_row_detaches_it()
    {
        var t = TestData.PeopleTable();
        var row = t.GetRow(2)!;
        row.Freeze();
        row.Delete();
        Assert.False(t.FrozenRows.HasFrozenRows);
        Assert.False(row.IsFrozen);
    }

    // ---- options (initializeRow) ----

    [Fact]
    public void Number_option_freezes_the_first_rows_in_display_order()
    {
        var t = TestData.PeopleTable(o => o.FrozenRows = 2);
        Assert.Equal(new object?[] { 1, 2 }, FrozenIds(t));
        Assert.Equal(new object?[] { 3, 4, 5 }, t.Ids());
    }

    [Fact]
    public void Number_option_uses_sorted_positions_and_freezes_in_load_order()
    {
        // Upstream iterates rowManager.getRows() (load order) and checks row.getPosition() (display position).
        // Ages: 1=12, 2=1, 3=42, 4=125, 5=16 -> ascending order 2, 1, 5, 3, 4.
        var t = TestData.PeopleTable(o =>
        {
            o.FrozenRows = 2;
            o.InitialSort = new List<SortSpec> { new("age", SortDirection.Asc) };
        });
        Assert.Equal(new object?[] { 1, 2 }, FrozenIds(t));
        Assert.Equal(new object?[] { 5, 3, 4 }, t.Ids());
    }

    [Fact]
    public void Number_option_skips_filtered_out_rows()
    {
        // A row that is not displayed has no position (upstream getPosition() returns false).
        var t = TestData.PeopleTable(o =>
        {
            o.FrozenRows = 1;
            o.InitialFilter = new List<FilterSpec> { new("age", ">", 13) };
        });
        Assert.Equal(new object?[] { 3 }, FrozenIds(t));
    }

    [Fact]
    public void Number_option_does_not_freeze_added_rows()
    {
        // Upstream dispatches "row-added" before the pipelines run, so the new row has no position yet.
        var t = TestData.PeopleTable(o => o.FrozenRows = 3);
        t.GetRow(1)!.Unfreeze();
        var added = t.AddRow(TestData.Row(("id", 6), ("name", "New")), top: true);
        Assert.False(added.IsFrozen);
        Assert.Equal(new object?[] { 2, 3 }, FrozenIds(t));
    }

    [Fact]
    public void Values_option_matches_frozenRowsField()
    {
        var t = TestData.PeopleTable(o => o.FrozenRowsValues = new List<object?> { 5, 1, 7 });
        Assert.Equal(new object?[] { 1, 5 }, FrozenIds(t));

        var t2 = TestData.PeopleTable(o =>
        {
            o.FrozenRowsField = "col";
            o.FrozenRowsValues = new List<object?> { "green" };
        });
        Assert.Equal(new object?[] { 3 }, FrozenIds(t2));
    }

    [Fact]
    public void Values_option_compares_numbers_by_value_but_does_not_convert_strings()
    {
        // Array.includes: 5L matches the int 5, the string "2" does not match the number 2.
        var t = TestData.PeopleTable(o => o.FrozenRowsValues = new List<object?> { 5L, "2" });
        Assert.Equal(new object?[] { 5 }, FrozenIds(t));
    }

    [Fact]
    public void Function_option_is_called_for_each_row_and_added_rows()
    {
        var t = TestData.PeopleTable(o => o.FrozenRowsFunction = r => r.GetValue("age") is int age && age > 40);
        Assert.Equal(new object?[] { 3, 4 }, FrozenIds(t));

        var added = t.AddRow(TestData.Row(("id", 6), ("name", "Old"), ("age", 90)));
        Assert.True(added.IsFrozen);
        Assert.False(t.AddRow(TestData.Row(("id", 7), ("name", "Young"), ("age", 9))).IsFrozen);
    }

    [Fact]
    public void Loading_new_data_replaces_the_frozen_rows()
    {
        // Upstream wipes (and so detaches) every row on load, then applies the option again ("data-processed").
        var t = TestData.PeopleTable(o => o.FrozenRows = 1);
        t.GetRow(4)!.Freeze();
        t.SetData(TestData.People().Skip(2).ToList());
        Assert.Equal(new object?[] { 3 }, FrozenIds(t));

        t.ReplaceData(TestData.People());
        Assert.Equal(new object?[] { 1 }, FrozenIds(t));
    }

    [Fact]
    public void Frozen_rows_ignore_filters_and_stay_out_of_pages_but_count_in_calcs()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.Pagination = true;
            o.PaginationSize = 2;
            o.Columns[1].BottomCalc = "count";
        });
        t.GetRow(1)!.Freeze();

        // Paging (priority 50) runs after the frozen rows were removed.
        Assert.Equal(new object?[] { 2, 3 }, t.Ids());
        Assert.Equal(2, t.Pages.MaxPage);

        // Filters run before the display pipeline: a frozen row that does not match stays frozen.
        t.Filter.SetFilter("age", ">", 13);
        Assert.Equal(new object?[] { 1 }, FrozenIds(t));
        Assert.Equal(new object?[] { 3, 4 }, t.Ids());

        // Calcs use the active (filtered) rows, which still include frozen rows that match.
        t.Filter.ClearFilter();
        Assert.Equal(5, Convert.ToInt32(t.Calcs.BottomRow!.GetValue(t.GetColumn("age")!), System.Globalization.CultureInfo.InvariantCulture));
    }

    [Fact]
    public void GetRows_display_excludes_frozen_rows_and_all_includes_them()
    {
        var t = TestData.PeopleTable();
        t.GetRow(1)!.Freeze();
        Assert.DoesNotContain(t.GetRow(1), t.GetRows(RowRange.Display));
        Assert.Contains(t.GetRow(1), t.GetRows(RowRange.Active));
        Assert.Contains(t.GetRow(1), t.GetRows(RowRange.All));
    }

    // ---- view ----

    [Fact]
    public void View_puts_frozen_rows_below_header_and_top_calcs_and_moves_the_body_down()
    {
        var (t, v, _) = Setup(o => o.Columns[1].TopCalc = "sum");
        var bodyTop = v.BodyRect.Y;
        t.GetRow(1)!.Freeze();
        t.GetRow(2)!.Freeze();
        v.Update();

        // Upstream inserts the frozen rows holder after the headers before the top calc row is inserted there,
        // so the order is header, top calcs, frozen rows.
        Assert.Equal(v.HeaderHeight + v.TopCalcHeight, v.FrozenRowsRect.Y);
        Assert.Equal(2 * v.RowHeight, v.FrozenRowsHeight);
        Assert.Equal(bodyTop + (2 * v.RowHeight), v.BodyRect.Y);
        Assert.Equal(3, v.Rows.Count);
        Assert.Equal(new[] { t.GetRow(1)!, t.GetRow(2)! }, v.FrozenRows);

        var cell = t.GetRow(2)!.GetCell("age")!;
        Assert.Equal(new GridRect(100, v.FrozenRowsRect.Y + v.RowHeight, 100, v.RowHeight), v.GetCellRect(cell));
    }

    [Fact]
    public void Frozen_rows_do_not_scroll_vertically_but_scroll_horizontally()
    {
        var (t, v, _) = Setup(o =>
        {
            o.Data = Enumerable.Range(1, 100).Select(i => TestData.Row(("id", i), ("name", "N" + i), ("age", i))).ToList();
            foreach (var c in o.Columns) c.Width = 400;
        });
        t.GetRow(1)!.Freeze();
        v.Update();
        var cell = t.GetRow(1)!.GetCell("age")!;
        var before = v.GetCellRect(cell);

        v.SetScroll(150, 500);

        var after = v.GetCellRect(cell);
        Assert.Equal(before.Y, after.Y);
        Assert.Equal(before.X - 150, after.X);
        // The scroll range only covers the scrolling rows.
        Assert.Equal((99 * v.RowHeight) - v.BodyRect.Height, v.MaxScrollY);
    }

    [Fact]
    public void Virtual_range_starts_below_the_frozen_rows()
    {
        var (t, v, _) = Setup(o =>
            o.Data = Enumerable.Range(1, 100).Select(i => TestData.Row(("id", i), ("name", "N" + i), ("age", i))).ToList());
        t.GetRow(1)!.Freeze();
        t.GetRow(2)!.Freeze();
        v.Update();
        var (first, last) = v.VisibleRowRange();
        Assert.Equal(0, first);
        Assert.Same(t.GetRow(3), v.Rows[first]);
        // The body is shorter by the frozen rows, so fewer rows are visible.
        Assert.Equal((int)Math.Floor(v.BodyRect.Height / v.RowHeight), last);
    }

    [Fact]
    public void HitTest_finds_cells_of_frozen_rows()
    {
        var (t, v, _) = Setup();
        t.GetRow(4)!.Freeze();
        v.Update();
        var y = v.FrozenRowsRect.Y + 3;

        var hit = v.HitTest(150, y);
        Assert.Equal(HitArea.Cell, hit.Area);
        Assert.Same(t.GetRow(4), hit.Row);
        Assert.Equal("age", hit.Column!.Field);
        Assert.Same(t.GetRow(4), v.GetRowAt(700, y));

        // The first scrolling row is right below the band.
        Assert.Same(t.GetRow(1), v.GetCellAt(50, v.BodyRect.Y + 3)!.Row);
    }

    [Fact]
    public void ScrollToRow_on_a_frozen_row_does_not_scroll()
    {
        var (t, v, _) = Setup(o =>
            o.Data = Enumerable.Range(1, 100).Select(i => TestData.Row(("id", i), ("name", "N" + i), ("age", i))).ToList());
        t.GetRow(1)!.Freeze();
        v.SetScroll(0, 300);
        v.ScrollToRow(t.GetRow(1)!);
        Assert.Equal(300, v.ScrollY);
    }

    [Fact]
    public void Painter_draws_frozen_rows()
    {
        var (t, v, _) = Setup();
        t.GetRow(3)!.Freeze();
        var canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        Assert.Contains("Christine Lobowski", canvas.Texts);
        Assert.Equal(0, canvas.ClipDepth);
    }

    // ---- input ----

    [Fact]
    public void Click_on_a_frozen_cell_selects_the_row_and_focuses_the_cell()
    {
        var (t, v, c) = Setup(o => o.SelectableRows = true);
        var row = t.GetRow(2)!;
        row.Freeze();
        v.Update();
        var y = v.FrozenRowsRect.Y + 3;
        c.PointerDown(150, y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerUp(150, y, PointerButton.Left, KeyModifiers.None);
        Assert.True(row.IsSelected);
        Assert.Same(row.GetCell("age"), v.FocusedCell);
    }

    [Fact]
    public void Shift_click_on_a_frozen_row_selects_only_that_row()
    {
        var (t, v, c) = Setup(o => o.SelectableRows = true);
        var row = t.GetRow(2)!;
        row.Freeze();
        v.Update();
        var y = v.FrozenRowsRect.Y + 3;
        c.PointerDown(150, y, PointerButton.Left, KeyModifiers.Shift, 1);
        c.PointerUp(150, y, PointerButton.Left, KeyModifiers.Shift);
        Assert.Equal(new[] { row }, t.Selection.SelectedRows);
    }

    [Fact]
    public void Arrow_keys_move_between_frozen_rows_and_the_body()
    {
        // Differs from Tabulator: its navigation only walks the display rows, so frozen rows cannot be reached by keys.
        var (t, v, c) = Setup();
        t.GetRow(3)!.Freeze();
        v.Update();
        var frozen = t.GetRow(3)!.GetCell("name")!;
        c.FocusCell(frozen);

        c.KeyDown(GridKey.Down, KeyModifiers.None);
        Assert.Same(t.GetRow(1)!.GetCell("name"), v.FocusedCell);

        c.KeyDown(GridKey.Up, KeyModifiers.None);
        Assert.Same(frozen, v.FocusedCell);
    }

    [Fact]
    public void Frozen_cells_can_be_edited()
    {
        var (t, v, c) = Setup(o => o.Columns[0].Editor = "input");
        var row = t.GetRow(5)!;
        row.Freeze();
        v.Update();
        var y = v.FrozenRowsRect.Y + 3;
        c.PointerDown(20, y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerUp(20, y, PointerButton.Left, KeyModifiers.None);

        var cell = row.GetCell("name")!;
        Assert.Same(cell, t.Edit.EditingCell);
        Assert.Equal(v.FrozenRowsRect.Y, v.GetCellRect(cell).Y);
        Assert.True(c.CommitEditor("Changed", EditorExit.Commit));
        Assert.Equal("Changed", cell.Value);
    }
}
