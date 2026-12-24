using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Gridulator.Avalonia;
using Gridulator.Rendering;
using Gridulator.Samples;

namespace Gridulator.Avalonia.Tests;

/// <summary>
/// The manual check list, automated with Avalonia's headless input (real pointer and key events through the window,
/// no OS mouse or keyboard involved).
/// </summary>
public class InteractionTests
{
    private static void Ui(Action action) => GridControlTests.RunOnUi(action);

    private sealed class Fixture : IDisposable
    {
        public Fixture(double width = 1100, double height = 600)
        {
            Grid = new GridControl();
            Grid.Load(DemoData.CreateOptions(200));
            Window = new Window { Width = width, Height = height, Content = Grid };
            Window.Show();
            Dispatcher.UIThread.RunJobs();
        }

        public Window Window { get; }

        public GridControl Grid { get; }

        public GridTable Table => Grid.Table!;

        public GridView View => Grid.View!;

        public Column Col(string field) => Table.GetColumn(field)!;

        public Point CellPoint(int displayRow, string field) =>
            new(View.GetColumnViewX(Col(field)) + 10, View.BodyRect.Y + (displayRow * View.RowHeight) + (View.RowHeight / 2));

        public Point HeaderPoint(string field) => new(View.GetColumnViewX(Col(field)) + 10, View.HeaderRowHeight / 2);

        public void Click(Point p, RawInputModifiers mods = RawInputModifiers.None)
        {
            Window.MouseMove(p, mods);
            Window.MouseDown(p, MouseButton.Left, mods);
            Window.MouseUp(p, MouseButton.Left, mods);
            Dispatcher.UIThread.RunJobs();
        }

        public void Drag(Point from, Point to)
        {
            Window.MouseMove(from);
            Window.MouseDown(from, MouseButton.Left);
            for (var i = 1; i <= 5; i++) Window.MouseMove(new Point(from.X + ((to.X - from.X) * i / 5), from.Y + ((to.Y - from.Y) * i / 5)), RawInputModifiers.LeftMouseButton);
            Window.MouseUp(to, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
        }

        public void Key(Key key, RawInputModifiers mods = RawInputModifiers.None)
        {
            Window.KeyPress(key, mods, PhysicalKey.None, null);
            Window.KeyRelease(key, mods, PhysicalKey.None, null);
            Dispatcher.UIThread.RunJobs();
        }

        public void Type(string text)
        {
            Window.KeyTextInput(text);
            Dispatcher.UIThread.RunJobs();
        }

        public TextBox? Editor => Grid.GetVisualDescendants().OfType<TextBox>().SingleOrDefault();

        public void Dispose() => Window.Close();
    }

    [Fact]
    public void Keyboard_moves_focus_and_starts_editing() => Ui(() =>
    {
        using var f = new Fixture();
        f.Click(f.CellPoint(0, "col")); // editable cell: click opens the editor
        Assert.NotNull(f.Editor);
        f.Key(Key.Escape);
        Assert.Null(f.Editor);
        Assert.Equal("col", f.View.FocusedCell!.Column.Field);

        f.Key(Key.Down);
        Assert.Same(f.View.Rows[1], f.View.FocusedCell!.Row);
        f.Key(Key.Right);
        Assert.Equal("dob", f.View.FocusedCell!.Column.Field);

        f.Key(Key.F2);
        Assert.NotNull(f.Editor);
        f.Key(Key.Escape);

        f.Type("Z"); // typing on a focused cell starts editing with the typed text
        Assert.Equal("Z", f.Editor!.Text);
        f.Type("9");
        Assert.Equal("Z9", f.Editor!.Text);
        f.Key(Key.Enter);
        Assert.Null(f.Editor);
        Assert.Equal("Z9", f.View.FocusedCell!.Value);
    });

    [Fact]
    public void Tab_in_an_editor_commits_and_edits_the_next_cell() => Ui(() =>
    {
        using var f = new Fixture();
        f.Click(f.CellPoint(0, "col"));
        f.Editor!.Text = "teal";
        f.Key(Key.Tab);
        Assert.Equal("teal", f.View.Rows.OfType<Row>().First().GetValue("col"));
        Assert.Equal("dob", f.View.FocusedCell!.Column.Field);
        Assert.NotNull(f.Editor); // next editable cell is being edited
    });

