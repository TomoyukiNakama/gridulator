using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Gridulator.Avalonia;
using Gridulator.Input;
using Gridulator.Samples;

namespace Gridulator.Avalonia.Tests;

public sealed class TestApp : Application
{
    public override void Initialize() => Styles.Add(new global::Avalonia.Themes.Fluent2.Fluent2Theme());
}

public static class TestEntry
{
    public static AppBuilder BuildAvaloniaApp() => AppBuilder.Configure<TestApp>()
        .UseSkia()
        .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}

public class GridControlTests
{
    private static readonly HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(TestEntry));

    private static void Ui(Action action) => Session.Dispatch(action, CancellationToken.None).GetAwaiter().GetResult();

    private static (Window Window, GridControl Grid) Create()
    {
        var grid = new GridControl();
        grid.Load(DemoData.CreateOptions(200));
        var window = new Window { Width = 900, Height = 500, Content = grid };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, grid);
    }

    private static Color PixelAt(WriteableBitmap bitmap, double x, double y)
    {
        using var fb = bitmap.Lock();
        var value = System.Runtime.InteropServices.Marshal.ReadInt32(fb.Address, ((int)y * fb.RowBytes) + ((int)x * 4));
        var bytes = BitConverter.GetBytes(value);
        return fb.Format == global::Avalonia.Platform.PixelFormat.Rgba8888
            ? Color.FromArgb(bytes[3], bytes[0], bytes[1], bytes[2])
            : Color.FromArgb(bytes[3], bytes[2], bytes[1], bytes[0]);
    }

    [Fact]
    public void Renders_header_and_striped_rows_with_tabulator_colors() => Ui(() =>
    {
        var (window, grid) = Create();
        var frame = window.CaptureRenderedFrame()!;
        var view = grid.View!;
        var x = view.GetColumnViewX(grid.Table!.GetColumn("dob")!) + 3;
        Assert.Equal(Color.FromRgb(0xe6, 0xe6, 0xe6), PixelAt(frame, x, view.HeaderHeight - 8));
        Assert.Equal(Colors.White, PixelAt(frame, x, view.BodyRect.Y + 2));
        Assert.Equal(Color.FromRgb(0xef, 0xef, 0xef), PixelAt(frame, x, view.BodyRect.Y + view.RowHeight + 2));
        window.Close();
    });

    [Fact]
    public void Mouse_click_on_header_sorts() => Ui(() =>
    {
        var (window, grid) = Create();
        var view = grid.View!;
        var age = grid.Table!.GetColumn("progress")!;
        var p = new Point(view.GetColumnViewX(age) + 10, 8);
        window.MouseDown(p, MouseButton.Left);
        window.MouseUp(p, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(SortDirection.Asc, age.SortDirection);
        window.Close();
    });

    [Fact]
    public void Typing_on_focused_cell_opens_text_editor_and_enter_commits() => Ui(() =>
    {
        var (window, grid) = Create();
        var view = grid.View!;
        var name = grid.Table!.GetColumn("name")!;
        var p = new Point(view.GetColumnViewX(name) + 10, view.BodyRect.Y + 5);
        window.MouseDown(p, MouseButton.Left);
        window.MouseUp(p, MouseButton.Left); // click on an editable cell starts editing (editTriggerEvent focus)
        Dispatcher.UIThread.RunJobs();
        var box = grid.GetVisualChildren().OfType<TextBox>().Single();
        box.Text = "Typed";
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Typed", view.Rows.OfType<Row>().First().GetValue("name"));
        Assert.Empty(grid.GetVisualChildren().OfType<TextBox>());
        window.Close();
    });

    [Fact]
    public void Blocking_validation_keeps_editor_open() => Ui(() =>
    {
        var (window, grid) = Create();
        var cell = grid.View!.Rows.OfType<Row>().First().GetCell("name")!;
        var original = cell.Value;
        grid.Controller!.BeginEdit(cell, null);
        grid.GetVisualChildren().OfType<TextBox>().Single().Text = string.Empty;
        Assert.False(((IGridHost)grid).CommitActiveEditor());
        Assert.Single(grid.GetVisualChildren().OfType<TextBox>());
        Assert.Equal(original, cell.Value);
        grid.Controller.CancelEditor();
        Assert.Empty(grid.GetVisualChildren().OfType<TextBox>());
        window.Close();
    });

    [Fact]
    public void List_editor_uses_combo_box_values() => Ui(() =>
    {
        var (window, grid) = Create();
        var cell = grid.View!.Rows.OfType<Row>().First().GetCell("gender")!;
        grid.Controller!.BeginEdit(cell, null);
        var combo = grid.GetVisualChildren().OfType<ComboBox>().Single();
        Assert.Equal(2, combo.ItemCount);
        var expected = cell.Value as string == "male" ? "female" : "male";
        combo.SelectedIndex = expected == "female" ? 1 : 0;
        ((IGridHost)grid).CommitActiveEditor();
        Assert.Equal(expected, cell.Value);
        window.Close();
    });

    [Fact]
    public void Hovering_a_cell_sets_the_tooltip() => Ui(() =>
    {
        var (window, grid) = Create();
        var view = grid.View!;
        var name = grid.Table!.GetColumn("name")!;
        window.MouseMove(new Point(view.GetColumnViewX(name) + 10, view.BodyRect.Y + 5));
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(view.Rows.OfType<Row>().First().GetValue("name"), ToolTip.GetTip(grid));
        window.MouseMove(new Point(view.GetColumnViewX(grid.Table.GetColumn("rating")!) + 10, 8));
        Assert.Equal("Rating out of 5", ToolTip.GetTip(grid));
        window.Close();
    });

    [Fact]
    public void Scrollbars_follow_view() => Ui(() =>
    {
        var (window, grid) = Create();
        var v = grid.GetVisualChildren().OfType<ScrollBar>().Single(s => s.Orientation == global::Avalonia.Layout.Orientation.Vertical);
        Assert.True(v.IsVisible);
        grid.View!.SetScroll(0, 300);
        Assert.Equal(300, v.Value);
        v.Value = 100;
        Assert.Equal(100, grid.View.ScrollY);
        window.Close();
    });
}
