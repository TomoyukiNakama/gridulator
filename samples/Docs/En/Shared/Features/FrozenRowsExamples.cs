namespace Gridulator.Docs.Features;

/// <summary>Frozen rows: freeze the first rows.</summary>
public sealed class FrozenRowsBasic : DocExample
{
    public override string Name => "frozen-rows-basic";

    public override int Width => 480;

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // Freeze the first 2 rows at the top
            FrozenRows = 2,
        };
        // </basic>
        return options;
    }
}

/// <summary>Frozen rows: choose the rows to freeze with a function.</summary>
public sealed class FrozenRowsByFunction : DocExample
{
    public override string Name => "frozen-rows-function";

    public override int Width => 480;

    public override TableOptions CreateOptions()
    {
        // <function>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // Freeze the products that are out of stock
            FrozenRowsFunction = row => ((Product)row.Data).Stock == 0,
        };
        // </function>
        return options;
    }

    public override string? Output(GridTable table) =>
        string.Join("\n", table.FrozenRows.Rows.Select(r => $"{r.GetValue("Code")} {r.GetValue("Name")}")) + "\n";
}

/// <summary>Frozen rows: choose the rows to freeze by the values of a field.</summary>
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

            // Freeze the rows whose Code is P-007 or P-003
            FrozenRowsField = "Code",
            FrozenRowsValues = new List<object?> { "P-007", "P-003" },
        };
        // </values>
        return options;
    }

    public override string? Output(GridTable table) =>
        string.Join("\n", table.FrozenRows.Rows.Select(r => $"{r.GetValue("Code")} {r.GetValue("Name")}")) + "\n";
}

/// <summary>Frozen rows: freeze and unfreeze from code.</summary>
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

        // Freeze the row
        row.Freeze();
        Log($"After Freeze: IsFrozen = {row.IsFrozen}, frozen rows = {table.FrozenRows.Rows.Count}");

        // Return it to the scrolling rows
        row.Unfreeze();
        Log($"After Unfreeze: IsFrozen = {row.IsFrozen}, frozen rows = {table.FrozenRows.Rows.Count}");
        // </freeze>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
