// Behaviour checked against Tabulator (MIT) src/js/modules/SelectRange/FillHandle.js and test/unit/modules/FillHandle.spec.js.
using Gridulator.Input;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

public class FillHandleTests
{
    // Columns name age col dob rating, 100 wide each. Rows ids 1-5; ages 12, 1, 42, 125, 16.
    private static (GridTable T, GridView V, GridController C, FakeHost H) Setup(Action<TableOptions>? configure = null)
    {
        var t = TestData.PeopleTable(o =>
        {
            foreach (var c in o.Columns)
            {
                c.Width = 100;
                c.Editor = "input";
            }

            o.SelectableRange = int.MaxValue;
            o.SelectableRangeFill = true;
            o.History = true;
            o.EditTriggerEvent = EditTrigger.DoubleClick;
            configure?.Invoke(o);
        });
        var v = new GridView(t);
        v.SetViewport(800, 300);
        var h = new FakeHost();
        return (t, v, new GridController(v, h), h);
    }

    private static (double X, double Y) CellAt(GridView v, int row, int column) =>
        ((column * 100) + 50, v.BodyRect.Y + (row * v.RowHeight) + 3);

    // The bottom right corner of the active range: the centre of the fill handle.
    private static (double X, double Y) Handle(GridTable t, GridView v)
    {
        var rect = v.GetCellRect(t.SelectRange.FillHandleCell!);
        return (rect.Right - 1, rect.Bottom);
    }

