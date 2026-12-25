namespace Gridulator.Docs.Features;

/// <summary>行の固定: 先頭の行を固定する。</summary>
public sealed class FrozenRowsBasic : DocExample
{
    public override string Name => "frozen-rows-basic";

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 先頭の 2 行を上に固定する
            FrozenRows = 2,
        };
        // </basic>
        return options;
    }
}

/// <summary>行の固定: 固定する行を関数で選ぶ。</summary>
public sealed class FrozenRowsByFunction : DocExample
{
    public override string Name => "frozen-rows-function";

    public override TableOptions CreateOptions()
    {
        // <function>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 在庫切れの商品を固定する
            FrozenRowsFunction = row => ((Product)row.Data).Stock == 0,
        };
        // </function>
        return options;
    }

    public override string? Output(GridTable table) =>
        string.Join("\n", table.FrozenRows.Rows.Select(r => $"{r.GetValue("Code")} {r.GetValue("Name")}")) + "\n";
}

/// <summary>行の固定: 固定する行をフィールドの値で選ぶ。</summary>
public sealed class FrozenRowsByValues : DocExample
{
    public override string Name => "frozen-rows-values";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <values>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // コードが P-007 か P-003 の行を固定する
            FrozenRowsField = "Code",
            FrozenRowsValues = new List<object?> { "P-007", "P-003" },
        };
        // </values>
        return options;
    }

    public override string? Output(GridTable table) =>
        string.Join("\n", table.FrozenRows.Rows.Select(r => $"{r.GetValue("Code")} {r.GetValue("Name")}")) + "\n";
}

/// <summary>行の固定: コードから固定・解除する。</summary>
public sealed class FrozenRowsFreeze : DocExample
{
    public override string Name => "frozen-rows-freeze";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns(), Index = "Code" };

    public override void AfterLoad(GridTable table)
    {
        // <freeze>
        var row = table.GetRow("P-004")!;

        // 行を固定する
        row.Freeze();
        Log($"Freeze の後: IsFrozen = {row.IsFrozen}, 固定した行 = {table.FrozenRows.Rows.Count}");

        // スクロールする行に戻す
        row.Unfreeze();
        Log($"Unfreeze の後: IsFrozen = {row.IsFrozen}, 固定した行 = {table.FrozenRows.Rows.Count}");
        // </freeze>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
