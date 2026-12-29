using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;
using Gridulator.Rendering;
using Gridulator.Samples;
using Gridulator.Wpf;
using Gridulator.Wpf.Primitives;

namespace Gridulator.Wpf.Tests;

/// <summary>
/// The manual checks of the sample app (MANUAL_CHECK.md R-1 to R-5) through WPF's routed mouse events on the drawing
/// surface. The control sits in an invisible HwndSource; the position and button state of each event come from the
/// test (the real pointer is never read or moved).
/// </summary>
public class SampleScenarioTests
{
    private sealed class State
    {
        public Point Position;
        public bool Pressed;
    }

    private static readonly ConditionalWeakTable<MouseEventArgs, State> Raised = new();

    static SampleScenarioTests()
    {
        var position = GridSurface.PositionSource;
        var pressed = GridSurface.LeftPressedSource;
        GridSurface.PositionSource = (e, element) => Raised.TryGetValue(e, out var s) ? s.Position : position(e, element);
        GridSurface.LeftPressedSource = e => Raised.TryGetValue(e, out var s) ? s.Pressed : pressed(e);
    }

    private static void Sta(Action action)
    {
        ExceptionDispatchInfo? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                error = ExceptionDispatchInfo.Capture(ex);
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        error?.Throw();
    }

    private sealed class Fixture : IDisposable
    {
        private readonly HwndSource _source;
        private readonly Border _host;
        private int _now = 10_000;

        public Fixture(TableOptions options, double width = 1100, double height = 500)
        {
            GridSurface.ModifierSource = () => ModifierKeys.None;
            Grid = new GridControl();
            Grid.Load(options);
            _host = new Border { Width = width, Height = height, Child = Grid };
            _source = new HwndSource(new HwndSourceParameters("GridulatorScenario") { Width = 3200, Height = 800, WindowStyle = 0 }) { RootVisual = _host };
            Flush();
            Grid.Controller!.Clock = () => _now;
        }

        public GridControl Grid { get; }

        public Rendering.GridView V => Grid.View!;

        public GridTable T => Grid.Table!;

        public UIElement Surface => Grid.Surface!;

        public double Width
        {
            set
            {
                _host.Width = value;
                Flush();
            }
        }

