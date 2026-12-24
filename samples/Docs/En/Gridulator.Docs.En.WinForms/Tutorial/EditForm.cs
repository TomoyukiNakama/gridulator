using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Gridulator.Data;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Tutorial;

public class EditForm : Form
{
    public EditForm()
    {
        Text = "Products";
        ClientSize = new Size(900, 480);

        // <layout>
        var grid = new GridControl { Dock = DockStyle.Fill };
        var status = new Label { Dock = DockStyle.Bottom, AutoSize = false, Height = 24, Text = "Click a cell to edit it" };
        Controls.Add(grid);
        Controls.Add(status);
        // </layout>

        var table = grid.Load(new TableOptions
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
            status.Text = $"{e.Cell.Column.Title}: {e.OldValue} → {e.NewValue}";
        table.ValidationFailed += (_, e) =>
            status.Text = $"{e.Cell.Column.Title} cannot be \"{e.Value}\"";
        // </events>

        grid.DataSource = new BindingList<Product>(ProductCatalog.Create().ToList());
    }
}
