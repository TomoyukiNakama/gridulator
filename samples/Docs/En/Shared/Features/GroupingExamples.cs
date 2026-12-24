namespace Gridulator.Docs.Features;

/// <summary>Grouping: group by one field.</summary>
public sealed class GroupingBasic : DocExample
{
    public override string Name => "grouping-basic";

    public override int Width => 460;

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // Group rows by the value of Category
            GroupBy = new List<string> { "Category" },
        };
        // </basic>
        return options;
    }
}

/// <summary>Grouping: set the header text and start with groups closed.</summary>
public sealed class GroupingHeader : DocExample
{
    public override string Name => "grouping-header";

    public override int Width => 460;

    public override int Height => 240;

    public override TableOptions CreateOptions()
    {
        // <header>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),
            GroupBy = new List<string> { "Category" },

            // Start with all groups closed
            GroupStartOpen = false,

            // Build the header text. value is the group value, count is the number of rows, data is the row data
            GroupHeader = new List<GroupHeaderFunc>
            {
                (value, count, data, group) =>
                    $"{value}: {count} products, total stock {data.Cast<Product>().Sum(p => p.Stock)}",
            },
        };
        // </header>
        return options;
    }

    public override void Prepare(GridTable table)
    {
        // For the image, show the state after clicking the second group header to open it
        table.Groups.Groups[1].Show();
    }
}

/// <summary>Grouping: group in two levels with functions.</summary>
public sealed class GroupingFunctions : DocExample
{
    public override string Name => "grouping-functions";

    public override int Width => 460;

    public override int Height => 360;

    public override TableOptions CreateOptions()
    {
        // <functions>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // Level 1 groups by category, level 2 by price range. Each function gets the row data
            GroupByFunctions = new List<Func<object, object?>>
            {
                data => ((Product)data).Category,
                data => ((Product)data).Price < 300 ? "Under 300" : "300 and over",
            },
        };
        // </functions>
        return options;
    }

    public override void Prepare(GridTable table)
    {
        // For the image, close every category after the first
        foreach (var group in table.Groups.Groups.Skip(1)) group.Hide();
    }
}

/// <summary>Grouping: change the grouping and open/close groups from code.</summary>
public sealed class GroupingCode : DocExample
{
    public override string Name => "grouping-code";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <event>
        table.GroupVisibilityChanged += (_, e) =>
        {
            Log($"{(e.Group.IsVisible ? "Opened" : "Closed")} {e.Group.Key}");
        };
        // </event>

        // <code>
        // Group by category
        table.Groups.SetGroupBy("Category");

        // Go through the outermost groups
        foreach (var group in table.Groups.Groups)
        {
            Log($"{group.Key}: {group.Rows.Count} rows");
        }

        // Close the "Vegetables" group, then open it again
        var vegetables = table.Groups.Groups.First(g => Equals(g.Key, "Vegetables"));
        vegetables.Hide();
        vegetables.Show();

        // Stop grouping
        table.Groups.SetGroupBy(Array.Empty<string>());
        // </code>
        Log($"Grouping enabled: {table.Groups.IsEnabled}");
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
