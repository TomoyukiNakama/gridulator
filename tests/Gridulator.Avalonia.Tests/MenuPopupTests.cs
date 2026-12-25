using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Gridulator.Avalonia;
using Gridulator.Modules;

namespace Gridulator.Avalonia.Tests;

/// <summary>Menus and popups shown through <c>IGridHost.ShowMenu</c> / <c>ShowPopup</c> (headless: nothing appears on screen).</summary>
public class MenuPopupTests
{
    private static void Ui(Action action) => GridControlTests.RunOnUi(action);

    private static (Window Window, GridControl Grid) Create(Action<TableOptions> configure)
    {
        var options = new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("Name", "name") { Width = 120 }, new("Age", "age") { Width = 80 } },
            Data = new List<Dictionary<string, object?>>
            {
                new() { ["id"] = 1, ["name"] = "Oli", ["age"] = 12 },
                new() { ["id"] = 2, ["name"] = "Mary", ["age"] = 1 },
            },
        };
        configure(options);
        var grid = new GridControl();
        grid.Load(options);
        var window = new Window { Width = 500, Height = 300, Content = grid };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, grid);
    }

    private static Point CellPoint(GridControl grid, int row, string field)
    {
        var view = grid.View!;
        return new Point(view.GetColumnViewX(grid.Table!.GetColumn(field)!) + 10, view.BodyRect.Y + (row * view.RowHeight) + (view.RowHeight / 2));
    }

    [Fact]
    public void Native_menu_mirrors_the_core_menu()
    {
        var table = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("Name", "name") },
            Data = new List<Dictionary<string, object?>> { new() { ["id"] = 1, ["name"] = "Oli" } },
            RowContextMenu = new List<GridMenuItem>
            {
                new("Save_as", (Action<GridComponent>?)null),
                GridMenuItem.CreateSeparator(),
                new("Off", (Action<GridComponent>?)null) { Disabled = true },
                new("More", new List<GridMenuItem> { new("Child", (Action<GridComponent>?)null) }),
            },
        });
        Ui(() =>
        {
            var menu = table.Menu.Build(GridComponent.ForRow(table.GetRow(1)!, null), MenuTrigger.Context)!;
            var native = Primitives.GridSurface.CreateContextMenu(menu);
            var items = native.Items.Cast<object>().ToList();
            Assert.Equal(4, items.Count);
            Assert.Equal("Save__as", ((MenuItem)items[0]).Header); // '_' is an access key marker; doubled to show as typed
            Assert.IsType<Separator>(items[1]);
            Assert.False(((MenuItem)items[2]).IsEnabled);
            Assert.Equal("Child", ((MenuItem)((MenuItem)items[3]).Items[0]!).Header);
        });
    }

    [Fact]
    public void Right_click_opens_the_row_menu_runs_the_action_and_reports_closing() => Ui(() =>
    {
        Row? acted = null;
        var (window, grid) = Create(o => o.RowContextMenu = new List<GridMenuItem> { new("Delete", c => acted = c.Row) });
        var events = new List<string>();
        grid.Table!.MenuOpened += (_, e) => events.Add("opened " + e.Component.Row!.Index);
        grid.Table.MenuClosed += (_, e) => events.Add("closed " + e.Component.Row!.Index);

        var p = CellPoint(grid, 1, "age");
        window.MouseDown(p, MouseButton.Right);
        window.MouseUp(p, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();

        var surface = grid.Surface!;
        var native = surface.OpenMenu;
        Assert.NotNull(native);
        Assert.True(native!.IsOpen);
        var item = (MenuItem)native.Items[0]!;
        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        native.Close();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(2, acted!.Index);
        Assert.Equal(new[] { "opened 2", "closed 2" }, events);
        Assert.Null(surface.OpenMenu);
        window.Close();
    });

    [Fact]
    public void Text_popup_opens_and_closes() => Ui(() =>
    {
        var (window, grid) = Create(o => o.Columns[0].ClickPopupFunction = c => "Hello " + c.Cell!.Value);
        var closed = 0;
        grid.Table!.PopupClosed += (_, _) => closed++;
        var p = CellPoint(grid, 0, "name");
        window.MouseMove(p);
        window.MouseDown(p, MouseButton.Left);
        window.MouseUp(p, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();

        var popup = grid.Surface!.OpenPopup;
        Assert.NotNull(popup);
        Assert.True(popup!.IsOpen);
        Assert.Equal("Hello Oli", ((TextBlock)((Border)popup.Child!).Child!).Text);
        popup.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, closed);
        Assert.Null(grid.Surface.OpenPopup);
        window.Close();
    });

    [Fact]
    public void Popup_shows_an_application_control_and_gives_it_back_on_close() => Ui(() =>
    {
        var button = new Button { Content = "Act" };
        var (window, grid) = Create(o => o.RowContextPopupFunction = _ => button);
        var p = CellPoint(grid, 0, "age");
        window.MouseDown(p, MouseButton.Right);
        window.MouseUp(p, MouseButton.Right);
        Dispatcher.UIThread.RunJobs();
        var popup = grid.Surface!.OpenPopup!;
        Assert.Same(button, ((Border)popup.Child!).Child);
        popup.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Null(button.Parent);
        window.Close();
    });

    [Fact]
    public void Context_menu_key_and_shift_f10_open_the_focused_cell_menu() => Ui(() =>
    {
        var (window, grid) = Create(o => o.Columns[1].ContextMenu = new List<GridMenuItem> { new("Cell", (Action<GridComponent>?)null) });
        grid.FocusedCell = grid.Table!.GetRow(2)!.GetCell("age");
        grid.Surface!.Focus();
        window.KeyPressQwerty(PhysicalKey.F10, RawInputModifiers.Shift);
        Dispatcher.UIThread.RunJobs();
        Assert.NotNull(grid.Surface.OpenMenu);
        Assert.Same(grid.FocusedCell, grid.Table.Menu.Current!.Target.Cell);
        grid.Surface.OpenMenu!.Close();
        Assert.True(Primitives.GridSurface.IsContextMenuKey(Key.Apps, shift: false));
        Assert.False(Primitives.GridSurface.IsContextMenuKey(Key.F10, shift: false));
        window.Close();
    });
}
