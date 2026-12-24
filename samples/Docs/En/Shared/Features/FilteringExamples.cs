using Gridulator.Data;
using Gridulator.Modules;

namespace Gridulator.Docs.Features;

/// <summary>Filtering: filter from the start.</summary>
public sealed class FilteringInitial : DocExample
{
    public override string Name => "filtering-initial";

    public override TableOptions CreateOptions()
    {
        // <initial>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // Show only the rows whose category is "Fruit"
            InitialFilter = new List<FilterSpec>
            {
                new("Category", "=", "Fruit"),
            },
        };
        // </initial>
        return options;
    }
}

/// <summary>Filtering: filter from code. Get the result with DataFiltered.</summary>
public sealed class FilteringCode : DocExample
{
    public override string Name => "filtering-code";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <event>
        table.DataFiltered += (_, e) =>
        {
            // e.Filters is the current filter (including header filters), e.Rows is the rows that remain
            Log($"Filtered: [{string.Join(", ", e.Filters)}] / {e.Rows.Count} rows remain");
        };
        // </event>

        // <code>
        // Keep only products cheaper than 200 (any earlier filter is removed)
        table.Filter.SetFilter("Price", "<", 200);

        // Add a condition. Only rows that also have stock above 0 remain
        table.Filter.AddFilter("Stock", ">", 0);

        // Get the current filter
        foreach (var filter in table.Filter.GetFilters())
        {
            Log($"{filter.Field} {filter.Type} {filter.Value}");
        }

        // Remove one condition. The one with the same field, type and value is removed
        table.Filter.RemoveFilter("Stock", ">", 0);

        // Remove all filters
        table.Filter.ClearFilter();

        // Get the data of matching rows without filtering the table
        var snacks = table.Filter.SearchData("Category", "=", "Snacks");
        Log($"Snacks: {snacks.Count} rows");
        // </code>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Filtering: OR combinations.</summary>
public sealed class FilteringOr : DocExample
{
    public override string Name => "filtering-or";

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <or>
        table.Filter.SetFilter(new[]
        {
            // "Category is Snacks" OR "Stock is 0"
            FilterSpec.Or(
                new FilterSpec("Category", "=", "Snacks"),
                new FilterSpec("Stock", "=", 0)),

            // AND "Price is less than 200"
            new FilterSpec("Price", "<", 200),
        });
        // </or>
    }
}

/// <summary>Filtering: filter with a function.</summary>
public sealed class FilteringFunction : DocExample
{
    public override string Name => "filtering-function";

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <function>
        // Keep only products whose stock value (price x stock) is at least the given amount
        table.Filter.SetFilter(
            (data, parameters) =>
            {
                var product = (Product)data;
                return product.Price * product.Stock >= parameters.Get<decimal>("min");
            },
            new ParamBag().With("min", 10000m));
        // </function>
    }
}

/// <summary>Filtering: register a filter type by name.</summary>
public sealed class FilteringRegister : DocExample
{
    public override string Name => "filtering-register";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <register>
        // Register a filter type "divisible by the value" with the name "multipleOf".
        // The registration is shared by the whole app, so do it once at startup
        FilterModule.Filters["multipleOf"] = (filterValue, rowValue, rowData, parameters) =>
            rowValue is int n && filterValue is int d && d != 0 && n % d == 0;

        // Keep only products whose stock is divisible by 10
        table.Filter.SetFilter("Stock", "multipleOf", 10);
        // </register>
    }

    public override string? Output(GridTable table) =>
        string.Join("\n", table.GetData(activeOnly: true).Cast<Product>().Select(p => $"{p.Name} {p.Stock}")) + "\n";
}

/// <summary>Filtering: input boxes under the headers (header filters).</summary>
public sealed class FilteringHeader : DocExample
{
    public override string Name => "filtering-header";

    public override int Width => 560;

    public override TableOptions CreateOptions()
    {
        // <header>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("Code", "Code") { Width = 70 },

                // Rows that contain the typed text remain
                new ColumnDefinition("Name", "Name")
                {
                    Width = 130,
                    HeaderFilter = "input",
                    HeaderFilterPlaceholder = "Part of name",
                },

                // Choose from the list of values in the column
                new ColumnDefinition("Category", "Category") { HeaderFilter = "list" },

                // Rows with more than the typed number remain (the type is changed to ">")
                new ColumnDefinition("Stock", "Stock")
                {
                    HozAlign = HorizontalAlign.Right,
                    HeaderFilter = "number",
                    HeaderFilterFunc = ">",
                    HeaderFilterPlaceholder = "More than",
                },

                // Choose true / false
                new ColumnDefinition("Discontinued", "Discontinued")
                {
                    HozAlign = HorizontalAlign.Center,
                    Formatter = "tickCross",
                    HeaderFilter = "tickCross",
                },
            },

            // Filter the category by "Fruit" from the start
            InitialHeaderFilter = new Dictionary<string, object?>
            {
                ["Category"] = "Fruit",
            },
        };
        // </header>
        return options;
    }

    public override void Prepare(GridTable table)
    {
        table.Filter.SetHeaderFilterValue(table.GetColumn("Stock")!, "10");
    }
}

/// <summary>Filtering: work with header filters from code.</summary>
public sealed class FilteringHeaderCode : DocExample
{
    public override string Name => "filtering-headercode";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns =
        {
            new ColumnDefinition("Name", "Name") { HeaderFilter = "input" },
            new ColumnDefinition("Category", "Category") { HeaderFilter = "list" },
        },
    };

    public override void AfterLoad(GridTable table)
    {
        // <headercode>
        var name = table.GetColumn("Name")!;

        // Same as typing "an" in the input box
        table.Filter.SetHeaderFilterValue(name, "an");
        _log.Add($"Input box value: {table.Filter.GetHeaderFilterValue(name)}");

        // Get the header filters in the same form as SetFilter
        foreach (var filter in table.Filter.GetHeaderFilters())
        {
            _log.Add($"{filter.Field} {filter.Type} {filter.Value}");
        }

        // Remove only the header filters
        table.Filter.ClearHeaderFilter();
        // </headercode>
        _log.Add($"Rows after removing: {table.GetDataCount(activeOnly: true)}");
    }

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
