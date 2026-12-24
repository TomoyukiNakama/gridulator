namespace Gridulator.Docs.Features;

/// <summary>Row selection: let the user select rows by clicking.</summary>
public sealed class SelectionBasic : DocExample
{
    public override string Name => "selection-basic";

    public override int Width => 460;

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // Let the user select rows by clicking
            SelectableRows = true,
        };
        // </basic>
        return options;
    }

    public override void Prepare(GridTable table)
    {
        // For the image, show the state after clicking the 2nd and 4th rows
        var rows = table.GetRows(RowRange.Display);
        rows[1].Select();
        rows[3].Select();
    }
}

/// <summary>Row selection: a checkbox column.</summary>
public sealed class SelectionCheckbox : DocExample
{
    public override string Name => "selection-checkbox";

    public override int Width => 500;

    public override TableOptions CreateOptions()
    {
        // <checkbox>
        var columns = ProductColumns();

        // Insert a column at the start that shows selection checkboxes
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

/// <summary>Row selection: select from code. Get the result with RowSelectionChanged.</summary>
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
            // e.Selected is all rows selected now; e.Added and e.Removed are this change
            Log($"Selected {e.Selected.Count} rows (+{e.Added.Count} / -{e.Removed.Count})");
        };
        // </event>

        // <code>
        var rows = table.GetRows();

        // Select one row at a time
        rows[0].Select();
        table.Selection.Select(rows[1]);

        // Select several rows at once (one event)
        table.Selection.SelectRows(new[] { rows[2], rows[3] });

        // Get the data of the selected rows (in the order they were selected)
        foreach (Product product in table.Selection.GetSelectedData())
        {
            Log(product.Name);
        }

        // Deselect one row
        rows[1].Deselect();

        // Deselect all rows
        table.Selection.DeselectAll();
        // </code>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Row selection: limit how many rows and which rows can be selected.</summary>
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

            // Up to 3 rows. Selecting a 4th row deselects the first selected row
            SelectableRowsMax = 3,

            // Products with no stock cannot be selected
            SelectableRowsCheck = row => ((Product)row.Data).Stock > 0,
        };
        // </options>
        return options;
    }

    public override string? Output(GridTable table)
    {
        // Backs up the docs: rows with 0 stock cannot be selected, and selecting 4 rows deselects the first
        var rows = table.GetRows();
        var log = new List<string>();
        foreach (var row in rows.Take(6))
        {
            row.Select();
        }

        var product = (Product)rows[4].Data;
        log.Add($"Can select {product.Name} (stock {product.Stock}): {table.Selection.IsSelectable(rows[4])}");
        log.Add("Selected rows: " + string.Join(", ", table.Selection.GetSelectedData().Cast<Product>().Select(p => p.Name)));
        return string.Join("\n", log) + "\n";
    }
}
