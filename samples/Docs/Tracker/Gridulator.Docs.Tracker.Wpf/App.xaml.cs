using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Gridulator.Docs.Tracker.Wpf;

/// <summary>
/// 起動: <c>Gridulator.Docs.Tracker.Wpf [--snapshot 画像.png 場面]</c>。
/// --snapshot は文書の画像を撮るためのもので、一時ファイルのデータベースを使い、画面の外で撮って終了する。
/// 場面の名前は <see cref="Scenes"/> を参照。
/// </summary>
public partial class App : Application
{
    private void OnStartup(object sender, StartupEventArgs e)
    {
        var i = Array.IndexOf(e.Args, "--snapshot");
        if (i < 0 || i + 2 >= e.Args.Length)
        {
            // <start>
            // データベースのファイルは、実行ファイルと同じフォルダーに置く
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
