namespace Gridulator.Docs.Features;

/// <summary>行の移動: つまみの列をドラッグして行を並べ替える。</summary>
public sealed class MoveRowsHandle : DocExample
{
    public override string Name => "move-rows";

    public override int Height => 230;

    public override TableOptions CreateOptions()
    {
        // <handle>
        var columns = ProductColumns();

        // 行をつかむ列（つまみ）。"handle" の書式で ≡ の印を描く
        columns.Insert(0, new ColumnDefinition
        {
            RowHandle = true,
            Formatter = "handle",
            HeaderSort = false,
            Resizable = false,
            Width = 30,
        });

        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = columns,
            MovableRows = true, // 行をドラッグして動かせるようにする
            History = true,     // 動かした行を「元に戻す」で戻せるようにする
        };
        // </handle>
        return options;
    }

    public override void AfterLoad(GridTable table)
    {
        // <moved>
        // 行を動かし終えたとき
        table.RowMoved += (sender, e) =>
        {
            var product = (Product)e.Row.Data;
            Console.WriteLine($"{product.Name} を {e.Row.Position} 行目に動かしました");
        };
        // </moved>
    }

    // コードから行を動かす（出力の例）
    public override string? Output(GridTable table)
    {
        // <code>
        var rows = table.GetRows(RowRange.Display);

        // 1 行目を 3 行目の下に動かす（before: true なら上）
        table.MoveRow(rows[0], rows[2]);
        // </code>
        return string.Join(Environment.NewLine, table.GetRows(RowRange.Display).Take(4).Select(r => ((Product)r.Data).Name));
    }
}
