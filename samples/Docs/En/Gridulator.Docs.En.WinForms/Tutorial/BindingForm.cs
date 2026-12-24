using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Gridulator.Data;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Tutorial;

public class BindingForm : Form
{
    private readonly BindingList<Product> _products = new(ProductCatalog.Create().ToList());
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly Label _status = new() { Dock = DockStyle.Bottom, AutoSize = false, Height = 24 };

    public BindingForm()
    {
        Text = "Products";
        ClientSize = new Size(900, 480);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        buttons.Controls.AddRange(new Control[]
        {
            NewButton("Add product", OnAdd),
            NewButton("Delete selected", OnDeleteSelected),
            NewButton("Raise all prices by 10%", OnRaisePrices),
            NewButton("Add 1 to stock on another thread", OnRestockInBackground),
        });
        Controls.Add(_grid);
        Controls.Add(buttons);
        Controls.Add(_status);

        var table = _grid.Load(new TableOptions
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
        // A value edited in the grid is stored directly in the Product in the list
        table.CellEdited += (_, e) =>
        {
            var product = (Product)e.Cell.Row.Data;
            _status.Text = $"In the list: {product.Name}, price ${product.Price:#,0}, stock {product.Stock}";
        };
        // </writeback>

        _grid.DataSource = _products;
    }

    private static Button NewButton(string text, EventHandler click)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += click;
        return button;
    }

    // <changes>
    private void OnAdd(object? sender, EventArgs e)
    {
        // Adding to the list adds a row to the grid
        _products.Add(new Product
        {
            Code = $"P-{_products.Count + 1:000}",
            Name = "New product",
            Category = "Fruit",
            Price = 100,
            ReleaseDate = DateTime.Today,
        });
    }

    private void OnDeleteSelected(object? sender, EventArgs e)
    {
        // Removing from the list removes the row from the grid
        foreach (var row in _grid.Table!.Selection.SelectedRows.ToList())
        {
            _products.Remove((Product)row.Data);
        }
    }

    private void OnRaisePrices(object? sender, EventArgs e)
    {
        // Changing an item's property redraws that cell
        foreach (var product in _products)
        {
            product.Price = Math.Round(product.Price * 1.1m);
        }
    }

    private async void OnRestockInBackground(object? sender, EventArgs e)
    {
        // Property changes may come from any thread (add and remove items on the UI thread)
        await Task.Run(() =>
        {
            foreach (var product in _products) product.Stock++;
        });
    }
    // </changes>
}
