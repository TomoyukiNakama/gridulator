namespace Gridulator.Docs.Features;

/// <summary>ツールチップ: セルと見出しのツールチップ。</summary>
public sealed class TooltipsBasic : DocExample
{
    public override string Name => "tooltips-basic";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("コード", "Code") { Width = 80 },

                // セルに表示している文字を、そのままツールチップに出す（幅が狭くて切れた文字を読める）
                new ColumnDefinition("商品名", "Name")
                {
                    Width = 60,
                    Tooltip = ColumnDefinition.ValueTooltip,
                },

                // セルごとに文字を作る。null を返したセルには出さない
                new ColumnDefinition("在庫", "Stock")
                {
                    HozAlign = HorizontalAlign.Right,
                    Tooltip = cell => (int)cell.Value! == 0 ? "入荷待ちです" : null,
                },

                // 見出しのツールチップ
                new ColumnDefinition("価格", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    HeaderTooltip = "税込みの価格（円）",
                },
            },
        };
        // </basic>
        return options;
    }

    public override string? Output(GridTable table)
    {
        // 各セルのツールチップの文字（ColumnDefinition.Tooltip の結果）
        var lines = new List<string>();
        foreach (var row in table.GetRows(RowRange.Display).Take(5))
        {
            lines.Add(string.Join(" | ", table.GetColumns().Select(c =>
                $"{c.Title}: {(c.Definition.Tooltip is { } f ? f(row.GetCell(c)) ?? "（なし）" : "（なし）")}")));
        }

        return string.Join("\n", lines) + "\n";
    }
}
