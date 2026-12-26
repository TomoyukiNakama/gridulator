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

        // The middle of the header: the left of the title can hold the header menu button.
        public Point HeaderPoint(string field) => new(View.GetColumnViewX(Col(field)) + (Col(field).Width / 2), View.HeaderRowHeight / 2);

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
        Assert.Single(f.Grid.GetVisualDescendants().OfType<CalendarDatePicker>()); // "dob" has the date editor
        f.Key(Key.Escape);
        f.Key(Key.Left);
        Assert.Equal("col", f.View.FocusedCell!.Column.Field);

        f.Type("Z"); // typing on a focused cell starts editing with the typed text
        Assert.Equal("Z", f.Editor!.Text);
        f.Type("9");
        Assert.Equal("Z9", f.Editor!.Text);
        f.Key(Key.Enter);
        Assert.Null(f.Editor);
        Assert.Equal("Z9", f.View.FocusedCell!.Value);
    });

    [Fact]
    public void Up_and_Down_in_the_date_editor_change_the_day_instead_of_the_row() => Ui(() =>
    {
        // Upstream date editor: verticalNavigation "editor" by default, so the arrow keys belong to the input.
        using var f = new Fixture();
        var row = f.View.Rows.OfType<Row>().First();
        var original = DateTime.ParseExact((string)row.GetValue("dob")!, "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);
        f.Grid.Controller!.BeginEdit(row.GetCell("dob")!, null);
        Dispatcher.UIThread.RunJobs();
        f.Key(Key.Up);
        f.Key(Key.Up);
        f.Key(Key.Down);
        Assert.Same(row, f.View.FocusedCell!.Row);
        Assert.NotNull(f.Editor);
        f.Key(Key.Enter);
        Assert.Equal(original.AddDays(1).ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture), row.GetValue("dob"));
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
    public void Esc_in_header_filter_box_restores_the_previous_filter() => Ui(() =>
    {
        // Gridulator: Esc discards the typed text and restores the value from before the box opened
        // (upstream's header filter cancel() is a no-op; the browser's search box clears itself on Esc).
        using var f = new Fixture();
        var col = f.Col("col");
        f.Table.Filter.SetHeaderFilterValue(col, "red");
        var before = f.Table.GetRows(RowRange.Active).Count;
        var r = f.View.GetHeaderFilterRect(col);
        f.Click(new Point(r.X + 5, r.Y + (r.Height / 2)));
        Assert.NotNull(f.Editor);
        f.Type("pink");
        f.Key(Key.Escape);
        Assert.Null(f.Editor);
        Assert.Equal("red", col.HeaderFilterValue);
        Assert.Equal(before, f.Table.GetRows(RowRange.Active).Count);
    });

    [Fact]
    public void Esc_in_list_header_filter_restores_the_previous_filter() => Ui(() =>
    {
        // Gridulator: Esc in the list header filter restores the value from before the box opened, even after a
        // selection in the list was applied (same as the text header filter).
        using var f = new Fixture();
        var col = f.Col("gender");
        f.Table.Filter.SetHeaderFilterValue(col, "male");
        var before = f.Table.GetRows(RowRange.Active).Count;
        var r = f.View.GetHeaderFilterRect(col);
        f.Click(new Point(r.X + 5, r.Y + (r.Height / 2)));
        var combo = f.Grid.GetVisualDescendants().OfType<ComboBox>().Single();
        combo.SelectedItem = combo.Items.OfType<ComboBoxItem>().Single(i => Equals(i.Tag, "female"));
        Assert.Equal("female", col.HeaderFilterValue); // a selection applies at once
        f.Key(Key.Escape);
        Assert.Empty(f.Grid.GetVisualDescendants().OfType<ComboBox>());
        Assert.Equal("male", col.HeaderFilterValue);
        Assert.Equal(before, f.Table.GetRows(RowRange.Active).Count);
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
    public void Autocomplete_list_editor_suggests_values_and_accepts_free_text() => Ui(() =>
    {
        // Upstream list editor with autocomplete: the typed text filters the values (label contains the term, case
        // ignored). Gridulator also keeps text that is not in the list (as the editable combo boxes of WinForms/WPF).
        using var f = new Fixture();
        f.Col("gender").Definition.EditorParams!["autocomplete"] = true;
        f.Click(f.CellPoint(0, "gender"));
        var auto = f.Grid.GetVisualDescendants().OfType<AutoCompleteBox>().Single();
        Assert.Empty(f.Grid.GetVisualDescendants().OfType<ComboBox>());

        auto.Text = "FEM";
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new[] { "female" }, auto.ItemsSource!.Cast<string>().Where(x => x.Contains("fem", StringComparison.OrdinalIgnoreCase)));
        auto.Text = "female";
        auto.IsDropDownOpen = false;
        f.Key(Key.Enter);
        Assert.Empty(f.Grid.GetVisualDescendants().OfType<AutoCompleteBox>());
        Assert.Equal("female", ((Row)f.View.Rows[0]).GetCell("gender")!.Value);

        f.Click(f.CellPoint(1, "gender"));
        auto = f.Grid.GetVisualDescendants().OfType<AutoCompleteBox>().Single();
        auto.Text = "other";
        auto.IsDropDownOpen = false;
        f.Key(Key.Enter);
        Assert.Equal("other", ((Row)f.View.Rows[1]).GetCell("gender")!.Value);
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

    [Fact]
    public void Row_events_come_from_real_pointer_input() => Ui(() =>
    {
        using var f = new Fixture();
        var row = f.View.Rows.OfType<Row>().ElementAt(2);
        var log = new List<string>();
        f.Table.RowMouseEnter += (_, e) => log.Add("enter:" + (e.Row == row));
        f.Table.RowClick += (_, e) => log.Add("click:" + (e.Row == row));
        f.Table.RowContextMenu += (_, e) => log.Add("context:" + (e.Row == row) + ":" + e.Cell.Field);

        // Right click first: the left click opens the editor over the cell.
        var p = f.CellPoint(2, "name");
        f.Window.MouseMove(p);
        f.Window.MouseDown(p, MouseButton.Right);
        f.Window.MouseUp(p, MouseButton.Right);
        f.Click(p);

        Assert.Equal(new[] { "enter:True", "context:True:name", "click:True" }, log);
    });

    [Fact]
    public void Hit_testing_and_FocusedCell_are_public() => Ui(() =>
    {
        using var f = new Fixture();
        var row = f.View.Rows.OfType<Row>().ElementAt(1);
        var surface = f.Grid.Surface!;
        var point = surface.TranslatePoint(f.CellPoint(1, "name"), f.Grid)!.Value;
        Assert.Same(row.GetCell("name"), f.Grid.GetCellAt(point));
        Assert.Same(row, f.Grid.GetRowAt(point));
        Assert.Same(f.Col("name"), f.Grid.GetColumnAt(point));
        var header = surface.TranslatePoint(f.HeaderPoint("name"), f.Grid)!.Value;
        Assert.Same(f.Col("name"), f.Grid.GetColumnAt(header));
        Assert.Null(f.Grid.GetRowAt(header));

        Cell? changed = null;
        f.Table.FocusedCellChanged += (_, e) => changed = e.NewCell;
        f.Grid.FocusedCell = row.GetCell("name");
        Assert.Same(row.GetCell("name"), f.Grid.FocusedCell);
        Assert.Same(row.GetCell("name"), changed);
        f.Click(f.CellPoint(3, "name"));
        Assert.Same(f.View.Rows.OfType<Row>().ElementAt(3), f.Grid.FocusedCell!.Row);
    });
    [Fact]
    public void Double_click_on_an_editable_cell_raises_CellDoubleClick() => Ui(() =>
    {
        // Upstream the dblclick of an editable cell bubbles from the editor input to the cell, so cellDblClick and
        // rowDblClick fire although the first click opened the editor.
        using var f = new Fixture();
        var log = new List<string>();
        f.Table.CellDoubleClick += (_, e) => log.Add("cell:" + e.Cell.Field);
        f.Table.RowDoubleClick += (_, e) => log.Add("row");
        var p = f.CellPoint(0, "col");
        f.Click(p);
        var editor = f.Editor;
        Assert.NotNull(editor);

        f.Click(p); // lands on the editor
        Assert.Equal(new[] { "cell:col", "row" }, log);
        Assert.Same(editor, f.Editor);
    });

    [Fact]
    public void Tab_on_the_grid_opens_the_editor_with_the_focus_trigger() => Ui(() =>
    {
        // Upstream editTriggerEvent "focus" (the default) edits a cell when it gets focus, also by Tab.
        using var f = new Fixture();
        f.Click(f.CellPoint(0, "col"));
        f.Key(Key.Escape);
        Assert.Null(f.Editor);
        f.Key(Key.Tab);
        Assert.Equal("dob", f.View.FocusedCell!.Column.Field);
        Assert.NotNull(f.Editor);
    });
}
