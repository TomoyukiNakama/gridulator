using Avalonia.Controls;
using Avalonia.Interactivity;
using Gridulator.Data;

namespace Gridulator.Docs.Avalonia.Tutorial;

public partial class BindingWindow : Window
{
    private readonly ProductsViewModel _viewModel = new();

    public BindingWindow()
    {
        InitializeComponent();

        var table = Grid.Load(new TableOptions
        {
            Layout = LayoutMode.FitColumns,
            SelectableRows = true,
            Columns =
            {
                new ColumnDefinition("コード", "Code") { Width = 80 },
                new ColumnDefinition("商品名", "Name") { Width = 160, Editor = "input" },
                new ColumnDefinition("分類", "Category"),
                new ColumnDefinition("価格", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    Formatter = "money",
                    FormatterParams = new ParamBag().With("symbol", "¥").With("precision", 0),
                    Editor = "number",
                },
                new ColumnDefinition("在庫", "Stock") { HozAlign = HorizontalAlign.Right, Editor = "number" },
            },
        });

        // <writeback>
        // グリッドで編集した値は、コレクションの Product にそのまま入っている
        table.CellEdited += (_, e) =>
        {
            var product = (Product)e.Cell.Row.Data;
            Status.Text = $"コレクションの値: {product.Name} の価格 {product.Price:#,0} 円、在庫 {product.Stock}";
        };
        // </writeback>

        DataContext = _viewModel;
    }

    // <changes>
    private void OnAdd(object? sender, RoutedEventArgs e)
    {
        // コレクションに足すと、グリッドに行が増える
        _viewModel.Products.Add(new Product
        {
            Code = $"P-{_viewModel.Products.Count + 1:000}",
            Name = "新しい商品",
            Category = "果物",
            Price = 100,
            ReleaseDate = DateTime.Today,
        });
    }

    private void OnDeleteSelected(object? sender, RoutedEventArgs e)
    {
        // コレクションから消すと、グリッドの行も消える
        foreach (var row in Grid.Table!.Selection.SelectedRows.ToList())
        {
            _viewModel.Products.Remove((Product)row.Data);
        }
    }

    private void OnRaisePrices(object? sender, RoutedEventArgs e)
    {
        // 項目のプロパティを変えると、そのセルが描き直される
        foreach (var product in _viewModel.Products)
        {
            product.Price = Math.Round(product.Price * 1.1m);
        }
    }

    private async void OnRestockInBackground(object? sender, RoutedEventArgs e)
    {
        // プロパティの変更は別スレッドからでもよい（追加・削除は UI スレッドで行う）
        await Task.Run(() =>
        {
            foreach (var product in _viewModel.Products) product.Stock++;
        });
    }
    // </changes>
}