    private static void Drag(GridController c, (double X, double Y) from, (double X, double Y) to)
    {
        c.PointerDown(from.X, from.Y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(to.X, to.Y, primaryDown: true, KeyModifiers.None);
        c.PointerUp(to.X, to.Y, PointerButton.Left, KeyModifiers.None);
    }

    private static (int, int, int, int) Box(CellRange r) => (r.Top, r.Left, r.Bottom, r.Right);

    // ---- extendAlongAxis (upstream spec, source rows 2-3, columns 2-3) ----

    [Theory]
    [InlineData(3, 2, 2, 3, 2, 3)] // inside: stays the source
    [InlineData(6, 3, 2, 6, 2, 3)] // down
    [InlineData(0, 2, 0, 3, 2, 3)] // up
    [InlineData(2, 5, 2, 3, 2, 5)] // right
    [InlineData(3, 0, 2, 3, 0, 3)] // left
    [InlineData(6, 5, 2, 6, 2, 3)] // further out by row: rows only
    [InlineData(4, 7, 2, 3, 2, 7)] // further out by column: columns only
    [InlineData(5, 5, 2, 5, 2, 3)] // equally far: rows
    public void ExtendAlongAxis_grows_along_one_axis(int row, int column, int top, int bottom, int left, int right)
    {
        Assert.Equal(new RangeRect(top, bottom, left, right), SelectRangeModule.ExtendAlongAxis(new RangeRect(2, 3, 2, 3), row, column));
    }

    // ---- buildFillData (upstream spec) ----

    [Fact]
    public void BuildFillData_repeats_the_source_also_backwards()
    {
        var (t, _, _, _) = Setup();
        var select = t.SelectRange;
        Assert.Equal(new[] { "Mary May", "Mary May", "Mary May" }, select.BuildFillData(new RangeRect(1, 1, 0, 0), 3, 0).Select(r => r[0]));

        // Filling up from rows 3-4 continues the pattern backwards: 16, 125, 16, 125, 16.
        Assert.Equal(new object?[] { 16, 125, 16, 125, 16 }, select.BuildFillData(new RangeRect(3, 4, 1, 1), 0, 1).Select(r => r[0]));

        // The pointer inside the source gives the source's values.
        Assert.Equal(new[] { "Mary May", "Christine Lobowski" }, select.BuildFillData(new RangeRect(1, 2, 0, 0), 2, 0).Select(r => r[0]));
    }

    // ---- dragging the handle ----

    [Fact]
    public void Dragging_the_handle_down_fills_the_cells_and_one_undo_restores_them()
    {
        var (t, v, c, _) = Setup();
        t.SelectRange.AddRange(t.GetRow(1)!.GetCell("col")!, t.GetRow(2)!.GetCell("col")!);
        var edited = 0;
        t.SelectRange.RangeEdited += (_, _) => edited++;

        var from = Handle(t, v);
        var to = CellAt(v, 4, 2);
        c.PointerDown(from.X, from.Y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(to.X, to.Y, primaryDown: true, KeyModifiers.None);
        Assert.Equal(new RangeRect(0, 4, 2, 2), t.SelectRange.FillPreview);
        Assert.Equal("green", t.GetRow(3)!.GetCell("col")!.Value); // nothing changes before the release
        c.PointerUp(to.X, to.Y, PointerButton.Left, KeyModifiers.None);

        Assert.Equal(new object?[] { "red", "blue", "red", "blue", "red" }, t.GetRows(RowRange.Display).Select(r => r.GetCell("col")!.Value));
        Assert.Equal((0, 2, 4, 2), Box(Assert.Single(t.SelectRange.Ranges)));
        Assert.Null(t.SelectRange.FillPreview);
        Assert.Equal(1, edited);
        Assert.Equal(1, t.History.UndoSize);
        t.History.Undo();
        Assert.Equal(new object?[] { "red", "blue", "green", "orange", "yellow" }, t.GetRows(RowRange.Display).Select(r => r.GetCell("col")!.Value));
    }

    [Fact]
    public void Dragging_the_handle_left_fills_to_the_left_and_the_range_starts_top_left()
    {
        var (t, v, c, _) = Setup();
        t.SelectRange.AddRange(t.GetRow(1)!.GetCell("dob")!);
        Drag(c, Handle(t, v), CellAt(v, 0, 2));
        Assert.Equal("14/05/1982", t.GetRow(1)!.GetCell("col")!.Value);
        Assert.Equal((0, 2, 0, 3), Box(t.SelectRange.ActiveRange!));
        Assert.Same(t.GetRow(1)!.GetCell("col"), t.SelectRange.ActiveCell);
    }

    [Fact]
    public void Cells_that_cannot_be_edited_are_not_filled()
    {
        // Upstream fills through Range.setData, which skips cells edit.allowEdit refuses.
        var (t, v, c, _) = Setup(o => o.Columns[1].Editor = null);
        t.SelectRange.AddRange(t.GetRow(1)!.GetCell("name")!, t.GetRow(1)!.GetCell("age")!);
        Drag(c, Handle(t, v), CellAt(v, 1, 1));
        Assert.Equal("Oli Bob", t.GetRow(2)!.GetCell("name")!.Value);
        Assert.Equal(1, t.GetRow(2)!.GetCell("age")!.Value);
    }

    [Fact]
    public void Releasing_without_moving_keeps_the_values_and_the_range()
    {
        var (t, v, c, _) = Setup();
        t.SelectRange.AddRange(t.GetRow(2)!.GetCell("age")!, t.GetRow(3)!.GetCell("col")!);
        var from = Handle(t, v);
        Drag(c, from, from);
        Assert.Equal((1, 1, 2, 2), Box(Assert.Single(t.SelectRange.Ranges)));
        Assert.Equal(0, t.History.UndoSize);
        Assert.Null(t.Edit.EditingCell);
    }

    [Fact]
    public void The_handle_shows_a_crosshair_and_is_drawn_only_with_the_option()
    {
        var (t, v, c, h) = Setup();
        var at = Handle(t, v);
        c.PointerMove(at.X, at.Y, primaryDown: false, KeyModifiers.None);
        Assert.Equal(GridCursor.Crosshair, h.Cursor);
        var canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        Assert.Contains(canvas.Ellipses, e => e.Color == v.Theme.RangeBorder);

        var (t2, v2, c2, _) = Setup(o => o.SelectableRangeFill = false);
        Assert.Null(t2.SelectRange.FillHandleCell);
        var canvas2 = new RecordingCanvas();
        GridPainter.Paint(canvas2, v2);
        Assert.DoesNotContain(canvas2.Ellipses, e => e.Color == v2.Theme.RangeBorder);

        // Without the handle, a press at the corner is a press on the cell there.
        var corner = v2.GetCellRect(t2.GetRow(1)!.GetCell("name")!);
        c2.PointerDown(corner.Right - 2, corner.Bottom - 2, PointerButton.Left, KeyModifiers.None, 1);
        Assert.Equal((0, 0, 0, 0), Box(t2.SelectRange.ActiveRange!));
    }
}
