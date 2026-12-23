using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Gridulator.Input;
using Gridulator.Samples;
using Gridulator.Wpf;

namespace Gridulator.Wpf.Tests;

public class GridControlTests
{
    /// <summary>WPF needs an STA thread; xUnit runs tests on MTA threads.</summary>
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

    private static GridControl Create()
    {
        var control = new GridControl();
        control.Load(DemoData.CreateOptions(200));
        control.Measure(new Size(900, 500));
        control.Arrange(new Rect(0, 0, 900, 500));
        control.UpdateLayout();
        return control;
    }

    private static Color PixelAt(BitmapSource bitmap, double x, double y)
    {
        var pixels = new byte[4];
        bitmap.CopyPixels(new Int32Rect((int)x, (int)y, 1, 1), pixels, 4, 0);
        return Color.FromArgb(pixels[3], pixels[2], pixels[1], pixels[0]);
    }

    [Fact]
    public void Renders_header_and_striped_rows_with_tabulator_colors() => Sta(() =>
    {
        var control = Create();
        var view = control.View!;
        var bitmap = new RenderTargetBitmap(900, 500, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(control);
        var x = view.GetColumnViewX(control.Table!.GetColumn("dob")!) + 3;
        Assert.Equal(Color.FromRgb(0xe6, 0xe6, 0xe6), PixelAt(bitmap, x, view.HeaderHeight - 8));
        Assert.Equal(Colors.White, PixelAt(bitmap, x, view.BodyRect.Y + 2));
        Assert.Equal(Color.FromRgb(0xef, 0xef, 0xef), PixelAt(bitmap, x, view.BodyRect.Y + view.RowHeight + 2));
    });

    [Fact]
    public void Hosts_text_editor_and_commits_value() => Sta(() =>
    {
        var control = Create();
        var cell = control.Table!.RowManager.DisplayRows.OfType<Row>().First().GetCell("name")!;
        Assert.True(control.Controller!.BeginEdit(cell, null));
        var box = Children(control).OfType<TextBox>().Single();
        Assert.Equal(cell.Value, box.Text);
        box.Text = "Changed Name";
        Assert.True(((IGridHost)control).CommitActiveEditor());
        Assert.Equal("Changed Name", cell.Value);
        Assert.Empty(Children(control).OfType<TextBox>());
    });

    [Fact]
    public void Blocking_validation_keeps_editor_open() => Sta(() =>
    {
        var control = Create();
        var cell = control.Table!.RowManager.DisplayRows.OfType<Row>().First().GetCell("name")!;
        var original = cell.Value;
        control.Controller!.BeginEdit(cell, null);
        Children(control).OfType<TextBox>().Single().Text = string.Empty;
        Assert.False(((IGridHost)control).CommitActiveEditor());
        Assert.Single(Children(control).OfType<TextBox>());
        Assert.Equal(original, cell.Value);
        control.Controller.CancelEditor();
        Assert.Empty(Children(control).OfType<TextBox>());
    });

    [Fact]
    public void List_editor_uses_combo_box_values() => Sta(() =>
    {
        var control = Create();
        var cell = control.Table!.RowManager.DisplayRows.OfType<Row>().First().GetCell("gender")!;
        control.Controller!.BeginEdit(cell, null);
        var combo = Children(control).OfType<ComboBox>().Single();
        Assert.Equal(2, combo.Items.Count);
        var expected = cell.Value as string == "male" ? "female" : "male";
        combo.SelectedIndex = expected == "female" ? 1 : 0;
        ((IGridHost)control).CommitActiveEditor();
        Assert.Equal(expected, cell.Value);
    });

    [Fact]
    public void Scrollbars_follow_view() => Sta(() =>
    {
        var control = Create();
        var v = Children(control).OfType<ScrollBar>().Single(s => s.Orientation == Orientation.Vertical);
        Assert.Equal(Visibility.Visible, v.Visibility);
        control.View!.SetScroll(0, 300);
        Assert.Equal(300, v.Value);
        v.Value = 100;
        Assert.Equal(100, control.View.ScrollY);
    });

    private static IEnumerable<DependencyObject> Children(Visual parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++) yield return VisualTreeHelper.GetChild(parent, i);
    }
}
