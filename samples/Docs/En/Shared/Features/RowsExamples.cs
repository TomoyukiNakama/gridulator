using Gridulator.Data;

namespace Gridulator.Docs.Features;

/// <summary>Rows: add rows.</summary>
public sealed class RowsAdd : DocExample
{
    public override string Name => "rows-add";

    // The English column titles are wider, so the image is wider than the default 440 to show the Stock column.
    public override int Width => 480;

    public override int Height => 300;

    public override TableOptions CreateOptions()
    {
        // <options>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // The field that identifies a row. Used by GetRow and UpdateData (default "id")
            Index = "Code",
        };
        // </options>
        return options;
    }

    public override void AfterLoad(GridTable table)
    {
        // <add>
        // Add one row at the end (AddRowPos defaults to Bottom)
        table.AddRow(new Product { Code = "N-001", Name = "New product A", Category = "Fruit", Price = 100 });

        // Add one row at the start
        table.AddRow(new Product { Code = "N-002", Name = "New product B", Category = "Fruit", Price = 200 }, top: true);

        // Add right after the row with code P-002
        table.AddRow(new Product { Code = "N-003", Name = "New product C", Category = "Fruit", Price = 300 }, relativeTo: table.GetRow("P-002"));

        // Add several at the start. They keep the order you pass them in
        table.AddData(
            new[]
            {
                new Product { Code = "N-004", Name = "New product D", Category = "Vegetables", Price = 400 },
                new Product { Code = "N-005", Name = "New product E", Category = "Vegetables", Price = 500 },
            },
            top: true);
        // </add>
    }
}

