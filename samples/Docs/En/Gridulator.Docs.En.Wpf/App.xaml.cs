using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Gridulator.Docs.Features;
using Gridulator.Docs.Wpf.Tutorial;
using Gridulator.Wpf;

namespace Gridulator.Docs.Wpf;

/// <summary>
/// Usage: <c>Gridulator.Docs.En.Wpf [step] [--snapshot image.png]</c>. Steps: display / columns / sortfilter / edit / binding.
/// --snapshot takes an image for the documentation: it shows the window off-screen, saves it as PNG and exits.
/// <c>--features docs/site [name prefix]</c> runs all feature guide examples (<see cref="DocExample"/>),
/// saves the images to images/features/name.png and the text output to features/output/name.txt, and exits.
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

    private void OnStartup(object sender, StartupEventArgs e)
    {
        var features = Array.IndexOf(e.Args, "--features");
        if (features >= 0 && features + 1 < e.Args.Length)
        {
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            RunFeatures(e.Args[features + 1], features + 2 < e.Args.Length ? e.Args[features + 2] : "");
            Shutdown();
            return;
        }

        var step = e.Args.FirstOrDefault(a => !a.StartsWith("--", StringComparison.Ordinal) && Steps.ContainsKey(a)) ?? "display";
        var window = Steps[step]();
        var snapshot = Array.IndexOf(e.Args, "--snapshot") is var i && i >= 0 && i + 1 < e.Args.Length ? e.Args[i + 1] : null;
        if (snapshot is null)
        {
            window.Show();
            return;
        }

        // Show off-screen without taking focus (so it does not disturb someone using the PC)
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = -32000;
        window.Top = -32000;
        window.ShowActivated = false;
        window.ShowInTaskbar = false;
        window.Show();
        Prepare(step, window);
        Flush();
        Save((FrameworkElement)window.Content, snapshot);
        Shutdown();
    }

    private static void RunFeatures(string site, string prefix)
    {
        foreach (var example in DocExample.All().Where(x => x.Name.StartsWith(prefix, StringComparison.Ordinal)))
        {
            var grid = new GridControl();
            var window = new Window
            {
                Width = example.Width,
                Height = example.Height,
                SizeToContent = SizeToContent.Manual,
                WindowStyle = WindowStyle.None,
                ResizeMode = ResizeMode.NoResize,
                WindowStartupLocation = WindowStartupLocation.Manual,
                Left = -32000,
                Top = -32000,
                ShowActivated = false,
                ShowInTaskbar = false,
                Content = grid,
            };
            window.Show();
            var table = grid.Load(example.CreateOptions());
            example.AfterLoad(table);
            Flush();
            example.Prepare(table);
            Flush();
            if (example.HasImage) Save(grid, Path.Combine(site, "images", "features", example.Name + ".png"));
            if (example.Output(table) is { } text)
            {
                var path = Path.Combine(site, "features", "output", example.Name + ".txt");
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                File.WriteAllText(path, text.Replace("\r\n", "\n"));
            }

            window.Close();
            Console.WriteLine(example.Name);
        }
    }

    /// <summary>Sets up the state after user actions, for the images (not tutorial code).</summary>
    private static void Prepare(string step, Window window)
    {
        var grid = FindGrid(window);
        var table = grid.Table!;
        switch (step)
        {
            case "sortfilter":
                table.Filter.SetHeaderFilterValue(table.GetColumn("Category")!, "Fruit");
                break;
            case "edit":
                Flush();
                table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("Price")!);
                break;
            case "binding":
                window.GetType().GetMethod("OnAdd", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                    .Invoke(window, new object?[] { null, null });
                Flush();
                var display = table.GetRows(RowRange.Display);
                var added = display[display.Count - 1];
                grid.ScrollToRow(added);
                table.Edit.BeginEdit(added.GetCell("Price")!);
                table.Edit.Commit("150");
                break;
        }
    }

    private static GridControl FindGrid(DependencyObject parent)
    {
        if (parent is GridControl g) return g;
        foreach (var child in LogicalTreeHelper.GetChildren(parent).OfType<DependencyObject>())
        {
            if (FindGrid(child) is { } found) return found;
        }

        return null!;
    }

    private static void Flush()
    {
        for (var i = 0; i < 3; i++) Current.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
    }

    private static void Save(FrameworkElement element, string path)
    {
        var dpi = VisualTreeHelper.GetDpi(element);
        var bitmap = new RenderTargetBitmap(
            (int)Math.Ceiling(element.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(element.ActualHeight * dpi.DpiScaleY),
            dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
        var background = new DrawingVisual();
        using (var dc = background.RenderOpen())
        {
            dc.DrawRectangle(SystemColors.WindowBrush, null, new Rect(0, 0, element.ActualWidth, element.ActualHeight));
        }

        bitmap.Render(background);
        bitmap.Render(element);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        using var stream = File.Create(path);
        encoder.Save(stream);
    }
}
