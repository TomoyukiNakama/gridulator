using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Gridulator.Data;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Tutorial;

public class ColumnsForm : Form
{
    public ColumnsForm()
    {
        Text = "Products";
        ClientSize = new Size(900, 450);
        var grid = new GridControl { Dock = DockStyle.Fill };
        Controls.Add(grid);

        // <columns>
        grid.Load(new TableOptions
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
        grid.DataSource = new BindingList<Product>(ProductCatalog.Create().ToList());
        // </columns>
    }
}
