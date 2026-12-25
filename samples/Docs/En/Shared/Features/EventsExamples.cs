using Gridulator.Data;
using Gridulator.Input;

namespace Gridulator.Docs.Features;

/// <summary>Events: clicks on cells and headers.</summary>
public sealed class EventsClick : DocExample
{
    public override string Name => "events-click";

    public override bool HasImage => false;

    public string Status { get; private set; } = string.Empty;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <click>
        table.CellClick += (_, e) =>
        {
            // e.Cell is the clicked cell. The row data is e.Cell.Row.Data
            var product = (Product)e.Cell.Row.Data;
            var ctrl = (e.Modifiers & KeyModifiers.Control) != 0;
            Status = $"Clicked {e.Cell.Column.Title} of {product.Name} (Ctrl: {ctrl})";
        };

        table.CellDoubleClick += (_, e) =>
            Status = $"Double-clicked {e.Cell.Value}";

        table.HeaderClick += (_, e) =>
            Status = $"Clicked header {e.Column.Title}. Sort: {e.Column.SortDirection}";
        // </click>
    }
}

/// <summary>Events: a link column.</summary>
public sealed class EventsLink : DocExample
{
    public override string Name => "events-link";

    public override TableOptions CreateOptions()
    {
        // <link>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // Show the code as a link. The URL is urlPrefix followed by the code
                new ColumnDefinition("Code", "Code")
                {
                    Width = 80,
                    Formatter = "link",
                    FormatterParams = new ParamBag().With("urlPrefix", "https://example.com/products/"),
                },
                new ColumnDefinition("Name", "Name") { Width = 150 },
                new ColumnDefinition("Category", "Category"),
            },
        };
        // </link>
        return options;
    }
}

/// <summary>Events: row clicks, the row under the mouse and the focused cell.</summary>
public sealed class EventsRow : DocExample
{
    public override string Name => "events-row";

    public override bool HasImage => false;

    public string Status { get; private set; } = string.Empty;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <row>
        table.RowClick += (_, e) =>
        {
            // e.Row is the clicked row. e.Cell is the cell under the mouse
            var product = (Product)e.Row.Data;
            Status = $"Clicked {product.Name} (column {e.Cell.Column.Title})";
        };

        table.RowDoubleClick += (_, e) => Status = $"Double-clicked {((Product)e.Row.Data).Name}";

        // Raised when the right button is released over the row
        table.RowContextMenu += (_, e) => Status = $"Right-clicked {((Product)e.Row.Data).Name}";

        table.RowMouseEnter += (_, e) => Status = $"Mouse over {((Product)e.Row.Data).Name}";
        table.RowMouseLeave += (_, e) => Status = string.Empty;
        // </row>

        // <focus>
        table.FocusedCellChanged += (_, e) =>
        {
            // e.NewCell is null when no cell has the focus
            Status = e.NewCell is { } cell ? $"Focus: {cell.Column.Title} = {cell.Value}" : "No focus";
        };
        // </focus>
    }
}
