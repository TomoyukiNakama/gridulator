using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Gridulator.Avalonia;

namespace Gridulator.Docs.Avalonia.Features;

/// <summary>機能ガイド「データ連動」の Avalonia の例（コードだけで作ったウィンドウ）。</summary>
public class BindingFeatureWindow : Window
{
    private readonly GridControl _grid = new();
    private readonly ObservableCollection<Product> _products = ProductCatalog.Create();

    public BindingFeatureWindow()
    {
        Content = _grid;

        // <code>
        // XAML の {Binding} の代わりに、コードで ItemsSource に入れてもよい
        _grid.ItemsSource = _products;
        // </code>
    }

    // <thread>
    public async void OnLoadInBackground(object? sender, RoutedEventArgs e)
    {
        // 時間のかかる読み込みは別スレッドで行う
        var loaded = await Task.Run(() => ProductCatalog.Create().ToList());

        // コレクションへの追加は UI スレッドで行う。
        // await の後は UI スレッドに戻っているので、そのまま Add してよい
        foreach (var product in loaded) _products.Add(product);
    }

    public void AddFromWorkerThread(Product product)
    {
        // 別スレッドのコードから足すときは、Dispatcher.UIThread で UI スレッドに渡す
        Dispatcher.UIThread.Post(() => _products.Add(product));
    }
    // </thread>
}
