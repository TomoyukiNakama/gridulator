using Avalonia.Controls;
using Gridulator.Data;

namespace Gridulator.Docs.Avalonia.Tutorial;

public partial class ColumnsWindow : Window
{
    public ColumnsWindow()
    {
        InitializeComponent();

        // <columns>
        Grid.Load(new TableOptions
        {
            Layout = LayoutMode.FitColumns,
            Columns =
            {
                new ColumnDefinition("コード", "Code") { Width = 80 },
                new ColumnDefinition("商品名", "Name") { Width = 160 },
                new ColumnDefinition("分類", "Category"),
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
        // </columns>

        DataContext = new ProductsViewModel();
    }
}
