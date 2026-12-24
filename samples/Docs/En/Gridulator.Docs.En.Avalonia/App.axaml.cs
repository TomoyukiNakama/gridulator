using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Gridulator.Avalonia;
using Gridulator.Docs.Avalonia.Tutorial;

namespace Gridulator.Docs.Avalonia;

/// <summary>
/// Usage: <c>Gridulator.Docs.En.Avalonia [step] [--snapshot image.png]</c>. Steps: display / columns / sortfilter / edit / binding.
/// --snapshot takes an image for the documentation: it shows the window off-screen without taking focus, saves it as PNG and exits.
/// </summary>
public partial class App : Application
{
    private static readonly Dictionary<string, Func<Window>> Steps = new()
    {
        ["display"] = () => new DisplayWindow(),
        ["columns"] = () => new ColumnsWindow(),
        ["sortfilter"] = () => new SortFilterWindow(),
        ["edit"] = () => new EditWindow(),
        ["binding"] = () => new BindingWindow(),
    };

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var args = desktop.Args ?? Array.Empty<string>();
            var step = args.FirstOrDefault(Steps.ContainsKey) ?? "display";
            var window = Steps[step]();
            var i = Array.IndexOf(args, "--snapshot");
            if (i >= 0 && i + 1 < args.Length)
            {
                var path = args[i + 1];
                window.WindowStartupLocation = WindowStartupLocation.Manual;
                window.Position = new PixelPoint(-32000, -32000);
                window.ShowActivated = false;
                window.ShowInTaskbar = false;
                window.Opened += (_, _) => Dispatcher.UIThread.Post(() =>
                {
                    Prepare(step, window);
                    Dispatcher.UIThread.Post(() =>
                    {
                        Save((Control)window.Content!, path);
                        desktop.Shutdown();
                    }, DispatcherPriority.Background);
                }, DispatcherPriority.Background);
            }

            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Sets up the state after user actions, for the images (not tutorial code).</summary>
    private static void Prepare(string step, Window window)
    {
        var grid = window.GetVisualDescendants().OfType<GridControl>().First();
        var table = grid.Table!;
        switch (step)
        {
            case "sortfilter":
                table.Filter.SetHeaderFilterValue(table.GetColumn("Category")!, "Fruit");
                break;
            case "edit":
                table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("Price")!);
                break;
            case "binding":
                window.GetType().GetMethod("OnAdd", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(window, new object?[] { null, null });
                var display = table.GetRows(RowRange.Display);
                var added = display[display.Count - 1];
                grid.ScrollToRow(added);
                table.Edit.BeginEdit(added.GetCell("Price")!);
                table.Edit.Commit("150");
                break;
        }
    }

    private static void Save(Control element, string path)
    {
        var scale = TopLevel.GetTopLevel(element)?.RenderScaling ?? 1;
        using var bitmap = new RenderTargetBitmap(
            new PixelSize((int)Math.Ceiling(element.Bounds.Width * scale), (int)Math.Ceiling(element.Bounds.Height * scale)),
            new Vector(96 * scale, 96 * scale));
        bitmap.Render(TopLevel.GetTopLevel(element)!);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        bitmap.Save(path, new PngBitmapEncoderOptions());
    }
}
