using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace Gridulator.Docs.Tracker.Avalonia;

/// <summary>
/// 起動: <c>Gridulator.Docs.Tracker.Avalonia [--snapshot 画像.png 場面]</c>。
/// --snapshot は文書の画像を撮るためのもので、一時ファイルのデータベースを使い、画面の外で撮って終了する。
/// </summary>
public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var args = desktop.Args ?? Array.Empty<string>();
            var i = Array.IndexOf(args, "--snapshot");
            if (i >= 0 && i + 2 < args.Length)
            {
                desktop.MainWindow = CreateSnapshotWindow(desktop, args[i + 1], args[i + 2]);
            }
            else
            {
                // <start>
                // データベースのファイルは、実行ファイルと同じフォルダーに置く
                desktop.MainWindow = new MainWindow(Path.Combine(AppContext.BaseDirectory, "tracker.db"));
                // </start>
            }
        }

        base.OnFrameworkInitializationCompleted();
    }

    private static MainWindow CreateSnapshotWindow(IClassicDesktopStyleApplicationLifetime desktop, string path, string scene)
    {
        var window = new MainWindow(Scenes.CreateTemporaryDatabase())
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Position = new PixelPoint(-32000, -32000),
            ShowActivated = false,
            ShowInTaskbar = false,
        };
        window.Opened += (_, _) => Dispatcher.UIThread.Post(() =>
        {
            Scenes.Prepare(scene, window.Tasks.Table!, () =>
            {
                window.GroupBox.IsChecked = true;
                window.GroupBox.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            });
            Dispatcher.UIThread.Post(() =>
            {
                Save((Control)window.Content!, path);
                desktop.Shutdown();
            }, DispatcherPriority.Background);
        }, DispatcherPriority.Background);
        return window;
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
