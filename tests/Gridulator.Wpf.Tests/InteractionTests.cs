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
        Assert.IsType<TextBox>(f.Editor);
        f.Key(Key.Escape);
        Assert.Null(f.Editor);

        f.Type("Z");
        var box = Assert.IsType<TextBox>(f.Editor);
        Assert.Equal("Z", box.Text);
        f.Type("9"); // reaches the grid before focus moved to the editor (fast typing / IME commit)
        Assert.Equal("Z9", box.Text);
        f.Key(Key.Enter);
        Assert.Null(f.Editor);
        Assert.Equal("Z9", f.View.Rows[1] is Row r ? r.GetValue("dob") : null);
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
        Assert.IsType<TextBox>(f.Editor);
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
}
