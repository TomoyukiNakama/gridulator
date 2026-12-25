using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using Gridulator.Modules;
using Gridulator.Wpf.Primitives;

namespace Gridulator.Wpf.Tests;

/// <summary>
/// The native menu and popup built for <c>IGridHost.ShowMenu</c> / <c>ShowPopup</c>. They are built but not opened, so
/// the tests do not open windows on the desktop.
/// </summary>
public class MenuPopupTests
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

    private static GridTable Table(Action<TableOptions> configure)
    {
        var o = new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("Name", "name") },
            Data = new List<Dictionary<string, object?>> { new() { ["id"] = 1, ["name"] = "Oli" } },
        };
        configure(o);
        return new GridTable(o);
    }

    [Fact]
    public void Context_menu_mirrors_the_core_menu_and_runs_actions() => Sta(() =>
    {
        var ran = new List<string>();
        var table = Table(o => o.RowContextMenu = new List<GridMenuItem>
        {
            new("Save_as", c => ran.Add("save " + c.Row!.Index)),
            GridMenuItem.CreateSeparator(),
            new("Off", _ => ran.Add("off")) { Disabled = true },
            new("More", new List<GridMenuItem> { new("Child", c => ran.Add("child")) }),
        });
        var menu = table.Menu.Build(GridComponent.ForRow(table.GetRow(1)!, null), MenuTrigger.Context)!;

        var native = GridSurface.CreateContextMenu(menu);

        Assert.Equal(4, native.Items.Count);
        var save = (MenuItem)native.Items[0];
        Assert.Equal("Save__as", save.Header); // '_' is an access key marker; doubled to show as typed
        Assert.IsType<Separator>(native.Items[1]);
        Assert.False(((MenuItem)native.Items[2]).IsEnabled);
        var more = (MenuItem)native.Items[3];
        var child = (MenuItem)Assert.Single(more.Items.Cast<object>());

        save.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        child.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Assert.Equal(new[] { "save 1", "child" }, ran);
    });

    [Fact]
    public void Popup_shows_text_or_an_application_element() => Sta(() =>
    {
        var button = new Button { Content = "Act" };
        var table = Table(o =>
        {
            o.RowContextPopup = "Details";
            o.RowClickPopupFunction = _ => button;
        });
        var row = GridComponent.ForRow(table.GetRow(1)!, null);

        var text = GridSurface.CreatePopup(table.Popup.Build(row, MenuTrigger.Context)!);
        Assert.False(text.StaysOpen); // light dismiss
        Assert.Equal("Details", ((TextBlock)((Border)text.Child).Child).Text);

        var hosted = GridSurface.CreatePopup(table.Popup.Build(row, MenuTrigger.Click)!);
        Assert.Same(button, ((Border)hosted.Child).Child);
    });

    [Fact]
    public void Apps_key_and_shift_f10_are_the_context_menu_key()
    {
        Assert.True(GridSurface.IsContextMenuKey(Key.Apps, shift: false));
        Assert.True(GridSurface.IsContextMenuKey(Key.F10, shift: true));
        Assert.False(GridSurface.IsContextMenuKey(Key.F10, shift: false));
    }
}
