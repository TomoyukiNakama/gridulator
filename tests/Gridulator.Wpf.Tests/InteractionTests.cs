using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Gridulator.Samples;
using Gridulator.Wpf;

namespace Gridulator.Wpf.Tests;

/// <summary>
/// Keyboard handling through WPF's routed input events. The control is hosted in an invisible HwndSource so events
/// have a real PresentationSource, without showing a window or taking focus from the desktop.
/// </summary>
public class InteractionTests
{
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

        public Fixture()
        {
            // The person using the PC may hold Shift/Ctrl while the tests run; use no modifiers.
            Primitives.GridSurface.ModifierSource = () => ModifierKeys.None;
            Grid = new GridControl();
            Grid.Load(DemoData.CreateOptions(200));
            _source = new HwndSource(new HwndSourceParameters("GridulatorTest") { Width = 1000, Height = 500, WindowStyle = 0 })
            {
                RootVisual = new Border { Width = 1000, Height = 500, Child = Grid },
            };
            Flush();
        }

        public GridControl Grid { get; }

        public FrameworkElement Surface => Grid.Surface!;

        public Rendering.GridView View => Grid.View!;

        public static void Flush() => Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));

        public Control? Editor => Children(Grid).OfType<Control>().FirstOrDefault(c => c is TextBox or ComboBox);

        public void Key(Key key, IInputElement? target = null)
        {
            var element = target ?? (IInputElement?)Editor ?? Surface;
            var down = new KeyEventArgs(Keyboard.PrimaryDevice, _source, 0, key) { RoutedEvent = Keyboard.PreviewKeyDownEvent };
            element.RaiseEvent(down);
            if (!down.Handled) element.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice, _source, 0, key) { RoutedEvent = Keyboard.KeyDownEvent });
            Flush();
        }

        public void Type(string text)
        {
            var e = new TextCompositionEventArgs(Keyboard.PrimaryDevice, new TextComposition(InputManager.Current, Surface, text))
            {
                RoutedEvent = TextCompositionManager.TextInputEvent,
            };
            Surface.RaiseEvent(e);
            Flush();
        }

        public void Dispose() => _source.Dispose();
    }

    private static IEnumerable<DependencyObject> Children(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            yield return child;
            foreach (var d in Children(child)) yield return d;
        }
    }

    [Fact]
    public void Arrow_keys_move_focus_and_F2_typing_Enter_edit() => Sta(() =>
    {
        using var f = new Fixture();
        f.Grid.Controller!.SetFocusedCell(f.View.Rows.OfType<Row>().First().GetCell("col")!, scroll: true);

        f.Key(Key.Down);
        Assert.Same(f.View.Rows[1], f.View.FocusedCell!.Row);
        f.Key(Key.Right);
        Assert.Equal("dob", f.View.FocusedCell!.Column.Field);

        f.Key(Key.F2);
        Assert.Single(Children(f.Grid).OfType<DatePicker>()); // "dob" has the date editor
        f.Key(Key.Escape);
        Assert.Null(f.Editor);
        f.Key(Key.Left);
        Assert.Equal("col", f.View.FocusedCell!.Column.Field);

        f.Type("Z");
        var box = Assert.IsType<TextBox>(f.Editor);
        Assert.Equal("Z", box.Text);
        f.Type("9"); // reaches the grid before focus moved to the editor (fast typing / IME commit)
        Assert.Equal("Z9", box.Text);
        f.Key(Key.Enter);
        Assert.Null(f.Editor);
        Assert.Equal("Z9", f.View.Rows[1] is Row r ? r.GetValue("col") : null);
    });

    [Fact]
    public void Esc_in_header_filter_box_restores_the_previous_filter() => Sta(() =>
    {
        // Gridulator: Esc discards the typed text and restores the value from before the box opened
        // (upstream's header filter cancel() is a no-op; the browser's search box clears itself on Esc).
        using var f = new Fixture();
        var col = f.Grid.Table!.GetColumn("col")!;
        f.Grid.Table.Filter.SetHeaderFilterValue(col, "red");
        var before = f.Grid.Table.GetRows(RowRange.Active).Count;
        var r = f.View.GetHeaderFilterRect(col);
        f.Grid.Controller!.PointerDown(r.X + 5, r.Y + (r.Height / 2), Input.PointerButton.Left, Input.KeyModifiers.None, 1);
        f.Grid.Controller.PointerUp(r.X + 5, r.Y + (r.Height / 2), Input.PointerButton.Left, Input.KeyModifiers.None);
        Fixture.Flush();
        var box = Assert.IsType<TextBox>(f.Editor);
        box.Text = "pink";
        f.Key(Key.Escape);
        Assert.Null(f.Editor);
        Assert.Equal("red", col.HeaderFilterValue);
        Assert.Equal(before, f.Grid.Table.GetRows(RowRange.Active).Count);
    });

    [Fact]
    public void Esc_in_list_header_filter_restores_the_previous_filter() => Sta(() =>
    {
        // Gridulator: Esc in the list header filter restores the value from before the box opened, even after a
        // selection in the list was applied (same as the text header filter).
        using var f = new Fixture();
        var col = f.Grid.Table!.GetColumn("gender")!;
        f.Grid.Table.Filter.SetHeaderFilterValue(col, "male");
        var before = f.Grid.Table.GetRows(RowRange.Active).Count;
        var r = f.View.GetHeaderFilterRect(col);
        f.Grid.Controller!.PointerDown(r.X + 5, r.Y + (r.Height / 2), Input.PointerButton.Left, Input.KeyModifiers.None, 1);
        f.Grid.Controller.PointerUp(r.X + 5, r.Y + (r.Height / 2), Input.PointerButton.Left, Input.KeyModifiers.None);
        Fixture.Flush();
        var combo = Assert.IsType<ComboBox>(f.Editor);
        combo.SelectedItem = combo.Items.OfType<KeyValuePair<object?, string>>().Single(kv => Equals(kv.Key, "female"));
        Assert.Equal("female", col.HeaderFilterValue); // a selection applies at once
        f.Key(Key.Escape);
        Assert.Null(f.Editor);
        Assert.Equal("male", col.HeaderFilterValue);
        Assert.Equal(before, f.Grid.Table.GetRows(RowRange.Active).Count);
    });

    [Fact]
    public void Tab_in_an_editor_commits_and_edits_the_next_cell() => Sta(() =>
    {
        using var f = new Fixture();
        var row = f.View.Rows.OfType<Row>().First();
        f.Grid.Controller!.BeginEdit(row.GetCell("col")!, null);
        ((TextBox)f.Editor!).Text = "teal";
        f.Key(Key.Tab);
        Assert.Equal("teal", row.GetValue("col"));
        Assert.Equal("dob", f.View.FocusedCell!.Column.Field);
        Assert.Single(Children(f.Grid).OfType<DatePicker>()); // the next cell's date editor
    });

    [Fact]
    public void Up_and_Down_in_the_date_editor_change_the_day_instead_of_the_row() => Sta(() =>
    {
        // Upstream date editor: verticalNavigation "editor" by default, so the arrow keys belong to the input.
        using var f = new Fixture();
        var row = f.View.Rows.OfType<Row>().First();
        var original = DateTime.ParseExact((string)row.GetValue("dob")!, "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);
        f.Grid.Controller!.BeginEdit(row.GetCell("dob")!, null);
        f.Key(Key.Up);
        f.Key(Key.Up);
        f.Key(Key.Down);
        Assert.Same(row, f.View.FocusedCell!.Row);
        Assert.NotNull(f.Editor);
        f.Key(Key.Enter);
        Assert.Equal(original.AddDays(1).ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture), row.GetValue("dob"));
    });

    [Fact]
    public void Escape_closes_the_list_editor() => Sta(() =>
    {
        using var f = new Fixture();
        f.Grid.Controller!.BeginEdit(f.View.Rows.OfType<Row>().First().GetCell("gender")!, null);
        Assert.IsType<ComboBox>(f.Editor);
        f.Key(Key.Escape);
        Assert.Null(f.Editor);
    });

    [Fact]
    public void Control_is_not_a_tab_stop_but_the_surface_is() => Sta(() =>
    {
        using var f = new Fixture();
        Assert.False(f.Grid.IsTabStop);
        Assert.True(f.Surface.Focusable);
        Assert.True(KeyboardNavigation.GetIsTabStop(f.Surface));
    });

    [Fact]
    public void Hit_testing_and_FocusedCell_are_public() => Sta(() =>
    {
        using var f = new Fixture();
        var name = f.Grid.Table!.GetColumn("name")!;
        var row = f.View.Rows.OfType<Row>().ElementAt(1);

        // Points are relative to the control; the surface sits inside the template's border.
        var point = f.Surface.TranslatePoint(new Point(f.View.GetColumnViewX(name) + 5, f.View.GetRowViewTop(1) + 3), f.Grid);
        Assert.Same(row.GetCell(name), f.Grid.GetCellAt(point));
        Assert.Same(row, f.Grid.GetRowAt(point));
        Assert.Same(name, f.Grid.GetColumnAt(point));
        var header = f.Surface.TranslatePoint(new Point(f.View.GetColumnViewX(name) + 5, 5), f.Grid);
        Assert.Same(name, f.Grid.GetColumnAt(header));
        Assert.Null(f.Grid.GetCellAt(header));

        Cell? changed = null;
        f.Grid.Table.FocusedCellChanged += (_, e) => changed = e.NewCell;
        f.Grid.FocusedCell = row.GetCell(name);
        Assert.Same(row.GetCell(name), f.Grid.FocusedCell);
        Assert.Same(row.GetCell(name), changed);
        f.Key(Key.Down);
        Assert.Same(f.View.Rows.OfType<Row>().ElementAt(2), f.Grid.FocusedCell!.Row);
    });
    [Fact]
    public void Press_on_the_editor_opened_by_a_click_raises_CellDoubleClick() => Sta(() =>
    {
        // Upstream the dblclick of an editable cell bubbles from the editor input to the cell, so cellDblClick and
        // rowDblClick fire although the first click opened the editor.
        using var f = new Fixture();
        var log = new List<string>();
        f.Grid.Table!.CellDoubleClick += (_, e) => log.Add("cell:" + e.Cell.Field);
        f.Grid.Table.RowDoubleClick += (_, e) => log.Add("row");
        var r = f.View.GetCellRect(f.View.Rows.OfType<Row>().First().GetCell("col")!);
        f.Grid.Controller!.PointerDown(r.X + 5, r.Y + (r.Height / 2), Input.PointerButton.Left, Input.KeyModifiers.None, 1);
        f.Grid.Controller.PointerUp(r.X + 5, r.Y + (r.Height / 2), Input.PointerButton.Left, Input.KeyModifiers.None);
        Fixture.Flush();
        var box = Assert.IsType<TextBox>(f.Editor);

        box.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.Left) { RoutedEvent = Mouse.PreviewMouseDownEvent });
        Fixture.Flush();

        Assert.Equal(new[] { "cell:col", "row" }, log);
        Assert.Same(box, f.Editor);
    });

    [Fact]
    public void Tab_on_the_grid_opens_the_editor_with_the_focus_trigger() => Sta(() =>
    {
        // Upstream editTriggerEvent "focus" (the default) edits a cell when it gets focus, also by Tab.
        using var f = new Fixture();
        f.Grid.Controller!.SetFocusedCell(f.View.Rows.OfType<Row>().First().GetCell("rating")!, scroll: true);
        f.Key(Key.Tab);
        Assert.Equal("col", f.View.FocusedCell!.Column.Field);
        Assert.IsType<TextBox>(f.Editor);
    });
}
