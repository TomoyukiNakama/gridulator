using System.Collections.ObjectModel;
using System.Data;
using System.Windows;
using Gridulator.Wpf;

namespace Gridulator.Docs.Wpf.Features;

/// <summary>機能ガイド「データ連動」の WPF の例（コードだけで作ったウィンドウ）。</summary>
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

    public void ShowDataTable()
    {
        // <datatable>
        var table = new DataTable();
        table.Columns.Add("Code", typeof(string));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Price", typeof(decimal));
        table.Rows.Add("P-001", "りんご", 360m);
        table.Rows.Add("P-002", "みかん", DBNull.Value);

        // WPF の ItemsSource には DataTable ではなく DataView（DefaultView）を渡す
        _grid.ItemsSource = table.DefaultView;
        // </datatable>
    }

    // <thread>
    public async void OnLoadInBackground(object sender, RoutedEventArgs e)
    {
        // 時間のかかる読み込みは別スレッドで行う
        var loaded = await Task.Run(() => ProductCatalog.Create().ToList());

        // コレクションへの追加は UI スレッドで行う。
        // await の後は UI スレッドに戻っているので、そのまま Add してよい
        foreach (var product in loaded) _products.Add(product);
    }

    public void AddFromWorkerThread(Product product)
    {
        // 別スレッドのコードから足すときは、Dispatcher で UI スレッドに渡す
        Dispatcher.Invoke(() => _products.Add(product));
    }
    // </thread>
}
