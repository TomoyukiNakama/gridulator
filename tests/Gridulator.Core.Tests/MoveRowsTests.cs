// Behaviour checked against Tabulator (MIT) src/js/modules/MoveRows/MoveRows.js, core/RowManager.js (moveRow,
// moveRowActual, moveRowInArray), modules/GroupRows (rowMoving, Group.insertRow / conformRowData) and History (rowMove).
using Gridulator.Input;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

public class MoveRowsTests
{
    private static (GridTable T, GridView V, GridController C, FakeHost H) Setup(Action<TableOptions>? configure = null)
    {
        var t = TestData.PeopleTable(o =>
        {
            foreach (var c in o.Columns) c.Width = 100;
            o.MovableRows = true;
            o.History = true;
            configure?.Invoke(o);
        });
        var v = new GridView(t);
        v.SetViewport(800, 300);
        var h = new FakeHost();
        var c = new GridController(v, h);
        return (t, v, c, h);
    }

    private static double RowY(GridView v, int index, double within = 0.25) => v.GetRowViewTop(index) + (v.RowHeight * within);

    // A drag held long enough to become a row drag (upstream checkPeriod 150 ms).
    private static void Drag(GridController c, double x, double fromY, double toY)
    {
        var now = 1000;
        c.Clock = () => now;
        c.PointerDown(x, fromY, PointerButton.Left, KeyModifiers.None, 1);
        now += 200;
        c.PointerMove(x, fromY + 1, primaryDown: true, KeyModifiers.None);
        c.PointerMove(x, toY, primaryDown: true, KeyModifiers.None);
        c.PointerUp(x, toY, PointerButton.Left, KeyModifiers.None);
    }

    // ---- RowManager.moveRow ----

    [Fact]
    public void MoveRow_puts_the_row_below_or_above_the_target()
    {
        var (t, _, _, _) = Setup();
        t.MoveRow(t.GetRow(1)!, t.GetRow(3)!);
        Assert.Equal(new object?[] { 2, 3, 1, 4, 5 }, t.Ids());
        t.GetRow(5)!.Move(t.GetRow(2)!, before: true);
        Assert.Equal(new object?[] { 5, 2, 3, 1, 4 }, t.Ids());
        Assert.Equal(new object?[] { 5, 2, 3, 1, 4 }, t.GetRows(RowRange.All).Select(r => r.Index));
    }

    [Fact]
    public void MoveRow_from_code_records_no_history_and_raises_no_event()
    {
        // Upstream row.move / table.moveRow call moveRowActual, not moveRow: no "row-move" (history) and no rowMoved.
        var (t, _, _, _) = Setup();
        var moved = 0;
        t.RowMoved += (_, _) => moved++;
        t.MoveRow(t.GetRow(1)!, t.GetRow(2)!);
        Assert.Equal(0, moved);
        Assert.Equal(0, t.History.UndoSize);
    }

    [Fact]
    public void A_moved_row_keeps_its_place_in_a_filtered_table_and_the_next_sort_reorders_it()
    {
        var (t, _, _, _) = Setup();
        t.Filter.SetFilter("age", "<", 100); // hides id 4
        t.MoveRow(t.GetRow(1)!, t.GetRow(5)!);
        Assert.Equal(new object?[] { 2, 3, 5, 1 }, t.Ids());
        t.Filter.ClearFilter();
        Assert.Equal(new object?[] { 2, 3, 4, 5, 1 }, t.Ids());
        t.Sort.SetSort("age", SortDirection.Asc);
        Assert.Equal(new object?[] { 2, 1, 5, 3, 4 }, t.Ids());
    }

    [Fact]
    public void MoveRow_rejects_rows_of_another_table()
    {
        var (t, _, _, _) = Setup();
        var other = TestData.PeopleTable();
        Assert.Throws<ArgumentException>(() => t.MoveRow(other.GetRow(1)!, t.GetRow(2)!));
    }

    // ---- dragging ----

