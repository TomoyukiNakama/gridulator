using Gridulator.Modules;

namespace Gridulator.Docs.Features;

/// <summary>セルの範囲選択: 範囲を選べるようにする。</summary>
public sealed class RangeBasic : DocExample
{
    public override string Name => "range-basic";

    public override int Height => 230;

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 同時に選べる範囲の数。int.MaxValue なら上限なし。0（既定）は使わない
            SelectableRange = int.MaxValue,
        };
        // </basic>
        return options;
    }

    // 画像のために、2 行目の商品名から 4 行目の価格までをドラッグし、Ctrl を押しながら 6〜7 行目の在庫をドラッグした状態を作る
    public override void Prepare(GridTable table)
    {
        var rows = table.GetRows(RowRange.Display);
        var columns = table.GetColumns();
        table.SelectRange.ResetRanges().SetBounds(rows[1].GetCell(columns[1]), rows[3].GetCell(columns[3]));
        table.SelectRange.AddRange(rows[5].GetCell(columns[4]), rows[6].GetCell(columns[4]));
    }
}

/// <summary>セルの範囲選択: コードから範囲を作り、値を読む。</summary>
public sealed class RangeApi : DocExample
{
    public override string Name => "range-api";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns(), SelectableRange = int.MaxValue };

    public override string? Output(GridTable table)
    {
        var log = new System.Text.StringBuilder();
        table.SelectRange.RangeChanged += (sender, e) => log.AppendLine($"RangeChanged: 行の位置 {e.Range.Top}〜{e.Range.Bottom}、列の位置 {e.Range.Left}〜{e.Range.Right}");

        // <api>
        var rows = table.GetRows(RowRange.Display);
        var name = table.GetColumn("Name")!;
        var price = table.GetColumn("Price")!;

        // 1 行目の商品名から 3 行目の価格までを選ぶ（今の範囲に足す）
        CellRange range = table.SelectRange.AddRange(rows[0].GetCell(name), rows[2].GetCell(price));

        // 範囲の値を、行ごとに「項目名 → 値」の辞書で読む
        foreach (var data in range.GetData())
        {
            log.AppendLine($"{data["Name"]}: {data["Category"]}, {data["Price"]} 円");
        }

        // 範囲の終わりを 4 行目に動かす
        range.SetEndBound(rows[3].GetCell(price));
        // </api>

        log.AppendLine($"範囲の数: {table.SelectRange.Ranges.Count}、セルの数: {range.GetCells().Count}");
        return log.ToString();
    }
}

/// <summary>セルの範囲選択: 貼り付けと消去。</summary>
public sealed class RangePaste : DocExample
{
    public override string Name => "range-paste";

    public override int Height => 200;

    public override TableOptions CreateOptions()
    {
        // <paste>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),
            SelectableRange = int.MaxValue,
            History = true,

            // Delete キーと Backspace キーで、アクティブな範囲の値を消す
            SelectableRangeClearCells = true,
            // 消したセルに入れる値（既定は null）
            SelectableRangeClearCellsValue = 0,
        };
        // </paste>
        return options;
    }

    // 画像のために、2〜5 行目の在庫を選んで「10」を貼った状態を作る
    public override void Prepare(GridTable table)
    {
        var rows = table.GetRows(RowRange.Display);
        var stock = table.GetColumn("Stock")!;
        table.SelectRange.ResetRanges().SetBounds(rows[1].GetCell(stock), rows[4].GetCell(stock));
        table.Clipboard.Paste("10");
    }

    public override string? Output(GridTable table)
    {
        var rows = table.GetRows(RowRange.Display);
        return string.Join("\n", rows.Take(6).Select(r => $"{r.GetValue("Name")}: 在庫 {r.GetValue("Stock")}")) + "\n";
    }
}
