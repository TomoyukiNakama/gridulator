namespace Gridulator.Docs.Features;

/// <summary>行の選択: 行をクリックで選べるようにする。</summary>
public sealed class SelectionBasic : DocExample
{
    public override string Name => "selection-basic";

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 行をクリックで選べるようにする
            SelectableRows = true,
        };
        // </basic>
        return options;
    }

    public override void Prepare(GridTable table)
    {
        // 画像のために、2 行目と 4 行目をクリックした状態にする
        var rows = table.GetRows(RowRange.Display);
        rows[1].Select();
        rows[3].Select();
    }
}

/// <summary>行の選択: チェックボックスの列。</summary>
public sealed class SelectionCheckbox : DocExample
{
    public override string Name => "selection-checkbox";

    public override int Width => 480;

    public override TableOptions CreateOptions()
    {
        // <checkbox>
        var columns = ProductColumns();

        // 先頭に、選択のチェックボックスを出す列を入れる
        columns.Insert(0, new ColumnDefinition
        {
            Formatter = "rowSelection",
            HozAlign = HorizontalAlign.Center,
            Width = 40,
        });

        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = columns,
            SelectableRows = true,
        };
        // </checkbox>
        return options;
    }

    public override void Prepare(GridTable table)
    {
        var rows = table.GetRows(RowRange.Display);
        rows[0].Select();
        rows[2].Select();
    }
}

/// <summary>行の選択: コードから選ぶ。RowSelectionChanged で結果を受け取る。</summary>
public sealed class SelectionCode : DocExample
{
    public override string Name => "selection-code";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() =>
        new() { Data = ProductCatalog.Create(), Columns = ProductColumns(), SelectableRows = true };

    public override void AfterLoad(GridTable table)
    {
        // <event>
        table.RowSelectionChanged += (_, e) =>
        {
            // e.Selected は今選んでいるすべての行、e.Added と e.Removed は今回の変化
            Log($"選択 {e.Selected.Count} 行（+{e.Added.Count} / -{e.Removed.Count}）");
        };
        // </event>

        // <code>
        var rows = table.GetRows();

        // 1 行ずつ選ぶ
        rows[0].Select();
        table.Selection.Select(rows[1]);

        // まとめて選ぶ（イベントは 1 回）
        table.Selection.SelectRows(new[] { rows[2], rows[3] });

        // 選んでいる行のデータを取り出す（選んだ順）
        foreach (Product product in table.Selection.GetSelectedData())
        {
            Log(product.Name);
        }

        // 1 行の選択を外す
        rows[1].Deselect();

        // すべての選択を外す
        table.Selection.DeselectAll();
        // </code>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>行の選択: 選べる数と選べる行を決める。</summary>
public sealed class SelectionOptions : DocExample
{
    public override string Name => "selection-options";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <options>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),
            SelectableRows = true,

            // 選べるのは 3 行まで。4 行目を選ぶと、最初に選んだ行が外れる
            SelectableRowsMax = 3,

            // 在庫のない商品は選べない
            SelectableRowsCheck = row => ((Product)row.Data).Stock > 0,
        };
        // </options>
        return options;
    }

    public override string? Output(GridTable table)
    {
        // 文書の説明の裏付け: 在庫 0 の行は選べず、4 行選ぶと最初の行が外れる
        var rows = table.GetRows();
        var log = new List<string>();
        foreach (var row in rows.Take(6))
        {
            row.Select();
        }

        var product = (Product)rows[4].Data;
        log.Add($"{product.Name}（在庫 {product.Stock}）を選べるか: {table.Selection.IsSelectable(rows[4])}");
        log.Add("選んでいる行: " + string.Join(", ", table.Selection.GetSelectedData().Cast<Product>().Select(p => p.Name)));
        return string.Join("\n", log) + "\n";
    }
}
