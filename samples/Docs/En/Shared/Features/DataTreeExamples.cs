using System.Collections.ObjectModel;

namespace Gridulator.Docs.Features;

// <item>
/// <summary>One row of the tree. Both categories and products use this shape.</summary>
public class CatalogItem
{
    public string Name { get; set; } = string.Empty;

    public decimal? Price { get; set; }

    public int? Stock { get; set; }

    /// <summary>Child rows. null if there are no children.</summary>
    public ObservableCollection<CatalogItem>? Children { get; set; }
}
// </item>

/// <summary>Data and columns shared by the data tree examples.</summary>
internal static class CatalogTree
{
    // <data>
    public static ObservableCollection<CatalogItem> Create() => new()
    {
        new CatalogItem
        {
            Name = "Fruit",
            Children = new()
            {
                new CatalogItem { Name = "Apple", Price = 120, Stock = 13 },
                new CatalogItem
                {
                    Name = "Grapes",
                    Children = new()
                    {
                        new CatalogItem { Name = "Concord", Price = 480, Stock = 6 },
                        new CatalogItem { Name = "Muscat", Price = 980, Stock = 2 },
                    },
                },
                new CatalogItem { Name = "Mandarin", Price = 80, Stock = 26 },
            },
        },
        new CatalogItem
        {
            Name = "Vegetables",
            Children = new()
            {
                new CatalogItem { Name = "Cabbage", Price = 160, Stock = 9 },
                new CatalogItem { Name = "Tomato", Price = 200, Stock = 0 },
            },
        },
        new CatalogItem { Name = "Other" },
    };
    // </data>

    public static List<ColumnDefinition> Columns() => new()
    {
        new ColumnDefinition("Name", "Name") { Width = 200 },
        new ColumnDefinition("Price", "Price") { HozAlign = HorizontalAlign.Right },
        new ColumnDefinition("Stock", "Stock") { HozAlign = HorizontalAlign.Right },
    };
}

/// <summary>Data tree: show data that has child rows.</summary>
public sealed class DataTreeBasic : DocExample
{
    public override string Name => "data-tree-basic";

    public override int Height => 340;

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = CatalogTree.Create(),
            Columns =
            {
                new ColumnDefinition("Name", "Name") { Width = 200 },
                new ColumnDefinition("Price", "Price") { HozAlign = HorizontalAlign.Right },
                new ColumnDefinition("Stock", "Stock") { HozAlign = HorizontalAlign.Right },
            },

            // Show as a tree. Child rows are in the Children property
            DataTree = true,
            DataTreeChildField = "Children",

            // Start with every row expanded
            DataTreeStartExpanded = true,
        };
        // </basic>
        return options;
    }
}

/// <summary>Data tree: change the look and which rows start expanded.</summary>
public sealed class DataTreeOptions : DocExample
{
    public override string Name => "data-tree-options";

    public override int Height => 260;

    public override TableOptions CreateOptions()
    {
        // <options>
        var options = new TableOptions
        {
            Data = CatalogTree.Create(),
            Columns = CatalogTree.Columns(),
            DataTree = true,
            DataTreeChildField = "Children",

            // Indent 24 per level and do not draw branch lines
            DataTreeChildIndent = 24,
            DataTreeBranchElement = false,

            // Start with only the top-level rows (level 0) expanded
            DataTreeStartExpandedFunction = (row, level) => level == 0,
        };
        // </options>
        return options;
    }
}

/// <summary>Data tree: expand/collapse and add children from code.</summary>
public sealed class DataTreeCode : DocExample
{
    public override string Name => "data-tree-code";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new()
    {
        Data = CatalogTree.Create(),
        Columns = CatalogTree.Columns(),
        DataTree = true,
        DataTreeChildField = "Children",
    };

    public override void AfterLoad(GridTable table)
    {
        // <event>
        table.DataTree.RowExpanded += (_, e) => Log($"Expanded {e.Row.GetValue("Name")}");
        table.DataTree.RowCollapsed += (_, e) => Log($"Collapsed {e.Row.GetValue("Name")}");
        // </event>

        // <code>
        // Top-level rows (child rows are not included)
        var fruits = table.GetRows().First(r => (string?)r.GetValue("Name") == "Fruit");

        // Expand. Use TreeCollapse to collapse and TreeToggle to toggle
        fruits.TreeExpand();

        // Go through the child rows
        foreach (var child in fruits.TreeChildren)
        {
            Log($"  {child.GetValue("Name")} (TreeLevel = {child.TreeLevel})");
        }

        // Add a child row at the end. It is also added to Children in the data
        var melon = table.DataTree.AddChild(fruits, new CatalogItem { Name = "Melon", Price = 600, Stock = 3 });

        // Delete the child row. It is also removed from Children in the data
        melon.Delete();
        // </code>
        Log($"Number of Children of Fruit: {((CatalogItem)fruits.Data).Children!.Count}");
        Log("Displayed rows: " + string.Join(", ", table.GetRows(RowRange.Display).Select(r => r.GetValue("Name"))));
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Data tree: select child rows together, include them in calculations, and draw the buttons as text.</summary>
public sealed class DataTreeSelectCalc : DocExample
{
    public override string Name => "data-tree-select";

    public override int Height => 300;

    public override TableOptions CreateOptions()
    {
        // <select>
        var columns = CatalogTree.Columns();
        columns[2].BottomCalc = "sum"; // Total stock

        var options = new TableOptions
        {
            Data = CatalogTree.Create(),
            Columns = columns,
            DataTree = true,
            DataTreeChildField = "Children",
            DataTreeStartExpanded = true,
            SelectableRows = true,

            // Selecting a row selects all rows under it (and so does deselecting)
            DataTreeSelectPropagate = true,

            // Include the child rows that are shown in the calculations
            DataTreeChildColumnCalcs = true,

            // Draw the expand/collapse buttons as text instead of boxes
            DataTreeExpandElement = "▶",
            DataTreeCollapseElement = "▼",
        };
        // </select>
        return options;
    }

    // The grapes row collapsed and the fruit row selected
    public override void Prepare(GridTable table)
    {
        var fruit = table.GetRows()[0];
        fruit.TreeChildren[1].TreeCollapse();
        table.Selection.Select(fruit);
    }
}
