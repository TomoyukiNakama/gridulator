namespace Gridulator.Docs.Features;

/// <summary>Tooltips: cell and header tooltips.</summary>
public sealed class TooltipsBasic : DocExample
{
    public override string Name => "tooltips-basic";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("Code", "Code") { Width = 80 },

                // Show the text shown in the cell as the tooltip (so text cut off by a narrow column can be read)
                new ColumnDefinition("Name", "Name")
                {
                    Width = 60,
                    Tooltip = ColumnDefinition.ValueTooltip,
                },

                // Make the text for each cell. No tooltip for cells that return null
                new ColumnDefinition("Stock", "Stock")
                {
                    HozAlign = HorizontalAlign.Right,
                    Tooltip = cell => (int)cell.Value! == 0 ? "Waiting for new stock" : null,
                },

                // Header tooltip
                new ColumnDefinition("Price", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    HeaderTooltip = "Price including tax",
                },
            },
        };
        // </basic>
        return options;
    }

    public override string? Output(GridTable table)
    {
        // Tooltip text of each cell (the result of ColumnDefinition.Tooltip)
        var lines = new List<string>();
        foreach (var row in table.GetRows(RowRange.Display).Take(5))
        {
            lines.Add(string.Join(" | ", table.GetColumns().Select(c =>
                $"{c.Title}: {(c.Definition.Tooltip is { } f ? f(row.GetCell(c)) ?? "(none)" : "(none)")}")));
        }

        return string.Join("\n", lines) + "\n";
    }
}
