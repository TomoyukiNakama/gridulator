using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Threading;
using Gridulator.Avalonia;

namespace Gridulator.Avalonia.Tests;

public class LayoutModeTests
{
    private static TableOptions Options(LayoutMode layout, int rows, string? percent = null) => new()
    {
        Layout = layout,
        Columns =
        {
            new ColumnDefinition("Name", "name"),
            new ColumnDefinition("Code", "code") { Width = percent is null ? default(ColumnWidth?) : ColumnWidth.Parse(percent) },
        },
        Data = Enumerable.Range(1, rows).Select(i => new Dictionary<string, object?> { ["name"] = "Item " + i, ["code"] = i }).ToList(),
    };

    private static (Window Window, GridControl Grid) Create(TableOptions options, HorizontalAlignment alignment, double width = 900)
    {
        var grid = new GridControl { HorizontalAlignment = alignment };
        grid.Load(options);
        var window = new Window { Width = width, Height = 400, Content = grid };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, grid);
    }

    [Fact]
    public void FitDataTable_asks_for_the_column_width() => GridControlTests.RunOnUi(() =>
    {
        var (window, grid) = Create(Options(LayoutMode.FitDataTable, 5), HorizontalAlignment.Left);
        var content = grid.Table!.Columns.VisibleLeaves.Sum(c => c.Width);
        Assert.True(content < 900);
        Assert.Equal(content, grid.Bounds.Width, 1);
        Assert.Equal(content, grid.View!.TableWidth, 1);
        window.Close();
    });

    [Fact]
    public void FitDataTable_stretched_control_paints_only_the_columns() => GridControlTests.RunOnUi(() =>
    {
        var (window, grid) = Create(Options(LayoutMode.FitDataTable, 5), HorizontalAlignment.Stretch);
        Assert.Equal(900, grid.View!.ViewportWidth, 1);
        Assert.Equal(grid.Table!.Columns.VisibleLeaves.Sum(c => c.Width), grid.View.TableWidth, 1);
        window.Close();
    });

    [Fact]
    public void FitDataTable_grows_when_a_column_widens() => GridControlTests.RunOnUi(() =>
    {
        var (window, grid) = Create(Options(LayoutMode.FitDataTable, 5), HorizontalAlignment.Left);
        var before = grid.Bounds.Width;
        grid.Table!.GetColumn("name")!.SetWidth(300);
        Dispatcher.UIThread.RunJobs();
        Assert.True(grid.Bounds.Width > before);
        Assert.Equal(grid.Table.Columns.VisibleLeaves.Sum(c => c.Width), grid.Bounds.Width, 1);
        window.Close();
    });

    [Fact]
    public void Percent_width_includes_the_vertical_scroll_bar() => GridControlTests.RunOnUi(() =>
    {
        var (window, grid) = Create(Options(LayoutMode.FitData, 200, "10%"), HorizontalAlignment.Stretch, 1000);
        Assert.True(grid.View!.MaxScrollY > 0);
        Assert.True(grid.View.ViewportWidth < 1000);
        Assert.Equal(100, grid.Table!.GetColumn("code")!.Width);
        window.Close();
    });
}
