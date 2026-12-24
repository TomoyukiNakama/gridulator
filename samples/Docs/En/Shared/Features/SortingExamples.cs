using Gridulator.Data;

namespace Gridulator.Docs.Features;

/// <summary>Sorting: setting the initial order.</summary>
public sealed class SortingInitial : DocExample
{
    public override string Name => "sorting-initial";

    public override int Width => 480;

    public override TableOptions CreateOptions()
    {
        // <initial>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // Sort by category in ascending order, and within the same category by price from high to low.
            // Later entries take priority
            InitialSort = new List<SortSpec>
            {
                new("Price", SortDirection.Desc),
                new("Category", SortDirection.Asc),
            },
        };
        // </initial>
        return options;
    }
}

/// <summary>Sorting: sorting from code. Get the result with DataSorted.</summary>
public sealed class SortingCode : DocExample
{
    public override string Name => "sorting-code";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <event>
        table.DataSorted += (_, e) =>
        {
            // e.Sorters is the current sort, e.Rows is the rows after sorting
            var first = (Product)e.Rows[0].Data;
            Log($"Sorted: {string.Join(", ", e.Sorters)} / first is {first.Name}");
        };
        // </event>

        // <code>
        // Sort by stock, from low to high
        table.Sort.SetSort("Stock", SortDirection.Asc);

        // Get the current sort
        foreach (var sorter in table.Sort.GetSorters())
        {
            Log($"{sorter.Field} {sorter.Dir}");
        }

        // Stop sorting and return to the original order
        table.Sort.ClearSort();
        // </code>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Sorting: setting how each column sorts.</summary>
public sealed class SortingColumns : DocExample
{
    public override string Name => "sorting-columns";

    public override int Width => 480;

    public override TableOptions CreateOptions()
    {
        // <columns>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // Clicking the header does not sort
                new ColumnDefinition("Code", "Code") { Width = 80, HeaderSort = false },

                // The third click stops sorting
                new ColumnDefinition("Name", "Name") { Width = 150, HeaderSortTristate = true },
                new ColumnDefinition("Category", "Category"),

                // The first click sorts from high to low
                new ColumnDefinition("Price", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    HeaderSortStartingDir = SortDirection.Desc,
                },

                // Sort as numbers, and always put rows without a value at the bottom
                new ColumnDefinition("Stock", "Stock")
                {
                    HozAlign = HorizontalAlign.Right,
                    Sorter = "number",
                    SorterParams = new ParamBag().With("alignEmptyValues", "bottom"),
                },
            },
        };
        // </columns>
        return options;
    }
}

/// <summary>Sorting: writing your own sort with a function.</summary>
public sealed class SortingFunction : DocExample
{
    public override string Name => "sorting-function";

    public override int Width => 480;

    public override TableOptions CreateOptions()
    {
        // <function>
        // Sort categories in a fixed order, not in alphabetical order
        var order = new[] { "Vegetables", "Fruit", "Drinks", "Snacks" };
        var category = new ColumnDefinition("Category", "Category")
        {
            SorterFunction = (a, b, aRow, bRow, column, dir, parameters) =>
                Array.IndexOf(order, a as string).CompareTo(Array.IndexOf(order, b as string)),
        };
        // </function>
        var columns = ProductColumns();
        columns[2] = category;
        return new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = columns,
            InitialSort = new List<SortSpec> { new("Category", SortDirection.Asc) },
        };
    }
}

/// <summary>Sorting: checking where rows without a value go (backs up the explanation in the docs).</summary>
public sealed class SortingEmpty : DocExample
{
    public override string Name => "sorting-empty";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new()
    {
        Data = new List<Dictionary<string, object?>>
        {
            new() { ["Name"] = "A", ["Price"] = 300 },
            new() { ["Name"] = "B", ["Price"] = null },
            new() { ["Name"] = "C", ["Price"] = 100 },
        },
        Columns = { new ColumnDefinition("Name", "Name"), new ColumnDefinition("Price", "Price") { Sorter = "number" } },
    };

    public override string? Output(GridTable table)
    {
        string Names() => string.Join(", ", table.GetData(activeOnly: true).Select(d => ((IDictionary<string, object?>)d)["Name"]));
        table.Sort.SetSort("Price", SortDirection.Asc);
        var asc = Names();
        table.Sort.SetSort("Price", SortDirection.Desc);
        return $"Ascending: {asc}\nDescending: {Names()}\n";
    }
}
