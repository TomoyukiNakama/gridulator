using System.Drawing;
using System.Windows.Forms;
using Gridulator.WinForms;

namespace Gridulator.WinForms.Tests;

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

    [Fact]
    public void FitDataTable_preferred_width_is_the_column_width()
    {
        using var control = new GridControl { Size = new Size(900, 400) };
        control.Load(Options(LayoutMode.FitDataTable, 5));
        var content = control.Table!.Columns.VisibleLeaves.Sum(c => c.Width);
        var scale = control.DeviceDpi / 96.0;
        var preferred = control.GetPreferredSize(Size.Empty);
        Assert.Equal((int)Math.Ceiling(content * scale), preferred.Width);
        Assert.Equal(400, preferred.Height);
        Assert.Equal(content, control.View!.TableWidth, 1);
    }

    [Fact]
    public void FitDataTable_with_AutoSize_shrinks_and_grows_with_the_columns()
    {
        using var form = new Form { ClientSize = new Size(900, 400), ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-2000, -2000) };
        var control = new GridControl { Size = new Size(900, 400), AutoSize = true };
        control.Load(Options(LayoutMode.FitDataTable, 5));
        form.Controls.Add(control);
        form.PerformLayout();
        var scale = control.DeviceDpi / 96.0;
        Assert.Equal((int)Math.Ceiling(control.Table!.Columns.VisibleLeaves.Sum(c => c.Width) * scale), control.Width);
        Assert.Equal(400, control.Height);

        control.Table.GetColumn("name")!.SetWidth(400);
        control.View!.Update();
        Assert.Equal((int)Math.Ceiling(control.Table.Columns.VisibleLeaves.Sum(c => c.Width) * scale), control.Width);
    }

    [Fact]
    public void FitData_preferred_size_is_the_default()
    {
        using var control = new GridControl { Size = new Size(900, 400) };
        control.Load(Options(LayoutMode.FitData, 5));
        Assert.NotEqual(control.Table!.Columns.VisibleLeaves.Sum(c => c.Width), control.GetPreferredSize(Size.Empty).Width);
    }

    [Fact]
    public void Percent_width_includes_the_vertical_scroll_bar()
    {
        using var control = new GridControl();
        var scale = control.DeviceDpi / 96.0;
        control.Size = new Size((int)Math.Round(1000 * scale), (int)Math.Round(400 * scale));
        control.Load(Options(LayoutMode.FitData, 200, "10%"));
        Assert.True(control.View!.MaxScrollY > 0);
        Assert.True(control.View.ViewportWidth < 1000);
        Assert.Equal(100, control.Table!.GetColumn("code")!.Width);
    }
}