    [Fact]
    public void Dragging_a_row_down_moves_it_below_the_row_under_the_lower_half()
    {
        var (t, v, c, _) = Setup();
        var log = new List<string>();
        t.RowMoving += (_, e) => log.Add("moving:" + e.Row.Index);
        t.RowMoved += (_, e) => log.Add("moved:" + e.Row.Index);

        Drag(c, 50, RowY(v, 0), RowY(v, 2, 0.75));

        Assert.Equal(new object?[] { 2, 3, 1, 4, 5 }, t.Ids());
        Assert.Equal(new[] { "moving:1", "moved:1" }, log);
        Assert.Null(v.RowDrag);
    }

    [Fact]
    public void Dragging_a_row_up_over_the_upper_half_puts_it_above_and_one_undo_restores_it()
    {
        var (t, v, c, _) = Setup();
        Drag(c, 50, RowY(v, 4), RowY(v, 1, 0.25));
        Assert.Equal(new object?[] { 1, 5, 2, 3, 4 }, t.Ids());
        Assert.Equal(1, t.History.UndoSize);

        t.History.Undo();
        Assert.Equal(new object?[] { 1, 2, 3, 4, 5 }, t.Ids());
        t.History.Redo();
        Assert.Equal(new object?[] { 1, 5, 2, 3, 4 }, t.Ids());
    }

    [Fact]
    public void Undo_and_redo_use_the_positions_of_the_shown_rows_when_sorted()
    {
        // Upstream History rowMoved records getPosition() (the position among the shown rows), and undo moves the row
        // next to the row now at that position. With a sort, the data order differs from what is shown.
        var (t, v, c, _) = Setup(o => o.InitialSort = new List<SortSpec> { new("name", SortDirection.Asc) });
        Assert.Equal(new object?[] { 4, 3, 5, 2, 1 }, t.Ids());
        Drag(c, 50, RowY(v, 0), RowY(v, 2, 0.75));
        Assert.Equal(new object?[] { 3, 5, 4, 2, 1 }, t.Ids());

        t.History.Undo();
        Assert.Equal(new object?[] { 4, 3, 5, 2, 1 }, t.Ids());
        t.History.Redo();
        Assert.Equal(new object?[] { 3, 5, 4, 2, 1 }, t.Ids());
    }

