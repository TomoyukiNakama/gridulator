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
        Text = "商品一覧";
        ClientSize = new Size(900, 450);
        var grid = new GridControl { Dock = DockStyle.Fill };
        Controls.Add(grid);

        // <columns>
        grid.Load(new TableOptions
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
        grid.DataSource = new BindingList<Product>(ProductCatalog.Create().ToList());
        // </columns>
    }
}
