// Behaviour checked against Tabulator (MIT) src/js/modules/ResizeRows/ResizeRows.js and core/row/Row.js (setHeight).
using Gridulator.Input;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

public class ResizeRowsTests
{
    private static (GridTable T, GridView V, GridController C, FakeHost H) Setup(Action<TableOptions>? configure = null)
    {
        var t = TestData.PeopleTable(o =>
        {
            foreach (var c in o.Columns) c.Width = 100;
            o.ResizableRows = true;
            configure?.Invoke(o);
        });
        var v = new GridView(t);
        v.SetViewport(800, 300);
        var h = new FakeHost();
        return (t, v, new GridController(v, h), h);
    }

    private static double Bottom(GridView v, int index) => v.GetRowViewTop(index) + v.RowHeight;

    [Fact]
    public void Dragging_the_bottom_edge_changes_the_height_and_the_rows_below_follow()
    {
        var (t, v, c, h) = Setup();
        var log = new List<string>();
        t.RowResizing += (_, e) => log.Add("resizing:" + e.Row.Index);
        t.RowResized += (_, e) => log.Add("resized:" + e.Row.Index);
        var y = Bottom(v, 1) - 2;
        var start = v.RowHeight;

        c.PointerMove(50, y, false, KeyModifiers.None);
        Assert.Equal(GridCursor.ResizeVertical, h.Cursor);
        c.PointerDown(50, y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(50, y + 20, true, KeyModifiers.None);
        Assert.Equal(start + 20, t.GetRow(2)!.Height);
        c.PointerUp(50, y + 20, PointerButton.Left, KeyModifiers.None);

        v.Update();
        Assert.Equal(v.GetRowViewTop(1) + start + 20, v.GetRowViewTop(2));
        Assert.Equal(new[] { "resizing:2", "resized:2" }, log);
        Assert.Empty(t.SelectRange.Ranges); // the press did not reach the cell
        Assert.Null(v.FocusedCell);
    }

    [Fact]
    public void The_top_edge_of_a_row_resizes_the_row_above()
    {
        // Upstream's "prev" handle at the top of each row resizes prevDisplayRow.
        var (t, v, c, _) = Setup();
        var y = v.GetRowViewTop(2) + 2;
        c.PointerDown(50, y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(50, y + 10, true, KeyModifiers.None);
        c.PointerUp(50, y + 10, PointerButton.Left, KeyModifiers.None);
        Assert.Equal(v.RowHeight + 10, t.GetRow(2)!.Height);
        Assert.Null(t.GetRow(3)!.Height);
    }

    [Fact]
    public void With_the_guide_the_height_changes_on_release_only()
    {
        var (t, v, c, _) = Setup(o => o.ResizableRowGuide = true);
        var y = Bottom(v, 0) - 1;
        c.PointerDown(50, y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(50, y + 30, true, KeyModifiers.None);
        Assert.Null(t.GetRow(1)!.Height);
        Assert.Equal(Bottom(v, 0) + 30, v.RowResizeGuideY);

        var canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        Assert.Contains(canvas.FillList, f => f.Rect.Y == Bottom(v, 0) + 29 && f.Rect.Height == 2);

        c.PointerUp(50, y + 30, PointerButton.Left, KeyModifiers.None);
        Assert.Equal(v.RowHeight + 30, t.GetRow(1)!.Height);
        Assert.Null(v.RowResizeGuideY);
    }

    [Fact]
    public void A_row_cannot_be_made_shorter_than_ten()
    {
        var (t, v, c, _) = Setup();
        var y = Bottom(v, 0) - 1;
        c.PointerDown(50, y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(50, y - 100, true, KeyModifiers.None);
        c.PointerUp(50, y - 100, PointerButton.Left, KeyModifiers.None);
        Assert.Equal(10, t.GetRow(1)!.Height);
    }

    [Fact]
    public void Without_the_option_the_edge_is_part_of_the_cell()
    {
        var (t, v, c, h) = Setup(o => o.ResizableRows = false);
        var y = Bottom(v, 1) - 2;
        c.PointerMove(50, y, false, KeyModifiers.None);
        Assert.NotEqual(GridCursor.ResizeVertical, h.Cursor);
        c.PointerDown(50, y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerMove(50, y + 20, true, KeyModifiers.None);
        c.PointerUp(50, y + 20, PointerButton.Left, KeyModifiers.None);
        Assert.Null(t.GetRow(2)!.Height);
    }

    [Fact]
    public void Setting_Height_from_code_redraws_the_rows()
    {
        var (t, v, _, _) = Setup(o => o.ResizableRows = false);
        v.Update();
        t.GetRow(1)!.Height = 50;
        v.Update();
        Assert.Equal(v.GetRowViewTop(0) + 50, v.GetRowViewTop(1));
    }
}
