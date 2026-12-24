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
        Text = "商品一覧";
        ClientSize = new Size(900, 480);

        // <layout>
        var inStockOnly = new Button { Text = "在庫ありだけ表示", AutoSize = true };
        var clearFilter = new Button { Text = "絞り込みを解除", AutoSize = true };
        inStockOnly.Click += OnInStockOnly;
        clearFilter.Click += OnClearFilter;
        var buttons = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        buttons.Controls.AddRange(new Control[] { inStockOnly, clearFilter });

        // Dock = Fill のコントロールを先に足す
        Controls.Add(_grid);
        Controls.Add(buttons);
        // </layout>

        _grid.Load(new TableOptions
        {
            Layout = LayoutMode.FitColumns,

            // <initialsort>
            // 最初は分類の昇順、同じ分類の中は価格の高い順に並べる。
            // 後に書いたものほど優先されるので、分類を最後に書く
            InitialSort = new List<SortSpec>
            {
                new("Price", SortDirection.Desc),
                new("Category", SortDirection.Asc),
            },
            // </initialsort>
            Columns =
            {
                new ColumnDefinition("コード", "Code") { Width = 80 },
                // <headerfilter>
                new ColumnDefinition("商品名", "Name") { Width = 160, HeaderFilter = "input" },
                new ColumnDefinition("分類", "Category") { HeaderFilter = "list" },
                // </headerfilter>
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
        _grid.DataSource = new BindingList<Product>(ProductCatalog.Create().ToList());
    }

    // <filter>
    private void OnInStockOnly(object? sender, EventArgs e) =>
        _grid.Table!.Filter.SetFilter("Stock", ">", 0);

    private void OnClearFilter(object? sender, EventArgs e) =>
        _grid.Table!.Filter.ClearFilter();
    // </filter>
}
