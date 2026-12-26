using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Gridulator.Data;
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
        // An element outside any tree only gets its default (theme) style once initialized, as XAML or a parent would do.
        var control = new GridControl();
        control.BeginInit();
        control.EndInit();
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
        Assert.True(((IGridHost)control.Surface!).CommitActiveEditor());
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
        Assert.False(((IGridHost)control.Surface!).CommitActiveEditor());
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
        ((IGridHost)control.Surface!).CommitActiveEditor();
        Assert.Equal(expected, cell.Value);
    });

    [Fact]
    public void Date_editor_is_a_date_picker_and_keeps_the_column_format() => Sta(() =>
    {
        // The sample's "dob" column: text "dd/MM/yyyy" with the date editor's format param.
        var control = Create();
        var cell = control.Table!.RowManager.DisplayRows.OfType<Row>().First().GetCell("dob")!;
        var original = DateTime.ParseExact((string)cell.Value!, "dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(control.Controller!.BeginEdit(cell, null));
        var picker = Children(control).OfType<DatePicker>().Single();
        Assert.Equal(original, picker.SelectedDate);
        picker.SelectedDate = original.AddDays(1);
        Assert.True(((IGridHost)control.Surface!).CommitActiveEditor());
        Assert.Equal(original.AddDays(1).ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture), cell.Value);
        Assert.Empty(Children(control).OfType<DatePicker>());
    });

    [Fact]
    public void Datetime_editor_has_a_date_picker_and_a_time_box_and_keeps_DateTime() => Sta(() =>
    {
        var control = new GridControl();
        control.BeginInit();
        control.EndInit();
        control.Load(new TableOptions
        {
            Columns = { new ColumnDefinition("When", "when") { Editor = "datetime", Width = 220 } },
            Data = new[] { new Dictionary<string, object?> { ["when"] = new DateTime(2026, 3, 4, 9, 30, 0) } },
        });
        control.Measure(new Size(600, 300));
        control.Arrange(new Rect(0, 0, 600, 300));
        control.UpdateLayout();
        var cell = control.Table!.GetRows()[0].GetCell("when")!;
        Assert.True(control.Controller!.BeginEdit(cell, null));
        control.UpdateLayout();
        var picker = Children(control).OfType<DatePicker>().Single();
        var time = Children(control).OfType<TextBox>().Single(b => b is not DatePickerTextBox);
        Assert.Equal(new DateTime(2026, 3, 4), picker.SelectedDate);
        Assert.Equal("09:30", time.Text);
        picker.SelectedDate = new DateTime(2026, 3, 10);
        time.Text = "18:05";
        Assert.True(((IGridHost)control.Surface!).CommitActiveEditor());
        Assert.Equal(new DateTime(2026, 3, 10, 18, 5, 0), cell.Value);
    });

    [Fact]
    public void Star_editor_shows_no_control_and_range_editor_is_a_slider() => Sta(() =>
    {
        var control = Create();
        var row = control.Table!.RowManager.DisplayRows.OfType<Row>().First();
        Assert.True(control.Controller!.BeginEdit(row.GetCell("rating")!, null));
        Assert.Empty(Children(control).OfType<TextBox>()); // drawn in the cell by Core
        control.Controller.CancelEditor();

        DemoData.SetProgressSlider(control.Table, true);
        var cell = row.GetCell("progress")!;
        Assert.True(control.Controller.BeginEdit(cell, null));
        control.UpdateLayout();
        var slider = Children(control).OfType<Slider>().Single();
        Assert.Equal(0, slider.Minimum);
        Assert.Equal(100, slider.Maximum);
        Assert.Equal(Convert.ToDouble(cell.Value, System.Globalization.CultureInfo.InvariantCulture), slider.Value);
        slider.Value = 42.4;
        Assert.True(((IGridHost)control.Surface!).CommitActiveEditor());
        Assert.Equal(42, cell.Value); // snapped to the step, and an int like the original
    });

    [Fact]
    public void Default_template_provides_surface_and_scrollbars() => Sta(() =>
    {
        var control = Create();
        Assert.NotNull(control.Surface);
        Assert.Equal(2, Children(control).OfType<ScrollBar>().Count(s => s.Name.StartsWith("PART_", StringComparison.Ordinal)));
        Assert.False(control.Surface!.ActualWidth > 900 - SystemParameters.VerticalScrollBarWidth + 0.5, "surface leaves room for the vertical scroll bar");
        Assert.Equal(control.Surface.ActualWidth, control.View!.ViewportWidth);
    });

    [Fact]
    public void Custom_template_without_scrollbars_still_renders_and_scrolls() => Sta(() =>
    {
        var template = (ControlTemplate)System.Windows.Markup.XamlReader.Parse("""
            <ControlTemplate TargetType="{x:Type g:GridControl}"
                             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
                             xmlns:g="clr-namespace:Gridulator.Wpf;assembly=Gridulator.Wpf"
                             xmlns:p="clr-namespace:Gridulator.Wpf.Primitives;assembly=Gridulator.Wpf">
                <Border BorderBrush="Red" BorderThickness="3">
                    <p:GridSurface x:Name="PART_Surface" />
                </Border>
            </ControlTemplate>
            """);
        var control = new GridControl { Template = template };
        control.Load(DemoData.CreateOptions(200));
        control.Measure(new Size(900, 500));
        control.Arrange(new Rect(0, 0, 900, 500));
        control.UpdateLayout();
        Assert.Equal(894, control.View!.ViewportWidth);
        Assert.Empty(Children(control).OfType<ScrollBar>());
        control.Controller!.Wheel(0, 3, KeyModifiers.None);
        Assert.True(control.View.ScrollY > 0);
        var bitmap = new RenderTargetBitmap(900, 500, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(control);
        Assert.Equal(Colors.Red, PixelAt(bitmap, 1, 250));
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

    [Fact]
    public void List_editor_wider_than_its_cell_does_not_loop_layout()
    {
        // #52: the surface measured the editor with its own size, then PositionEditors measured it again with the
        // (narrower) cell size. Each change of the editor's DesiredSize outside the surface's measure invalidated the
        // surface's measure, so layout never settled and the dispatcher never became idle (100% CPU).
        // Run on a background STA thread with a time limit so a regression fails instead of hanging the test run.
        ExceptionDispatchInfo? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                var grid = new GridControl();
                var source = new System.Windows.Interop.HwndSource(new System.Windows.Interop.HwndSourceParameters("GridulatorEditorLayoutTest")
                {
                    Width = 400, Height = 200, WindowStyle = 0, PositionX = -32000, PositionY = -32000,
                })
                {
                    RootVisual = new Border { Width = 400, Height = 200, Child = grid },
                };
                using (source)
                {
                    var table = grid.Load(new TableOptions
                    {
                        Data = Enumerable.Range(0, 3).Select(_ => new Dictionary<string, object?> { ["Size"] = "M" }).ToList(),
                        Columns =
                        {
                            // Auto width: fits "Size"/"M", narrower than the combo box showing "Medium" and its arrow.
                            new ColumnDefinition("Size", "Size")
                            {
                                Editor = "list",
                                EditorParams = new ParamBag().With("values", new Dictionary<string, object?>
                                {
                                    ["S"] = "Small and long", ["M"] = "Medium and long", ["L"] = "Large and long",
                                }),
                            },
                        },
                    });
                    Assert.True(Idle(TimeSpan.FromSeconds(10)), "layout settles after loading");
                    Assert.True(table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("Size")!));
                    var combo = Children(grid).OfType<ComboBox>().Single();
                    combo.IsDropDownOpen = true;
                    Assert.True(Idle(TimeSpan.FromSeconds(10)), "layout settles with the list editor open");
                    Assert.True(grid.Surface!.IsMeasureValid && grid.Surface.IsArrangeValid);
                    var cell = grid.View!.GetCellRect(table.GetRows(RowRange.Display)[1].GetCell("Size")!);
                    Assert.True(combo.RenderSize.Width <= cell.Width, "the editor stays inside its cell");
                    combo.IsDropDownOpen = false;
                    table.Edit.Cancel();
                }
            }
            catch (Exception ex)
            {
                error = ExceptionDispatchInfo.Capture(ex);
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(60)), "the WPF thread finished (layout loop?)");
        error?.Throw();
    }

    /// <summary>Waits until the dispatcher reaches idle priority; false if it does not within <paramref name="timeout"/>.</summary>
    private static bool Idle(TimeSpan timeout)
    {
        try
        {
            Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle, CancellationToken.None, timeout);
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    /// <summary>All visual descendants (editors and scroll bars live inside the control template).</summary>
    private static IEnumerable<DependencyObject> Children(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            yield return child;
            foreach (var d in Children(child)) yield return d;
        }
    }

    // A red 3 x 2 PNG as a data URI (upstream: the img src can be any URL the browser loads).
    private const string RedPng = "data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAMAAAACCAIAAAASFvFNAAAAEElEQVR4nGP4z8AAQQxwFgBB0gX7h/C5SAAAAABJRU5ErkJggg==";

    [Fact]
    public void Image_formatter_decodes_and_draws_the_image() => Sta(() =>
    {
        var control = new GridControl();
        control.BeginInit();
        control.EndInit();
        control.Load(new TableOptions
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
        control.Measure(new Size(300, 200));
        control.Arrange(new Rect(0, 0, 300, 200));
        control.UpdateLayout();
        var view = control.View!;
        var rect = view.GetCellRect(control.Table!.GetRows()[0].GetCell("photo")!);
        var bitmap = new RenderTargetBitmap(300, 200, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(control);
        var c = PixelAt(bitmap, rect.X + (rect.Width / 2), rect.Y + (rect.Height / 2));
        Assert.True(c.R > 200 && c.G < 60 && c.B < 60, $"expected red, got {c}");
    });
}
