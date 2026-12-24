using Gridulator.Data;

namespace Gridulator.Docs.Features;

/// <summary>列の固定: 左右に固定する。</summary>
public sealed class FrozenBasic : DocExample
{
    public override string Name => "frozen-basic";

    public override TableOptions CreateOptions()
    {
        // <frozen>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // 先頭の固定した列は、左に固定される
                new ColumnDefinition("コード", "Code") { Frozen = true },
                new ColumnDefinition("商品名", "Name") { Width = 150 },
                new ColumnDefinition("分類", "Category") { Width = 100 },
                new ColumnDefinition("価格", "Price") { Width = 100, HozAlign = HorizontalAlign.Right },
                new ColumnDefinition("発売日", "ReleaseDate")
                {
                    Width = 120,
                    Formatter = "datetime",
                    FormatterParams = new ParamBag().With("outputFormat", "yyyy/MM/dd"),
                },

                // 末尾の固定した列は、右に固定される
                new ColumnDefinition("在庫", "Stock") { Frozen = true, HozAlign = HorizontalAlign.Right },
            },
        };
        // </frozen>
        return options;
    }

    public override string? Output(GridTable table) =>
        string.Join("\n", table.GetColumns().Select(c => $"{c.Title}: {c.Frozen}")) + "\n";
}
