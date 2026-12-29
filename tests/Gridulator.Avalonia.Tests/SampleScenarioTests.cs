using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Gridulator.Avalonia;
using Gridulator.Avalonia.Primitives;
using Gridulator.Rendering;
using Gridulator.Samples;

namespace Gridulator.Avalonia.Tests;

/// <summary>
/// The manual checks of the sample app (MANUAL_CHECK.md R-1 to R-5) with Avalonia's headless input: real pointer
/// events through the window, with the same set-up as the sample (DemoData).
/// </summary>
public class SampleScenarioTests
{
    private static void Ui(Action action) => GridControlTests.RunOnUi(action);

    private sealed class Fixture : IDisposable
    {
        private int _now = 10_000;

        public Fixture(TableOptions options, double width = 1100, double height = 500)
        {
            Grid = new GridControl();
            Grid.Load(options);
            Window = new Window { Width = width, Height = height, Content = Grid };
            Window.Show();
            Dispatcher.UIThread.RunJobs();
            Grid.Controller!.Clock = () => _now;
        }

        public Window Window { get; }

        public GridControl Grid { get; }

        public GridView V => Grid.View!;

        public GridTable T => Grid.Table!;

        public void Wait(int ms) => _now += ms;

        public void Click(double x, double y, MouseButton button = MouseButton.Left)
        {
            var p = new Point(x, y);
            Window.MouseMove(p);
            Window.MouseDown(p, button);
            Window.MouseUp(p, button);
            Dispatcher.UIThread.RunJobs();
        }

        public void Move(double x, double y)
        {
            Window.MouseMove(new Point(x, y));
            Dispatcher.UIThread.RunJobs();
        }

        public void Drag(double x1, double y1, double x2, double y2)
        {
            Window.MouseMove(new Point(x1, y1));
            Window.MouseDown(new Point(x1, y1), MouseButton.Left);
            Wait(300);
            for (var i = 1; i <= 5; i++)
                Window.MouseMove(new Point(x1 + ((x2 - x1) * i / 5), y1 + ((y2 - y1) * i / 5)), RawInputModifiers.LeftMouseButton);
            Window.MouseUp(new Point(x2, y2), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        public void SetWidth(double width)
        {
            Window.Width = width;
            Dispatcher.UIThread.RunJobs();
        }

        public GridRect Cell(DisplayRow row, Column column) => V.GetCellRect(((Row)row).GetCell(column)!);

        public Column Col(string field) => T.GetColumn(field)!;

        public void Dispose() => Window.Close();
    }

    private static (double X, double Y) Mid(GridRect r) => (r.X + (r.Width / 2), r.Y + (r.Height / 2));

    [Fact]
    public void R1_header_double_click_and_group_right_click_raise_their_events() => Ui(() =>
    {
        using var f = new Fixture(DemoData.CreateOptions(200));
        string? header = null;
        f.T.HeaderDoubleClick += (_, e) => header = e.Column.Field;
        var name = f.Col("name");
        var x = f.V.GetColumnViewX(name) + (name.Width / 2);
        var y = f.V.HeaderRowHeight / 4;
        f.Click(x, y);
        f.Click(x, y); // the second press within the double-click time
        Assert.Equal("name", header);

        f.T.Groups.SetGroupBy("gender");
        Dispatcher.UIThread.RunJobs();
        object? group = null;
        f.T.GroupContextMenu += (_, e) => group = e.Group.Key;
        var index = f.V.Rows.ToList().FindIndex(r => r is GroupRow);
        f.Click(200, f.V.BodyRect.Y + (index * f.V.RowHeight) + (f.V.RowHeight / 2), MouseButton.Right);
        Assert.NotNull(group);
    });

    [Fact]
    public void R2_dragging_the_handle_moves_the_row_and_undo_puts_it_back() => Ui(() =>
    {
        using var f = new Fixture(DemoData.CreateOptions(200));
        DemoData.SetMovableRows(f.T, true);
        Dispatcher.UIThread.RunJobs();
        var handle = f.T.Columns.VisibleLeaves.First(c => c.Definition.RowHandle);
        var first = (Row)f.V.Rows[0];
        var (x, y) = Mid(f.Cell(first, handle));
        var target = Mid(f.Cell(f.V.Rows[3], handle));
        f.Drag(x, y, target.X, target.Y + 2);
        Assert.Equal(3, f.V.Rows.ToList().IndexOf(first));
        f.T.History.Undo();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, f.V.Rows.ToList().IndexOf(first));
    });

    [Fact]
    public void R3_row_border_shows_the_resize_cursor_and_dragging_changes_the_height() => Ui(() =>
    {
        using var f = new Fixture(DemoData.CreateOptions(200));
        f.T.Options.ResizableRows = true;
        var row = (Row)f.V.Rows[0];
        var cell = f.Cell(row, f.Col("name"));
        var bottom = cell.Bottom - 1;
        f.Move(cell.X + 20, bottom);
        Assert.Same(GridSurface.ResizeVerticalCursor, f.Grid.Surface!.Cursor);
        var before = f.V.GetRowHeight(row);
        f.Drag(cell.X + 20, bottom, cell.X + 20, bottom + 20);
        Assert.Equal(before + 20, f.V.GetRowHeight(row), 0);
    });

    [Fact]
    public void R4_narrow_window_hides_columns_and_lists_them_under_the_rows() => Ui(() =>
    {
        using var f = new Fixture(DemoData.CreateOptions(200));
        DemoData.SetResponsive(f.T, true);
        f.SetWidth(600);
        Assert.NotEmpty(f.T.Responsive.HiddenColumns);
        var row = (Row)f.V.Rows[0];
        Assert.True(f.V.GetRowHeight(row) > f.V.GetCellHeight(row));

        var toggle = f.T.Columns.VisibleLeaves.First(c => c.Definition.Formatter == "responsiveCollapse");
        var (x, y) = Mid(f.Cell(row, toggle));
        f.Click(x, y);
        Assert.False(f.T.Responsive.IsOpen(row));
        Assert.Equal(f.V.GetCellHeight(row), f.V.GetRowHeight(row));

        f.SetWidth(3000);
        Assert.Empty(f.T.Responsive.HiddenColumns);
    });

    [Fact]
    public void R5_tree_window_selects_children_and_counts_the_shown_rows() => Ui(() =>
    {
        using var f = new Fixture(DemoData.CreateTreeOptions(), 640, 360);
        var reports = f.Col("reports");
        var (x, y) = Mid(f.Cell(f.V.Rows[0], reports));
        f.Click(x, y);
        Assert.Equal(7, f.T.Selection.SelectedRows.Count);
        Assert.Equal(8, f.T.Calcs.BottomRow!.ValueMap[reports]);

        var oli = (Row)f.V.Rows[1];
        var c = Mid(f.T.DataTree.ControlRect(oli, f.V.GetContentRect(f.Cell(oli, f.Col("name")))));
        f.Wait(1000);
        f.Click(c.X, c.Y);
        Assert.False(oli.IsTreeExpanded);
        Assert.Equal(6, f.T.Calcs.BottomRow!.ValueMap[reports]);

        f.Wait(1000);
        f.Click(x, y);
        Assert.Empty(f.T.Selection.SelectedRows);
    });
}
