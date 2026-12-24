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
                new ColumnDefinition("Code", "Code") { Width = 80 },
                new ColumnDefinition("Name", "Name") { Width = 160 },
                new ColumnDefinition("Category", "Category"),
                new ColumnDefinition("Price", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    Formatter = "money",
                    FormatterParams = new ParamBag().With("symbol", "$").With("precision", 0),
                },
                new ColumnDefinition("Stock", "Stock") { HozAlign = HorizontalAlign.Right },
                new ColumnDefinition("Discontinued", "Discontinued")
                {
                    HozAlign = HorizontalAlign.Center,
                    Formatter = "tickCross",
                    FormatterParams = new ParamBag().With("crossElement", false),
                },
                new ColumnDefinition("Release date", "ReleaseDate")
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
