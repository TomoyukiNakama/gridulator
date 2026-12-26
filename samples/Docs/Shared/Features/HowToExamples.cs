using System.Globalization;
using System.IO;
using Gridulator.Data;
using Gridulator.Rendering;

namespace Gridulator.Docs.Features;

/// <summary>逆引き（「〇〇したい」）のページのコード。画像は撮らない。</summary>
public static class HowToExamples
{
    public static List<Product> SelectedProducts(GridTable table)
    {
        // <selected>
        // 選んだ行のデータ（Load や ItemsSource に渡した Product）を取り出す
        var products = table.Selection.SelectedRows
            .Select(row => (Product)row.GetData())
            .ToList();
        // </selected>
        return products;
    }

    public static void DeleteSelected(GridTable table)
    {
        // <delete-selected>
        // 消すと SelectedRows が変わるので、先に ToList() で写しておく
        foreach (var row in table.Selection.SelectedRows.ToList())
        {
            row.Delete();
        }
        // </delete-selected>
    }

    public static ColumnDefinition Yen() =>
        // <yen>
        new ColumnDefinition("価格", "Price")
        {
            HozAlign = HorizontalAlign.Right,
            Formatter = "money",
            FormatterParams = new ParamBag()
                .With("symbol", "¥")   // 記号
                .With("precision", 0), // 小数のけた数
        };
        // </yen>

    public static ColumnDefinition RedWhenEmpty() =>
        // <color>
        new ColumnDefinition("在庫", "Stock")
        {
            HozAlign = HorizontalAlign.Right,

            // 在庫が 0 のときは赤い太字にする
            FormatterFunction = (cell, parameters) =>
            {
                var stock = (int)cell.Value!;
                return new TextContent(stock.ToString(CultureInfo.CurrentCulture))
                {
                    Foreground = stock == 0 ? GridColor.FromRgb(200, 0, 0) : null,
                    Bold = stock == 0,
                };
            },
        };
        // </color>

    public static List<ColumnDefinition> EditableColumns() =>
        // <editable>
        new List<ColumnDefinition>
        {
            // Editor を書かない列は編集できない
            new ColumnDefinition("コード", "Code"),

            // 販売をやめた商品の行は、価格を変えられないようにする
            new ColumnDefinition("価格", "Price")
            {
                Editor = "number",
                EditableFunction = cell => !((Product)cell.Row.GetData()).Discontinued,
            },
        };
        // </editable>

    public static ColumnDefinition PositiveInteger() =>
        // <validate>
        new ColumnDefinition("在庫", "Stock")
        {
            Editor = "number",

            // 0 以上の整数だけを受け付ける。合わない値は確定できない
            Validators = new List<string> { "required", "integer", "min:0" },
        };
        // </validate>

    public static void ShowCount(GridTable table, Action<string> show)
    {
        // <count>
        // 絞り込むたびに、残った行の数を出す
        table.DataFiltered += (_, e) => show($"{e.Rows.Count} 件 / 全 {table.GetDataCount()} 件");
        // </count>
    }

    public static void HiddenColumn(GridTable table)
    {
        // <hidden>
        // 列の定義に Visible = false を書くと、最初は隠れている
        // new ColumnDefinition("在庫", "Stock") { Visible = false }

        // 後から出す（隠すときは Hide()）
        table.GetColumn("Stock")!.Show();
        // </hidden>
    }

    public static void OpenDetails(GridTable table, Action<Product> open)
    {
        // <double-click>
        // セルをダブルクリックしたら、その行の商品の詳細画面を開く
        table.CellDoubleClick += (_, e) => open((Product)e.Cell.Row.GetData());
        // </double-click>
    }

    public static ColumnDefinition Total() =>
        // <total>
        // 一番下に、在庫の合計を出す
        new ColumnDefinition("在庫", "Stock") { BottomCalc = "sum" };
        // </total>

    public static void SaveAndRestore(GridTable table, string path)
    {
        // <persist>
        // 閉じるときに、列の並び・幅・並べ替えなどを文字にして保存する
        File.WriteAllText(path, table.Persistence.Save());

        // 次に開いたとき（Load の後）に戻す
        if (File.Exists(path)) table.Persistence.Restore(File.ReadAllText(path));
        // </persist>
    }
}
