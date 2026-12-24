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
            // Sort by category (ascending) first, and by price (highest first) within each category.
            // Later entries take priority, so the category comes last
            InitialSort = new List<SortSpec>
            {
                new("Price", SortDirection.Desc),
                new("Category", SortDirection.Asc),
            },
            // </initialsort>
            Columns =
            {
                new ColumnDefinition("Code", "Code") { Width = 80 },
                // <headerfilter>
                new ColumnDefinition("Name", "Name") { Width = 160, HeaderFilter = "input" },
                new ColumnDefinition("Category", "Category") { HeaderFilter = "list" },
                // </headerfilter>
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

        DataContext = new ProductsViewModel();
    }

    // <filter>
    private void OnInStockOnly(object? sender, RoutedEventArgs e) =>
        Grid.Table!.Filter.SetFilter("Stock", ">", 0);

    private void OnClearFilter(object? sender, RoutedEventArgs e) =>
        Grid.Table!.Filter.ClearFilter();
    // </filter>
}
