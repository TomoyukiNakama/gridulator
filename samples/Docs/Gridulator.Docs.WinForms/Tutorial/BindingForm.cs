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
        Text = "商品一覧";
        ClientSize = new Size(900, 480);

        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        buttons.Controls.AddRange(new Control[]
        {
            NewButton("商品を追加", OnAdd),
            NewButton("選んだ商品を削除", OnDeleteSelected),
            NewButton("全商品を 10% 値上げ", OnRaisePrices),
            NewButton("別スレッドで在庫を 1 つ増やす", OnRestockInBackground),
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
                new ColumnDefinition("コード", "Code") { Width = 80 },
                new ColumnDefinition("商品名", "Name") { Width = 160, Editor = "input" },
                new ColumnDefinition("分類", "Category"),
                new ColumnDefinition("価格", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    Formatter = "money",
                    FormatterParams = new ParamBag().With("symbol", "¥").With("precision", 0),
                    Editor = "number",
                },
                new ColumnDefinition("在庫", "Stock") { HozAlign = HorizontalAlign.Right, Editor = "number" },
            },
        });

        // <writeback>
        // グリッドで編集した値は、リストの Product にそのまま入っている
        table.CellEdited += (_, e) =>
        {
            var product = (Product)e.Cell.Row.Data;
            _status.Text = $"リストの値: {product.Name} の価格 {product.Price:#,0} 円、在庫 {product.Stock}";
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
        // リストに足すと、グリッドに行が増える
        _products.Add(new Product
        {
            Code = $"P-{_products.Count + 1:000}",
            Name = "新しい商品",
            Category = "果物",
            Price = 100,
            ReleaseDate = DateTime.Today,
        });
    }

    private void OnDeleteSelected(object? sender, EventArgs e)
    {
        // リストから消すと、グリッドの行も消える
        foreach (var row in _grid.Table!.Selection.SelectedRows.ToList())
        {
            _products.Remove((Product)row.Data);
        }
    }

    private void OnRaisePrices(object? sender, EventArgs e)
    {
        // 項目のプロパティを変えると、そのセルが描き直される
        foreach (var product in _products)
        {
            product.Price = Math.Round(product.Price * 1.1m);
        }
    }

    private async void OnRestockInBackground(object? sender, EventArgs e)
    {
        // プロパティの変更は別スレッドからでもよい（追加・削除は UI スレッドで行う）
        await Task.Run(() =>
        {
            foreach (var product in _products) product.Stock++;
        });
    }
    // </changes>
}