    [Fact]
    public void Header_clicks_sort_and_shift_adds_a_sorter() => Ui(() =>
    {
        using var f = new Fixture();
        f.Click(f.HeaderPoint("rating"));
        Assert.Equal(new[] { "rating" }, f.Table.Sort.GetSorters().Select(s => s.Field));
        f.Click(f.HeaderPoint("salary"), RawInputModifiers.Shift);
        Assert.Equal(new[] { "rating", "salary" }, f.Table.Sort.GetSorters().Select(s => s.Field).OrderBy(x => x));
    });

    [Fact]
    public void Header_filter_box_filters_rows() => Ui(() =>
    {
        using var f = new Fixture();
        var r = f.View.GetHeaderFilterRect(f.Col("col"));
        f.Click(new Point(r.X + 5, r.Y + (r.Height / 2)));
        Assert.NotNull(f.Editor);
        f.Type("pink");
        f.Key(Key.Enter); // applies immediately and closes
        Assert.Null(f.Editor);
        var active = f.Table.GetRows(RowRange.Active);
        Assert.NotEmpty(active);
        Assert.All(active, row => Assert.Contains("pink", (string)row.GetValue("col")!, StringComparison.Ordinal));
    });

    [Fact]
    public void List_editor_offers_the_values() => Ui(() =>
    {
        using var f = new Fixture();
        f.Click(f.CellPoint(0, "gender"));
        var combo = f.Grid.GetVisualDescendants().OfType<ComboBox>().Single();
        Assert.Equal(2, combo.ItemCount);
        f.Key(Key.Escape);
        f.Key(Key.Escape);
        Assert.Empty(f.Grid.GetVisualDescendants().OfType<ComboBox>());
    });

    [Fact]
    public void Dragging_a_header_border_resizes_and_dragging_a_header_moves() => Ui(() =>
    {
        using var f = new Fixture();
        var progress = f.Col("progress");
        var before = progress.Width;
        var edge = f.View.GetColumnViewX(progress) + progress.Width - 1;
        f.Drag(new Point(edge, 10), new Point(edge + 40, 10));
        Assert.InRange(progress.Width, before + 30, before + 50);

        var order = f.Table.GetColumns().Select(c => c.Field).ToList();
        Assert.True(order.IndexOf("gender") < order.IndexOf("rating"));
        var rating = f.Col("rating");
        f.Drag(f.HeaderPoint("gender"), new Point(f.View.GetColumnViewX(rating) + rating.Width - 5, 10));
        order = f.Table.GetColumns().Select(c => c.Field).ToList();
        Assert.True(order.IndexOf("gender") > order.IndexOf("rating"), string.Join(",", order));
    });

    [Fact]
    public void Wheel_scrolls_and_the_scrollbar_follows() => Ui(() =>
    {
        using var f = new Fixture();
        f.Window.MouseWheel(f.CellPoint(3, "salary"), new Vector(0, -1));
        Dispatcher.UIThread.RunJobs();
        Assert.True(f.View.ScrollY > 0);
        var v = f.Grid.GetVisualDescendants().OfType<ScrollBar>().Single(b => b.Orientation == global::Avalonia.Layout.Orientation.Vertical);
        Assert.Equal(f.View.ScrollY, v.Value);
    });

    [Fact]
    public void Narrow_window_shows_the_horizontal_scrollbar() => Ui(() =>
    {
        using var f = new Fixture(width: 420);
        var h = f.Grid.GetVisualDescendants().OfType<ScrollBar>().Single(b => b.Orientation == global::Avalonia.Layout.Orientation.Horizontal);
        Assert.True(f.View.MaxScrollX > 0);
        Assert.True(h.IsVisible);
        f.Window.MouseWheel(f.CellPoint(1, "progress"), new Vector(0, -1), RawInputModifiers.Shift);
        Dispatcher.UIThread.RunJobs();
        Assert.True(f.View.ScrollX > 0);
    });

    [Fact]
    public void Focusing_the_control_focuses_the_surface() => Ui(() =>
    {
        using var f = new Fixture();
        f.Grid.Focus();
        Dispatcher.UIThread.RunJobs();
        Assert.True(f.Grid.Surface!.IsFocused);
        Assert.True(f.View.HasFocus);
    });
}
