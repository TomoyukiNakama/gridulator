using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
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

    /// <summary>Runs on the shared headless UI thread (one session per test assembly).</summary>
    internal static void RunOnUi(Action action) => Ui(action);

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
        var p = new Point(view.GetColumnViewX(age) + (age.Width / 2), 8); // the middle: the left of the title can hold the header menu button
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
        var box = grid.GetVisualDescendants().OfType<TextBox>().Single();
        box.Text = "Typed";
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("Typed", view.Rows.OfType<Row>().First().GetValue("name"));
        Assert.Empty(grid.GetVisualDescendants().OfType<TextBox>());
        window.Close();
    });

    [Fact]
    public void Blocking_validation_keeps_editor_open() => Ui(() =>
    {
        var (window, grid) = Create();
        var cell = grid.View!.Rows.OfType<Row>().First().GetCell("name")!;
        var original = cell.Value;
        grid.Controller!.BeginEdit(cell, null);
        grid.GetVisualDescendants().OfType<TextBox>().Single().Text = string.Empty;
        Assert.False(((IGridHost)grid.Surface!).CommitActiveEditor());
        Assert.Single(grid.GetVisualDescendants().OfType<TextBox>());
        Assert.Equal(original, cell.Value);
        grid.Controller.CancelEditor();
        Assert.Empty(grid.GetVisualDescendants().OfType<TextBox>());
        window.Close();
    });

    [Fact]
    public void List_editor_uses_combo_box_values() => Ui(() =>
    {
        var (window, grid) = Create();
        var cell = grid.View!.Rows.OfType<Row>().First().GetCell("gender")!;
        grid.Controller!.BeginEdit(cell, null);
        var combo = grid.GetVisualDescendants().OfType<ComboBox>().Single();
        Assert.Equal(2, combo.ItemCount);
        var expected = cell.Value as string == "male" ? "female" : "male";
        combo.SelectedIndex = expected == "female" ? 1 : 0;
        ((IGridHost)grid.Surface!).CommitActiveEditor();
        Assert.Equal(expected, cell.Value);
        window.Close();
    });

    [Fact]
    public void Date_editor_is_a_calendar_date_picker_and_keeps_the_column_format() => Ui(() =>
    {
        var (window, grid) = Create();
        var cell = grid.View!.Rows.OfType<Row>().First().GetCell("dob")!;
        var original = DateTime.ParseExact((string)cell.Value!, "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);
        grid.Controller!.BeginEdit(cell, null);
        Dispatcher.UIThread.RunJobs();
        var picker = grid.GetVisualDescendants().OfType<CalendarDatePicker>().Single();
        Assert.Equal(original, picker.SelectedDate);
        picker.SelectedDate = original.AddDays(1);
        Dispatcher.UIThread.RunJobs();
        Assert.True(((IGridHost)grid.Surface!).CommitActiveEditor());
        Assert.Equal(original.AddDays(1).ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture), cell.Value);
        window.Close();
    });

    [Fact]
    public void Star_editor_shows_no_control_and_range_editor_is_a_slider() => Ui(() =>
    {
        var (window, grid) = Create();
        var row = grid.View!.Rows.OfType<Row>().First();
        Assert.True(grid.Controller!.BeginEdit(row.GetCell("rating")!, null));
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(grid.GetVisualDescendants().OfType<TextBox>()); // drawn in the cell by Core
        grid.Controller.CancelEditor();

        DemoData.SetProgressSlider(grid.Table!, true);
        var cell = row.GetCell("progress")!;
        Assert.True(grid.Controller.BeginEdit(cell, null));
        Dispatcher.UIThread.RunJobs();
        var slider = grid.GetVisualDescendants().OfType<Slider>().Single();
        Assert.Equal(Convert.ToDouble(cell.Value, System.Globalization.CultureInfo.InvariantCulture), slider.Value);
        slider.Value = 42.4;
        Assert.True(((IGridHost)grid.Surface!).CommitActiveEditor());
        Assert.Equal(42, cell.Value);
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
        Assert.Equal(view.Rows.OfType<Row>().First().GetValue("name"), ToolTip.GetTip(grid.Surface!));
        var rating = grid.Table.GetColumn("rating")!;
        window.MouseMove(new Point(view.GetColumnViewX(rating) + (rating.Width / 2), 8));
        Assert.Equal("Rating out of 5", ToolTip.GetTip(grid.Surface!));
        window.Close();
    });

    [Fact]
    public void Default_theme_provides_surface_and_scrollbars() => Ui(() =>
    {
        var (window, grid) = Create();
        Assert.Same(GridControl.DefaultTheme, grid.Theme);
        Assert.NotNull(grid.Surface);
        Assert.Equal(2, grid.GetVisualDescendants().OfType<ScrollBar>().Count());
        Assert.Equal(grid.Surface!.Bounds.Width, grid.View!.ViewportWidth);
        Assert.True(grid.Surface.Bounds.Width < 900, "surface leaves room for the vertical scroll bar");
        window.Close();
    });

    [Fact]
    public void Application_control_theme_replaces_the_default() => Ui(() =>
    {
        // A ControlTheme keyed by the control type in resources wins over the built-in one; scroll bars are optional.
        var theme = new global::Avalonia.Styling.ControlTheme(typeof(GridControl))
        {
            Setters =
            {
                new global::Avalonia.Styling.Setter(TemplatedControl.TemplateProperty, new global::Avalonia.Controls.Templates.FuncControlTemplate<GridControl>((_, scope) =>
                    new Border
                    {
                        BorderBrush = Brushes.Red,
                        BorderThickness = new Thickness(3),
                        Child = new global::Gridulator.Avalonia.Primitives.GridSurface { Name = "PART_Surface" }.RegisterInNameScope(scope),
                    })),
            },
        };
        var grid = new GridControl();
        grid.Load(DemoData.CreateOptions(200));
        var window = new Window { Width = 900, Height = 500, Content = grid };
        window.Resources[typeof(GridControl)] = theme;
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.Same(theme, grid.Theme); // the resource theme replaced the built-in fallback
        Assert.Empty(grid.GetVisualDescendants().OfType<ScrollBar>());
        Assert.Equal(894, grid.View!.ViewportWidth);
        grid.Controller!.Wheel(0, 3, Gridulator.Input.KeyModifiers.None);
        Assert.True(grid.View.ScrollY > 0);
        window.Close();
    });

    [Fact]
    public void Theme_set_in_code_is_kept() => Ui(() =>
    {
        var mine = new global::Avalonia.Styling.ControlTheme(typeof(GridControl)) { BasedOn = GridControl.DefaultTheme };
        var grid = new GridControl { Theme = mine };
        var window = new Window { Width = 900, Height = 500, Content = grid };
        window.Resources[typeof(GridControl)] = new global::Avalonia.Styling.ControlTheme(typeof(GridControl));
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.Same(mine, grid.Theme);
        Assert.NotNull(grid.Surface);
        window.Close();
    });

    [Fact]
    public void Horizontal_scrollbar_stays_hidden_when_columns_fit() => Ui(() =>
    {
        // Regression: ScrollBar recomputed IsVisible from its range and showed an unneeded horizontal bar.
        var grid = new GridControl();
        grid.Load(DemoData.CreateOptions(1000)); // fitColumns: never needs horizontal scrolling
        var window = new Window { Width = 1100, Height = 587, Content = grid };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var bars = grid.GetVisualDescendants().OfType<ScrollBar>().ToList();
        Assert.True(bars.Single(b => b.Orientation == global::Avalonia.Layout.Orientation.Vertical).IsVisible);
        Assert.False(bars.Single(b => b.Orientation == global::Avalonia.Layout.Orientation.Horizontal).IsVisible);
        Assert.Equal(587, grid.View!.ViewportHeight);
        window.Close();
    });

    [Fact]
    public void Scrollbars_follow_view() => Ui(() =>
    {
        var (window, grid) = Create();
        var v = grid.GetVisualDescendants().OfType<ScrollBar>().Single(s => s.Orientation == global::Avalonia.Layout.Orientation.Vertical);
        Assert.True(v.IsVisible);
        grid.View!.SetScroll(0, 300);
        Assert.Equal(300, v.Value);
        v.Value = 100;
        Assert.Equal(100, grid.View.ScrollY);
        window.Close();
    });

    // A red 3 x 2 PNG as a data URI (upstream: the img src can be any URL the browser loads).
    private const string RedPng = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAMAAAACCAIAAAASFvFNAAAAEElEQVR4nGP4z8AAQQxwFgBB0gX7h/C5SAAAAABJRU5ErkJggg==";

    [Fact]
    public void Image_formatter_decodes_and_draws_the_image() => Ui(() =>
    {
        var grid = new GridControl();
        grid.Load(new TableOptions
        {
            Columns = new List<ColumnDefinition>
            {
                new("Photo", "photo")
                {
                    Formatter = "image", HozAlign = HorizontalAlign.Center, Width = 120,
                    FormatterParams = new Gridulator.Data.ParamBag().With("width", 30).With("height", 16),
                },
            },
            Data = new[] { new Dictionary<string, object?> { ["photo"] = RedPng } },
        });
        var window = new Window { Width = 300, Height = 200, Content = grid };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var frame = window.CaptureRenderedFrame()!;
        var view = grid.View!;
        var rect = view.GetCellRect(grid.Table!.GetRows()[0].GetCell("photo")!);
        var c = PixelAt(frame, rect.X + (rect.Width / 2), rect.Y + (rect.Height / 2));
        Assert.True(c.R > 200 && c.G < 60 && c.B < 60, $"expected red, got {c}");
        window.Close();
    });
}