    [Fact]
    public void A_quick_drag_without_a_handle_does_not_move_the_row()
    {
        var (t, v, c, _) = Setup();
        c.Clock = () => 1000; // no time passes
        c.PointerDown(50, RowY(v, 0), PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(50, RowY(v, 3), primaryDown: true, KeyModifiers.None);
        c.PointerUp(50, RowY(v, 3), PointerButton.Left, KeyModifiers.None);
        Assert.Equal(new object?[] { 1, 2, 3, 4, 5 }, t.Ids());
    }

    [Fact]
    public void Dropping_on_the_row_itself_cancels_the_move()
    {
        var (t, v, c, _) = Setup();
        var cancelled = 0;
        t.RowMoveCancelled += (_, _) => cancelled++;
        Drag(c, 50, RowY(v, 1), RowY(v, 1, 0.75));
        Assert.Equal(1, cancelled);
        Assert.Equal(0, t.History.UndoSize);
    }

    [Fact]
    public void With_a_handle_column_only_its_cells_start_a_drag_and_without_waiting()
    {
        var (t, v, c, _) = Setup(o => o.Columns.Insert(0, new ColumnDefinition("", "move") { RowHandle = true, Formatter = "handle", Width = 30 }));
        Drag(c, 100, RowY(v, 0), RowY(v, 3, 0.75)); // a name cell: not a handle
        Assert.Equal(new object?[] { 1, 2, 3, 4, 5 }, t.Ids());

        c.Clock = () => 5000;
        c.PointerDown(10, RowY(v, 0), PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(10, RowY(v, 3, 0.75), primaryDown: true, KeyModifiers.None);
        Assert.NotNull(v.RowDrag);
        c.PointerUp(10, RowY(v, 3, 0.75), PointerButton.Left, KeyModifiers.None);
        Assert.Equal(new object?[] { 2, 3, 4, 1, 5 }, t.Ids());
    }

    [Fact]
    public void While_dragging_the_view_draws_the_row_and_the_drop_line()
    {
        var (t, v, c, _) = Setup();
        c.Clock = () => 0;
        c.PointerDown(50, RowY(v, 0), PointerButton.Left, KeyModifiers.None, 1);
        c.Clock = () => 500;
        c.PointerMove(50, RowY(v, 2, 0.75), primaryDown: true, KeyModifiers.None);
        Assert.Same(t.GetRow(3), v.RowDrag!.Target);
        Assert.True(v.RowDrag.After);

        var canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        var lineY = v.GetRowViewTop(2) + v.GetRowHeight(t.GetRow(3)!) - 1;
        Assert.Contains(canvas.FillList, f => f.Color == v.Theme.FocusBorder && f.Rect.Y == lineY && f.Rect.Height == 3);

        // Gridulator: the line is drawn after the row that follows the pointer, which would otherwise cover it.
        var line = canvas.FillList.FindLastIndex(f => f.Color == v.Theme.FocusBorder && f.Rect.Height == 3);
        var drag = v.RowDrag!;
        var ghostY = Math.Max(v.BodyRect.Y, Math.Min(v.BodyRect.Bottom - v.RowHeight, drag.PointerY - drag.OffsetY));
        var ghostBorder = canvas.FillList.FindLastIndex(f => f.Color == v.Theme.Border && f.Rect.Height == 1 && f.Rect.Y == ghostY + v.RowHeight - 1);
        Assert.True(ghostBorder >= 0 && line > ghostBorder);
    }

    [Fact]
    public void Rows_cannot_be_dragged_without_the_option()
    {
        var (t, v, c, _) = Setup(o => o.MovableRows = false);
        Drag(c, 50, RowY(v, 0), RowY(v, 2, 0.75));
        Assert.Equal(new object?[] { 1, 2, 3, 4, 5 }, t.Ids());
    }

    // ---- groups ----

    [Fact]
    public void A_row_moved_into_another_group_takes_its_value_and_one_undo_restores_both()
    {
        // Upstream Group.insertRow conforms the row data to the new group (data[field] = key).
        var (t, v, c, _) = Setup(o => o.GroupBy = new[] { "rating" });
        // Groups by first appearance: 5 (id 1), 4 (ids 2, 3), 1 (id 4), 3 (id 5). Display: [5] 1 [4] 2 3 [1] 4 [3] 5.
        Drag(c, 50, RowY(v, 1), RowY(v, 3, 0.75)); // id 1 below id 2

        Assert.Equal(4, t.GetRow(1)!.GetCell("rating")!.Value);
        Assert.Equal(new object?[] { 2, 1, 3, 4, 5 }, t.Ids());
        Assert.Equal(1, t.History.UndoSize);

        t.History.Undo();
        Assert.Equal(5, t.GetRow(1)!.GetCell("rating")!.Value);
        Assert.Equal(new object?[] { 1, 2, 3, 4, 5 }, t.Ids());
    }

    [Fact]
    public void Dropping_on_the_lower_half_of_a_group_header_puts_the_row_first_in_the_group()
    {
        var (t, v, c, _) = Setup(o => o.GroupBy = new[] { "rating" });
        Drag(c, 50, RowY(v, 8), RowY(v, 2, 0.75)); // id 5 onto the header of group 4
        Assert.Equal(4, t.GetRow(5)!.GetCell("rating")!.Value);
        Assert.Equal(new object?[] { 1, 5, 2, 3, 4 }, t.Ids());
    }

    [Fact]
    public void Dropping_on_the_upper_half_of_a_group_header_puts_the_row_last_in_the_group_above()
    {
        var (t, v, c, _) = Setup(o => o.GroupBy = new[] { "rating" });
        Drag(c, 50, RowY(v, 8), RowY(v, 5, 0.25)); // id 5 onto the upper half of the header of group 1
        Assert.Equal(4, t.GetRow(5)!.GetCell("rating")!.Value);
        Assert.Equal(new object?[] { 1, 2, 3, 5, 4 }, t.Ids());
    }
}
