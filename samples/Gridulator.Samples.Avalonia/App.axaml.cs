using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace Gridulator.Samples.Avalonia;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var window = new MainWindow();
            desktop.MainWindow = window;
            var args = desktop.Args ?? Array.Empty<string>();
            if (args.Length >= 2 && args[0] == "--snapshot")
            {
                // Render the grid to a PNG and exit (used to check rendering without a person at the screen).
                window.Opened += (_, _) => Dispatcher.UIThread.Post(() =>
                {
                    Snapshot.Apply(window.Table, args.Length >= 3 ? args[2] : "default");
                    Dispatcher.UIThread.Post(() =>
                    {
                        var grid = window.Grid;
                        var scale = window.RenderScaling;
                        using var bitmap = new RenderTargetBitmap(
                            new PixelSize((int)Math.Ceiling(grid.Bounds.Width * scale), (int)Math.Ceiling(grid.Bounds.Height * scale)),
                            new Vector(96 * scale, 96 * scale));
                        bitmap.Render(grid);
                        bitmap.Save(args[1], new PngBitmapEncoderOptions());
                        desktop.Shutdown();
                    }, DispatcherPriority.Background);
                }, DispatcherPriority.Background);
            }
        }

        base.OnFrameworkInitializationCompleted();
    }
}

internal static class Snapshot
{
    public static void Apply(GridTable table, string scenario)
    {
        switch (scenario)
        {
            case "group":
                table.Groups.SetGroupBy("gender");
                break;
            case "page":
                table.Pages.SetEnabled(true);
                break;
            case "frozen":
                table.Pages.SetEnabled(true);
                DemoData.SetTopRowsFrozen(table, true);
                break;
            case "notes":
                DemoData.SetNotesVisible(table, true);
                break;
            case "staredit":
                table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("rating")!);
                break;
            case "rangeedit":
                DemoData.SetProgressSlider(table, true);
                table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("progress")!);
                break;
            case "progressedit":
                table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("progress")!);
                break;
            case "dateedit":
                table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("dob")!);
                break;
            case "fitdata":
                DemoData.SetFitDataTable(table, true);
                break;
            case "midnight":
                table.Theme = Rendering.GridTheme.Midnight;
                break;
            case "moverows":
                DemoData.SetMovableRows(table, true);
                break;
            case "responsive":
                DemoData.SetResponsive(table, true);
                break;
            case "ranges":
                DemoData.ShowRangeExample(table);
                break;
            case "select":
                table.Selection.SelectRows(table.GetRows(RowRange.Display).Take(3));
                table.Filter.SetHeaderFilterValue(table.GetColumn("name")!, "a");
                break;
        }
    }
}
