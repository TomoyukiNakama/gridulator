using System.IO;

namespace Gridulator.Docs.Features;

/// <summary>Persistence: turn the current state into text.</summary>
public sealed class PersistenceSave : DocExample
{
    public override string Name => "persistence-save";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    /// <summary>Sets up the state after the user has worked with the table, and returns the saved text.</summary>
    internal static string SaveAfterChanges(GridTable table)
    {
        // Instead of user actions: sort by price (highest first), keep only rows in stock, hide the Code column, widen the Name column
        table.Sort.SetSort("Price", SortDirection.Desc);
        table.Filter.SetFilter("Stock", ">", 0);
        table.GetColumn("Code")!.Hide();
        table.GetColumn("Name")!.SetWidth(200);

        // <save>
        // Put the sort, filter, and column widths, order and visibility into one string
        string state = table.Persistence.Save();
        // </save>
        return state;
    }

    public override string? Output(GridTable table) => SaveAfterChanges(table) + "\n";
}

/// <summary>Persistence: create a table from saved text.</summary>
public sealed class PersistenceRestore : DocExample
{
    public override string Name => "persistence-restore";

    // The English column titles are wider, so the image is wider than the default 440.
    public override int Width => 480;

    public override int Height => 230;

    public override TableOptions CreateOptions()
    {
        // For the image: create the previous table. A table that is not on screen has no column widths yet (0), so set them
        var previous = new GridTable(new TableOptions { Data = ProductCatalog.Create(), Columns = ProductColumns() });
        foreach (var column in previous.GetColumns()) column.SetWidth(column.Field switch { "Name" => 150, "Category" => 90, _ => 64 });
        var saved = PersistenceSave.SaveAfterChanges(previous);

        // <initial>
        // Put the text saved last time in InitialState, and the table opens in that state
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),
            InitialState = saved,
        };
        // </initial>
        return options;
    }
}

/// <summary>Persistence: save and restore only some parts.</summary>
public sealed class PersistencePartsExample : DocExample
{
    public override string Name => "persistence-parts";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        table.Sort.SetSort("Price", SortDirection.Desc);
        table.Filter.SetFilter("Stock", ">", 0);

        // <parts>
        // Save only the sort
        string sortOnly = table.Persistence.Save(PersistenceParts.Sort);

        // Save everything, then later restore only the sort (not the filter)
        string state = table.Persistence.Save();
        table.Sort.ClearSort();
        table.Filter.ClearFilter();
        table.Persistence.Restore(state, PersistenceParts.Sort);
        // </parts>

        _log.Add(sortOnly);
        _log.Add($"Sort: {string.Join(", ", table.Sort.GetSorters())}, filters: {table.Filter.GetFilters().Count}");
    }

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Persistence: save to a file and read it at the next start.</summary>
public sealed class PersistenceFile : DocExample
{
    public override string Name => "persistence-file";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override string? Output(GridTable table)
    {
        var path = Path.Combine(Path.GetTempPath(), "gridulator-docs-state.json");
        table.Sort.SetSort("Stock", SortDirection.Asc);
        GridState.Save(table, path);
        var options = GridState.Load(new TableOptions { Data = ProductCatalog.Create(), Columns = ProductColumns() }, path);
        File.Delete(path);
        var reopened = new GridTable(options);
        var missing = GridState.Load(new TableOptions(), path);
        return $"Sort of the reopened table: {string.Join(", ", reopened.Sort.GetSorters())}\nWhen there is no file: {missing.InitialState ?? "null"}\n";
    }
}

// <file>
/// <summary>Saves the table state to a file and loads it at the next start.</summary>
public static class GridState
{
    public static void Save(GridTable table, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, table.Persistence.Save());
    }

    public static TableOptions Load(TableOptions options, string path)
    {
        if (File.Exists(path)) options.InitialState = File.ReadAllText(path);
        return options;
    }
}
// </file>