        public static void Flush() => Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));

        public void Wait(int ms) => _now += ms;

        private void Raise(MouseEventArgs e, RoutedEvent routed, double x, double y, bool pressed)
        {
            Raised.Add(e, new State { Position = new Point(x, y), Pressed = pressed });
            e.RoutedEvent = routed;
            Surface.RaiseEvent(e);
            Flush();
        }

        private static MouseButtonEventArgs ButtonArgs(MouseButton button, int clicks)
        {
            var e = new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, button);
            typeof(MouseButtonEventArgs).GetProperty(nameof(MouseButtonEventArgs.ClickCount))!.SetValue(e, clicks);
            return e;
        }

        public void Down(double x, double y, MouseButton button = MouseButton.Left, int clicks = 1) =>
            Raise(ButtonArgs(button, clicks), Mouse.MouseDownEvent, x, y, button == MouseButton.Left);

        public void Move(double x, double y, bool pressed = false) =>
            Raise(new MouseEventArgs(Mouse.PrimaryDevice, Environment.TickCount), Mouse.MouseMoveEvent, x, y, pressed);

        public void Up(double x, double y, MouseButton button = MouseButton.Left) =>
            Raise(ButtonArgs(button, 1), Mouse.MouseUpEvent, x, y, false);

        public void Click(double x, double y, MouseButton button = MouseButton.Left, int clicks = 1)
        {
            Move(x, y);
            Down(x, y, button, clicks);
            Up(x, y, button);
        }

        public void Drag(double x1, double y1, double x2, double y2)
        {
            Move(x1, y1);
            Down(x1, y1);
            Wait(300);
            for (var i = 1; i <= 5; i++) Move(x1 + ((x2 - x1) * i / 5), y1 + ((y2 - y1) * i / 5), pressed: true);
            Up(x2, y2);
        }

        public GridRect Cell(DisplayRow row, Column column) => V.GetCellRect(((Row)row).GetCell(column)!);

        public Column Col(string field) => T.GetColumn(field)!;

        public void Dispose() => _source.Dispose();
    }

    private static (double X, double Y) Mid(GridRect r) => (r.X + (r.Width / 2), r.Y + (r.Height / 2));

    [Fact]
    public void R1_header_double_click_and_group_right_click_raise_their_events() => Sta(() =>
    {
        using var f = new Fixture(DemoData.CreateOptions(200));
        string? header = null;
        f.T.HeaderDoubleClick += (_, e) => header = e.Column.Field;
        var name = f.Col("name");
        var x = f.V.GetColumnViewX(name) + (name.Width / 2);
        var y = f.V.HeaderRowHeight / 4;
        f.Click(x, y);
        f.Click(x, y, clicks: 2);
        Assert.Equal("name", header);

        f.T.Groups.SetGroupBy("gender");
        Fixture.Flush();
        object? group = null;
        f.T.GroupContextMenu += (_, e) => group = e.Group.Key;
        var index = f.V.Rows.ToList().FindIndex(r => r is GroupRow);
        f.Click(200, f.V.BodyRect.Y + (index * f.V.RowHeight) + (f.V.RowHeight / 2), MouseButton.Right);
        Assert.NotNull(group);
    });

    [Fact]
    public void R2_dragging_the_handle_moves_the_row_and_undo_puts_it_back() => Sta(() =>
    {
        using var f = new Fixture(DemoData.CreateOptions(200));
        DemoData.SetMovableRows(f.T, true);
        Fixture.Flush();
        var handle = f.T.Columns.VisibleLeaves.First(c => c.Definition.RowHandle);
        var first = (Row)f.V.Rows[0];
        var (x, y) = Mid(f.Cell(first, handle));
        var target = Mid(f.Cell(f.V.Rows[3], handle));
        f.Drag(x, y, target.X, target.Y + 2);
        Assert.Equal(3, f.V.Rows.ToList().IndexOf(first));
        f.T.History.Undo();
        Fixture.Flush();
        Assert.Equal(0, f.V.Rows.ToList().IndexOf(first));
    });

    [Fact]
    public void R3_row_border_shows_the_resize_cursor_and_dragging_changes_the_height() => Sta(() =>
    {
        using var f = new Fixture(DemoData.CreateOptions(200));
        f.T.Options.ResizableRows = true;
        var row = (Row)f.V.Rows[0];
        var cell = f.Cell(row, f.Col("name"));
        var bottom = cell.Bottom - 1;
        f.Move(cell.X + 20, bottom);
        Assert.Equal(Cursors.SizeNS, ((FrameworkElement)f.Surface).Cursor);
        var before = f.V.GetRowHeight(row);
        f.Drag(cell.X + 20, bottom, cell.X + 20, bottom + 20);
        Assert.Equal(before + 20, f.V.GetRowHeight(row), 0);
    });

    [Fact]
    public void R4_narrow_control_hides_columns_and_lists_them_under_the_rows() => Sta(() =>
    {
        using var f = new Fixture(DemoData.CreateOptions(200));
        DemoData.SetResponsive(f.T, true);
        f.Width = 600;
        Assert.NotEmpty(f.T.Responsive.HiddenColumns);
        var row = (Row)f.V.Rows[0];
        Assert.True(f.V.GetRowHeight(row) > f.V.GetCellHeight(row));

        var toggle = f.T.Columns.VisibleLeaves.First(c => c.Definition.Formatter == "responsiveCollapse");
        var (x, y) = Mid(f.Cell(row, toggle));
        f.Click(x, y);
        Assert.False(f.T.Responsive.IsOpen(row));
        Assert.Equal(f.V.GetCellHeight(row), f.V.GetRowHeight(row));

        f.Width = 3000;
        Assert.Empty(f.T.Responsive.HiddenColumns);
    });

    [Fact]
    public void R5_tree_window_selects_children_and_counts_the_shown_rows() => Sta(() =>
    {
        using var f = new Fixture(DemoData.CreateTreeOptions(), 640, 360);
        var reports = f.Col("reports");
        var (x, y) = Mid(f.Cell(f.V.Rows[0], reports));
        f.Click(x, y);
        Assert.Equal(7, f.T.Selection.SelectedRows.Count);
        Assert.Equal(8, f.T.Calcs.BottomRow!.ValueMap[reports]);

        var oli = (Row)f.V.Rows[1];
        var c = Mid(f.T.DataTree.ControlRect(oli, f.V.GetContentRect(f.Cell(oli, f.Col("name")))));
        f.Click(c.X, c.Y);
        Assert.False(oli.IsTreeExpanded);
        Assert.Equal(6, f.T.Calcs.BottomRow!.ValueMap[reports]);

        f.Click(x, y);
        Assert.Empty(f.T.Selection.SelectedRows);
    });
}
