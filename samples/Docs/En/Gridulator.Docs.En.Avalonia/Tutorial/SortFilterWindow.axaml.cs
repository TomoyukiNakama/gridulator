using Avalonia.Controls;
using Avalonia.Interactivity;
using Gridulator.Data;

namespace Gridulator.Docs.Avalonia.Tutorial;

public partial class SortFilterWindow : Window
{
    public SortFilterWindow()
    {
        InitializeComponent();

        Grid.Load(new TableOptions
        {
            Layout = LayoutMode.FitColumns,

            // <initialsort>
            // 最初は分類の昇順、同じ分類の中は価格の高い順に並べる。
            // 後に書いたものほど優先されるので、分類を最後に書く
            InitialSort = new List<SortSpec>
            {
                new("Price", SortDirection.Desc),
                new("Category", SortDirection.Asc),
            },
            // </initialsort>
            Columns =
            {
                new ColumnDefinition("コード", "Code") { Width = 80 },
                // <headerfilter>
                new ColumnDefinition("商品名", "Name") { Width = 160, HeaderFilter = "input" },
                new ColumnDefinition("分類", "Category") { HeaderFilter = "list" },
                // </headerfilter>
                new ColumnDefinition("価格", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    Formatter = "money",
                    FormatterParams = new ParamBag().With("symbol", "¥").With("precision", 0),
                },
                new ColumnDefinition("在庫", "Stock") { HozAlign = HorizontalAlign.Right },
                new ColumnDefinition("販売終了", "Discontinued")
                {
                    HozAlign = HorizontalAlign.Center,
                    Formatter = "tickCross",
                    FormatterParams = new ParamBag().With("crossElement", false),
                },
                new ColumnDefinition("発売日", "ReleaseDate")
                {
                    Formatter = "datetime",
                    FormatterParams = new ParamBag().With("outputFormat", "yyyy/MM/dd"),
                },
            },
        });

        DataContext = new ProductsViewModel();
    }

    // <filter>
    private void OnInStockOnly(object? sender, RoutedEventArgs e) =>
        Grid.Table!.Filter.SetFilter("Stock", ">", 0);

    private void OnClearFilter(object? sender, RoutedEventArgs e) =>
        Grid.Table!.Filter.ClearFilter();
    // </filter>
}
