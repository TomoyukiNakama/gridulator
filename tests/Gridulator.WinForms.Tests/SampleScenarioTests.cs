using System.Drawing;
using System.Windows.Forms;
using Gridulator.Input;
using Gridulator.Rendering;
using Gridulator.Samples;
using Gridulator.WinForms;

namespace Gridulator.WinForms.Tests;

/// <summary>
/// The manual checks of the sample app (MANUAL_CHECK.md R-1 to R-5) through the control's own mouse handlers: the
/// same set-up as the sample (DemoData), mouse input in device pixels, results read from the table and the control.
/// </summary>
public class SampleScenarioTests
{
    private sealed class TestGrid : GridControl
    {
        private int _now = 10_000;

        public TestGrid(TableOptions options, int width = 1100, int height = 500)
        {
            Size = new Size(width, height);
            Load(options);
            Controller!.Clock = () => _now;
        }

        public GridView V => View!;

        public GridTable T => Table!;

        public void Wait(int ms) => _now += ms;

        private Point Px(double x, double y)
        {
            var scale = DeviceDpi / 96.0;
            return new Point((int)(x * scale), (int)(y * scale));
        }

        public void Down(double x, double y, MouseButtons button = MouseButtons.Left, int clicks = 1)
        {
            var p = Px(x, y);
            OnMouseDown(new MouseEventArgs(button, clicks, p.X, p.Y, 0));
        }

        public void MoveTo(double x, double y, MouseButtons buttons = MouseButtons.None)
        {
            var p = Px(x, y);
            OnMouseMove(new MouseEventArgs(buttons, 0, p.X, p.Y, 0));
        }

        public void Up(double x, double y, MouseButtons button = MouseButtons.Left)
        {
            var p = Px(x, y);
            OnMouseUp(new MouseEventArgs(button, 1, p.X, p.Y, 0));
        }

        public void ClickAt(double x, double y, MouseButtons button = MouseButtons.Left, int clicks = 1)
        {
            MoveTo(x, y);
            Down(x, y, button, clicks);
            Up(x, y, button);
        }

        public void Drag(double x1, double y1, double x2, double y2)
        {
            MoveTo(x1, y1);
            Down(x1, y1);
            Wait(300);
            for (var i = 1; i <= 5; i++) MoveTo(x1 + ((x2 - x1) * i / 5), y1 + ((y2 - y1) * i / 5), MouseButtons.Left);
            Up(x2, y2);
        }

        public GridRect Cell(DisplayRow row, Column column) => V.GetCellRect(((Row)row).GetCell(column)!);

        public Column Col(string field) => T.GetColumn(field)!;
    }

    private static (double X, double Y) Mid(GridRect r) => (r.X + (r.Width / 2), r.Y + (r.Height / 2));

    [Fact]
    public void R1_header_double_click_and_group_right_click_raise_their_events()
    {
        using var g = new TestGrid(DemoData.CreateOptions(200));
        string? header = null;
        g.T.HeaderDoubleClick += (_, e) => header = e.Column.Field;
        var name = g.Col("name");
        var x = g.V.GetColumnViewX(name) + (name.Width / 2);
        var y = g.V.HeaderRowHeight / 4;
        g.ClickAt(x, y);
        g.ClickAt(x, y, clicks: 2);
        Assert.Equal("name", header);

        g.T.Groups.SetGroupBy("gender");
        object? group = null;
        g.T.GroupContextMenu += (_, e) => group = e.Group.Key;
        var index = g.V.Rows.ToList().FindIndex(r => r is GroupRow);
        var groupY = g.V.BodyRect.Y + (index * g.V.RowHeight) + (g.V.RowHeight / 2);
        g.ClickAt(200, groupY, MouseButtons.Right);
        Assert.NotNull(group);
    }

    [Fact]
    public void R2_dragging_the_handle_moves_the_row_and_undo_puts_it_back()
    {
        using var g = new TestGrid(DemoData.CreateOptions(200));
        DemoData.SetMovableRows(g.T, true);
        var handle = g.T.Columns.VisibleLeaves.First(c => c.Definition.RowHandle);
        var first = (Row)g.V.Rows[0];
        var (x, y) = Mid(g.Cell(first, handle));
        var target = Mid(g.Cell(g.V.Rows[3], handle));
        g.Drag(x, y, target.X, target.Y + 2);
        Assert.Equal(3, g.V.Rows.ToList().IndexOf(first));
        g.T.History.Undo();
        Assert.Equal(0, g.V.Rows.ToList().IndexOf(first));
    }

    [Fact]
    public void R3_row_border_shows_the_resize_cursor_and_dragging_changes_the_height()
    {
        using var g = new TestGrid(DemoData.CreateOptions(200));
        g.T.Options.ResizableRows = true;
        var row = (Row)g.V.Rows[0];
        var cell = g.Cell(row, g.Col("name"));
        var bottom = cell.Bottom - 1;
        g.MoveTo(cell.X + 20, bottom);
        Assert.Equal(Cursors.SizeNS, g.Cursor);
        var before = g.V.GetRowHeight(row);
        g.Drag(cell.X + 20, bottom, cell.X + 20, bottom + 20);
        Assert.Equal(before + 20, g.V.GetRowHeight(row), 0);
    }

    [Fact]
    public void R4_narrow_control_hides_columns_and_lists_them_under_the_rows()
    {
        using var g = new TestGrid(DemoData.CreateOptions(200));
        DemoData.SetResponsive(g.T, true);
        g.Width = 600;
        Assert.NotEmpty(g.T.Responsive.HiddenColumns);
        var row = (Row)g.V.Rows[0];
        Assert.True(g.V.GetRowHeight(row) > g.V.GetCellHeight(row)); // the list under the row

        var toggle = g.T.Columns.VisibleLeaves.First(c => c.Definition.Formatter == "responsiveCollapse");
        var (x, y) = Mid(g.Cell(row, toggle));
        g.ClickAt(x, y);
        Assert.False(g.T.Responsive.IsOpen(row));
        Assert.Equal(g.V.GetCellHeight(row), g.V.GetRowHeight(row));

        g.Width = 3000;
        Assert.Empty(g.T.Responsive.HiddenColumns);
    }

    [Fact]
    public void R5_tree_window_selects_children_and_counts_the_shown_rows()
    {
        using var g = new TestGrid(DemoData.CreateTreeOptions(), 640, 360);
        var reports = g.Col("reports");
        var (x, y) = Mid(g.Cell(g.V.Rows[0], reports));
        g.ClickAt(x, y);
        Assert.Equal(7, g.T.Selection.SelectedRows.Count); // Sakura Tanaka and the 6 people under her
        Assert.Equal(8, g.T.Calcs.BottomRow!.ValueMap[reports]);

        var oli = (Row)g.V.Rows[1];
        var control = g.T.DataTree.ControlRect(oli, g.V.GetContentRect(g.Cell(oli, g.Col("name"))));
        var c = Mid(control);
        g.ClickAt(c.X, c.Y);
        Assert.False(oli.IsTreeExpanded);
        Assert.Equal(6, g.T.Calcs.BottomRow!.ValueMap[reports]);

        g.ClickAt(x, y); // a second click deselects them all
        Assert.Empty(g.T.Selection.SelectedRows);
    }
}
