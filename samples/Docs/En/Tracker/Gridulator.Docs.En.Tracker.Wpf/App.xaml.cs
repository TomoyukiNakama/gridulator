using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Gridulator.Docs.Tracker.Wpf;

/// <summary>
/// Start: <c>Gridulator.Docs.En.Tracker.Wpf [--snapshot image.png scene]</c>.
/// --snapshot is for the images in the documentation. It uses a temporary database, takes the image off-screen and exits.
/// See <see cref="Scenes"/> for the scene names.
/// </summary>
public partial class App : Application
{
    private void OnStartup(object sender, StartupEventArgs e)
    {
        var i = Array.IndexOf(e.Args, "--snapshot");
        if (i < 0 || i + 2 >= e.Args.Length)
        {
            // <start>
            // The database file is in the same folder as the app
            new MainWindow(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tracker.db")).Show();
            // </start>
            return;
        }

        var window = new MainWindow(Scenes.CreateTemporaryDatabase())
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = -32000,
            Top = -32000,
            ShowActivated = false,
            ShowInTaskbar = false,
        };
        window.Show();
        Flush();
        Scenes.Prepare(e.Args[i + 2], window.Tasks.Table!, () => Click(window.GroupBox));
        Flush();
        Save((FrameworkElement)window.Content, e.Args[i + 1]);
        Shutdown();
    }

    private static void Click(System.Windows.Controls.CheckBox box)
    {
        box.IsChecked = true;
        box.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
    }

    private static void Flush()
    {
        for (var n = 0; n < 3; n++) Current.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));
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
