using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Gridulator.Data;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Tutorial;

public class SortFilterForm : Form
{
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };

    public SortFilterForm()
    {
        Text = "Products";
        ClientSize = new Size(900, 480);

        // <layout>
        var inStockOnly = new Button { Text = "In stock only", AutoSize = true };
        var clearFilter = new Button { Text = "Clear filter", AutoSize = true };
        inStockOnly.Click += OnInStockOnly;
        clearFilter.Click += OnClearFilter;
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        buttons.Controls.AddRange(new Control[] { inStockOnly, clearFilter });

        // Add the Dock = Fill control first
        Controls.Add(_grid);
        Controls.Add(buttons);
        // </layout>

        _grid.Load(new TableOptions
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
        _grid.DataSource = new BindingList<Product>(ProductCatalog.Create().ToList());
    }

    // <filter>
    private void OnInStockOnly(object? sender, EventArgs e) =>
        _grid.Table!.Filter.SetFilter("Stock", ">", 0);

    private void OnClearFilter(object? sender, EventArgs e) =>
        _grid.Table!.Filter.ClearFilter();
    // </filter>
}
