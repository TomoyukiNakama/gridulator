using System.Runtime.ExceptionServices;
using System.Windows;
using Gridulator.Wpf;

namespace Gridulator.Wpf.Tests;

public class LayoutModeTests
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
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        error?.Throw();
    }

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

    private static GridControl Create(TableOptions options, HorizontalAlignment alignment, double width = 900)
    {
        var control = new GridControl { HorizontalAlignment = alignment };
        control.BeginInit();
        control.EndInit();
        control.Load(options);
        control.Measure(new Size(width, 400));
        control.Arrange(new Rect(0, 0, width, 400));
        control.UpdateLayout();
        return control;
    }

    [Fact]
    public void FitDataTable_asks_for_the_column_width() => Sta(() =>
    {
        var control = Create(Options(LayoutMode.FitDataTable, 5), HorizontalAlignment.Left);
        var content = control.Table!.Columns.VisibleLeaves.Sum(c => c.Width);
        Assert.True(content < 900);
        Assert.Equal(content, control.DesiredSize.Width, 1);
        Assert.Equal(content, control.View!.TableWidth, 1);
    });

    [Fact]
    public void FitDataTable_stretched_control_paints_only_the_columns() => Sta(() =>
    {
        var control = Create(Options(LayoutMode.FitDataTable, 5), HorizontalAlignment.Stretch);
        Assert.Equal(900, control.View!.ViewportWidth, 1);
        Assert.Equal(control.Table!.Columns.VisibleLeaves.Sum(c => c.Width), control.View.TableWidth, 1);
    });

    [Fact]
    public void FitData_asks_for_the_offered_width() => Sta(() =>
    {
        var control = Create(Options(LayoutMode.FitData, 5), HorizontalAlignment.Left);
        Assert.Equal(900, control.DesiredSize.Width, 1);
    });

    [Fact]
    public void Percent_width_includes_the_vertical_scroll_bar() => Sta(() =>
    {
        // Upstream takes "10%" of the table element's clientWidth, which includes the row holder's scroll bar.
        var control = Create(Options(LayoutMode.FitData, 200, "10%"), HorizontalAlignment.Stretch, 1000);
        Assert.True(control.View!.MaxScrollY > 0);
        Assert.True(control.View.ViewportWidth < 1000);
        Assert.Equal(100, control.Table!.GetColumn("code")!.Width);
    });
}