/// <summary>Rows: change row values.</summary>
public sealed class RowsUpdate : DocExample
{
    public override string Name => "rows-update";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns(), Index = "Code" };

    public override void AfterLoad(GridTable table)
    {
        // <update>
        // Change the values of one row. The keys are field names
        var apple = table.GetRow("P-001")!;
        table.UpdateRow(apple, new Dictionary<string, object?> { ["Price"] = 400, ["Stock"] = 5 });

        // You can also change it from the Row (same as UpdateRow)
        table.GetRow("P-002")!.Update(new Dictionary<string, object?> { ["Price"] = "250" });

        // Change several rows at once. The Index field (here Code) decides which row
        var updated = table.UpdateData(new[]
        {
            new Dictionary<string, object?> { ["Code"] = "P-003", ["Stock"] = 0 },
            new Dictionary<string, object?> { ["Code"] = "X-999", ["Stock"] = 1 }, // No matching row, so it is ignored
        });
        // </update>

        Log($"Rows updated: {updated.Count}");
        foreach (var code in new[] { "P-001", "P-002", "P-003" })
        {
            var p = (Product)table.GetRow(code)!.Data;
            Log($"{p.Code} {p.Name}: price {p.Price}, stock {p.Stock}");
        }
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Rows: delete rows, replace the data.</summary>
public sealed class RowsDelete : DocExample
{
    public override string Name => "rows-delete";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns(), Index = "Code" };

    public override void AfterLoad(GridTable table)
    {
        Log($"At first: {table.GetDataCount()} rows");

        // <delete>
        // Delete one row
        table.DeleteRow(table.GetRow("P-001")!);

        // You can also delete it from the Row
        table.GetRow("P-002")!.Delete();

        // Delete every row whose stock is 0.
        // GetRows() returns a copy, so you can delete rows while looping
        foreach (var row in table.GetRows())
        {
            if (row.GetValue("Stock") is 0) row.Delete();
        }
        // </delete>

        Log($"After deleting: {table.GetDataCount()} rows");

        // <setdata>
        // Replace all the data
        table.SetData(new List<Product>
        {
            new() { Code = "S-001", Name = "Replacement product", Category = "Snacks", Price = 120 },
        });

        // Delete all rows
        table.ClearData();
        // </setdata>

        Log($"After ClearData: {table.GetDataCount()} rows");
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Rows: update or add, and replace the data without moving the view.</summary>
public sealed class RowsReplace : DocExample
{
    public override string Name => "rows-replace";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns(), Index = "Code" };

    public override void AfterLoad(GridTable table)
    {
        Log($"At first: {table.GetDataCount()} rows");

        // <upsert>
        // Rows found by the Index field (here Code) are updated. The others are added as new rows
        var rows = table.UpdateOrAddData(new[]
        {
            new Dictionary<string, object?> { ["Code"] = "P-001", ["Stock"] = 99 },
            new Dictionary<string, object?> { ["Code"] = "N-001", ["Name"] = "New product", ["Category"] = "Fruit", ["Price"] = "150" },
        });
        // </upsert>

        Log($"Rows returned: {rows.Count}, rows in the table: {table.GetDataCount()}");
        Log($"P-001 stock: {table.GetRow("P-001")!.GetValue("Stock")}");
        var last = table.GetRows()[table.GetDataCount() - 1];
        Log($"Last row: {last.GetValue("Code")} {last.GetValue("Name")} (data type {last.Data.GetType().Name}, price {last.GetValue("Price")})");

        // <replacedata>
        // Replace all the data. The scroll position and the current page stay where they are
        table.ReplaceData(new List<Product>
        {
            new() { Code = "S-001", Name = "Replacement product A", Category = "Snacks", Price = 120 },
            new() { Code = "S-002", Name = "Replacement product B", Category = "Snacks", Price = 90 },
        });
        // </replacedata>

        Log($"After ReplaceData: {table.GetDataCount()} rows");
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Rows: get rows and data.</summary>
public sealed class RowsGet : DocExample
{
    public override string Name => "rows-get";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns = ProductColumns(),
        Index = "Code",
        InitialSort = new List<SortSpec> { new("Price", SortDirection.Desc) },
    };

    public override void AfterLoad(GridTable table)
    {
        // <get>
        // Filter to fruit only (sorted by price, highest first)
        table.Filter.SetFilter("Category", "=", "Fruit");

        // All rows (in load order)
        IReadOnlyList<Row> all = table.GetRows(RowRange.All);

        // Rows that pass the filter (in sorted order)
        IReadOnlyList<Row> active = table.GetRows(RowRange.Active);

        // Rows in display order (after pagination and grouping)
        IReadOnlyList<Row> display = table.GetRows(RowRange.Display);

        Log($"All: {all.Count} rows, Active: {active.Count} rows, Display: {display.Count} rows");
        Log($"Count: {table.GetDataCount()}, after filter: {table.GetDataCount(activeOnly: true)}");

        // Row data (the objects of your own class)
        var products = table.GetData(activeOnly: true).Cast<Product>();
        Log($"First after filter: {products.First().Name}");

        // Find a row by its Index value
        Row? row = table.GetRow("P-004");
        if (row is not null)
        {
            // Position is the display order (from 1). 0 for rows that are not shown
            Log($"{row.GetValue("Name")}: Index {row.Index}, Position {row.Position}");
        }
        // </get>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Rows: events that report row changes.</summary>
public sealed class RowsEvents : DocExample
{
    public override string Name => "rows-events";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns(), Index = "Code" };

    public override void AfterLoad(GridTable table)
    {
        // <events>
        table.RowAdded += (_, e) => Log($"RowAdded: {e.Row.GetValue("Name")}");
        table.RowUpdated += (_, e) => Log($"RowUpdated: {e.Row.GetValue("Name")}");
        table.RowDeleted += (_, e) => Log($"RowDeleted: {e.Row.GetValue("Name")}");

        // Raised every time the data changes (load, add, update, delete, edit)
        table.DataChanged += (_, _) => Log("DataChanged");
        // </events>

        table.AddRow(new Product { Code = "N-001", Name = "New product" });
        table.GetRow("N-001")!.Update(new Dictionary<string, object?> { ["Price"] = 100 });
        table.GetRow("N-001")!.Delete();
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Rows: writing back to the displayed collection.</summary>
public sealed class RowsWriteBack : DocExample
{
    public override string Name => "rows-writeback";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Columns = ProductColumns(), Index = "Code" };

    public override void AfterLoad(GridTable table)
    {
        // <writeback>
        var products = ProductCatalog.Create(); // ObservableCollection<Product>
        table.SetData(products);
        Log($"Collection: {products.Count} items");

        table.AddRow(new Product { Code = "N-001", Name = "New product" }, top: true);
        Log($"After AddRow: {products.Count} items, first is {products[0].Name}");

        table.GetRow("N-001")!.Update(new Dictionary<string, object?> { ["Price"] = 500 });
        Log($"After Update: price of {products[0].Name} is {products[0].Price}");

        table.GetRow("N-001")!.Delete();
        Log($"After Delete: {products.Count} items");

        table.ClearData();
        Log($"After ClearData: collection has {products.Count} items, table has {table.GetDataCount()} rows");
        // </writeback>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
