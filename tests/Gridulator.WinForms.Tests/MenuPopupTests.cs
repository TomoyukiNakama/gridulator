using System.Windows.Forms;
using Gridulator.Modules;
using Gridulator.WinForms;

namespace Gridulator.WinForms.Tests;

/// <summary>
/// The native menu and popup built for <c>IGridHost.ShowMenu</c> / <c>ShowPopup</c>. They are built but not shown, so
/// the tests do not open windows on the desktop.
/// </summary>
public class MenuPopupTests
{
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
    public void Context_menu_strip_mirrors_the_core_menu_and_runs_actions()
    {
        var ran = new List<string>();
        var table = Table(o => o.RowContextMenu = new List<GridMenuItem>
        {
            new("Save & close", c => ran.Add("save " + c.Row!.Index)),
            GridMenuItem.CreateSeparator(),
            new("Off", _ => ran.Add("off")) { Disabled = true },
            new("More", new List<GridMenuItem> { new("Child", c => ran.Add("child")) }),
        });
        var menu = table.Menu.Build(GridComponent.ForRow(table.GetRow(1)!, null), MenuTrigger.Context)!;

        using var strip = GridControl.CreateContextMenu(menu);

        Assert.Equal(4, strip.Items.Count);
        var save = (ToolStripMenuItem)strip.Items[0];
        Assert.Equal("Save && close", save.Text); // '&' is an access key marker; doubled to show as typed
        Assert.IsType<ToolStripSeparator>(strip.Items[1]);
        Assert.False(strip.Items[2].Enabled);
        var more = (ToolStripMenuItem)strip.Items[3];
        Assert.Equal("Child", Assert.Single(more.DropDownItems.Cast<ToolStripItem>()).Text);

        save.PerformClick();
        more.DropDownItems[0].PerformClick();
        Assert.Equal(new[] { "save 1", "child" }, ran);
    }

    [Fact]
    public void Popup_shows_text_in_a_label_or_hosts_an_application_control()
    {
        var button = new Button { Text = "Act" };
        var table = Table(o =>
        {
            o.RowContextPopup = "Details";
            o.RowClickPopupFunction = _ => button;
        });
        var row = GridComponent.ForRow(table.GetRow(1)!, null);

        using (var text = GridControl.CreatePopup(table.Popup.Build(row, MenuTrigger.Context)!, 1))
        {
            var label = Assert.IsType<Label>(((ToolStripControlHost)text.Items[0]).Control);
            Assert.Equal("Details", label.Text);
            Assert.False(label.UseMnemonic);
        }

        using var hosted = GridControl.CreatePopup(table.Popup.Build(row, MenuTrigger.Click)!, 1);
        Assert.Same(button, ((ToolStripControlHost)hosted.Items[0]).Control);
        hosted.Items.Clear(); // what ShowPopup does on close: the control is not disposed with the popup
        hosted.Dispose();
        Assert.False(button.IsDisposed);
        button.Dispose();
    }

    [Fact]
    public void Apps_key_and_shift_f10_are_the_context_menu_key()
    {
        Assert.True(GridControl.IsContextMenuKey(Keys.Apps, shift: false));
        Assert.True(GridControl.IsContextMenuKey(Keys.F10, shift: true));
        Assert.False(GridControl.IsContextMenuKey(Keys.F10, shift: false));
    }
}
