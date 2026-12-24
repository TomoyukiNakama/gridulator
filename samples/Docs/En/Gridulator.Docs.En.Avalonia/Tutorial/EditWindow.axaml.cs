using Avalonia.Controls;
using Gridulator.Data;

namespace Gridulator.Docs.Avalonia.Tutorial;

public partial class EditWindow : Window
{
    public EditWindow()
    {
        InitializeComponent();

        var table = Grid.Load(new TableOptions
        {
            Layout = LayoutMode.FitColumns,
            Columns =
            {
                new ColumnDefinition("Code", "Code") { Width = 80 },
                // <editors>
                new ColumnDefinition("Name", "Name")
                {
                    Width = 160,
                    Editor = "input",
                    Validators = new List<string> { "required" },
                },
                new ColumnDefinition("Category", "Category")
                {
                    Editor = "list",
                    EditorParams = new ParamBag().With("values", new[] { "Fruit", "Vegetables", "Drinks", "Snacks" }),
                },
                new ColumnDefinition("Price", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    Formatter = "money",
                    FormatterParams = new ParamBag().With("symbol", "$").With("precision", 0),
                    Editor = "number",
                    Validators = new List<string> { "required", "min:0" },
                },
                new ColumnDefinition("Stock", "Stock")
                {
                    HozAlign = HorizontalAlign.Right,
                    Editor = "number",
                    Validators = new List<string> { "integer", "min:0" },
                },
                new ColumnDefinition("Discontinued", "Discontinued")
                {
                    HozAlign = HorizontalAlign.Center,
                    Formatter = "tickCross",
                    FormatterParams = new ParamBag().With("crossElement", false),
                    Editor = "tickCross",
                },
                // </editors>
                new ColumnDefinition("Release date", "ReleaseDate")
                {
                    Formatter = "datetime",
                    FormatterParams = new ParamBag().With("outputFormat", "yyyy/MM/dd"),
                },
            },
        });

        // <events>
        table.CellEdited += (_, e) =>
            Status.Text = $"{e.Cell.Column.Title}: {e.OldValue} → {e.NewValue}";
        table.ValidationFailed += (_, e) =>
            Status.Text = $"{e.Cell.Column.Title} cannot be \"{e.Value}\"";
        // </events>

        DataContext = new ProductsViewModel();
    }
}
