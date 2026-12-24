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
                new ColumnDefinition("Code", "Code") { Width = 80 },
                new ColumnDefinition("Name", "Name") { Width = 160, Editor = "input" },
                new ColumnDefinition("Category", "Category"),
                new ColumnDefinition("Price", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    Formatter = "money",
                    FormatterParams = new ParamBag().With("symbol", "$").With("precision", 0),
                    Editor = "number",
                },
                new ColumnDefinition("Stock", "Stock") { HozAlign = HorizontalAlign.Right, Editor = "number" },
            },
        });

        // <writeback>
        // A value edited in the grid is stored directly in the Product in the collection
        table.CellEdited += (_, e) =>
        {
            var product = (Product)e.Cell.Row.Data;
            Status.Text = $"In the collection: {product.Name}, price ${product.Price:#,0}, stock {product.Stock}";
        };
        // </writeback>

        DataContext = _viewModel;
    }

    // <changes>
    private void OnAdd(object? sender, RoutedEventArgs e)
    {
        // Adding to the collection adds a row to the grid
        _viewModel.Products.Add(new Product
        {
            Code = $"P-{_viewModel.Products.Count + 1:000}",
            Name = "New product",
            Category = "Fruit",
            Price = 100,
            ReleaseDate = DateTime.Today,
        });
    }

    private void OnDeleteSelected(object? sender, RoutedEventArgs e)
    {
        // Removing from the collection removes the row from the grid
        foreach (var row in Grid.Table!.Selection.SelectedRows.ToList())
        {
            _viewModel.Products.Remove((Product)row.Data);
        }
    }

    private void OnRaisePrices(object? sender, RoutedEventArgs e)
    {
        // Changing an item's property redraws that cell
        foreach (var product in _viewModel.Products)
        {
            product.Price = Math.Round(product.Price * 1.1m);
        }
    }

    private async void OnRestockInBackground(object? sender, RoutedEventArgs e)
    {
        // Property changes may come from any thread (add and remove items on the UI thread)
        await Task.Run(() =>
        {
            foreach (var product in _viewModel.Products) product.Stock++;
        });
    }
    // </changes>
}
