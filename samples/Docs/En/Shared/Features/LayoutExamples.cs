using Gridulator.Data;

namespace Gridulator.Docs.Features;

/// <summary>Column width and layout: images for each layout mode (shared part).</summary>
public abstract class LayoutModeExample : DocExample
{
    public override int Height => 150;

    protected abstract LayoutMode Mode { get; }

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create().Take(4).ToList(),
        Layout = Mode,
        Columns =
        {
            new ColumnDefinition("Code", "Code"),
            new ColumnDefinition("Name", "Name"),
            new ColumnDefinition("Price", "Price") { HozAlign = HorizontalAlign.Right },
        },
    };
}

public sealed class LayoutFitData : LayoutModeExample
{
    public override string Name => "layout-fitdata";

    protected override LayoutMode Mode => LayoutMode.FitData;
}

public sealed class LayoutFitDataFill : LayoutModeExample
{
    public override string Name => "layout-fitdatafill";

    protected override LayoutMode Mode => LayoutMode.FitDataFill;
}

public sealed class LayoutFitDataStretch : LayoutModeExample
{
    public override string Name => "layout-fitdatastretch";

    protected override LayoutMode Mode => LayoutMode.FitDataStretch;
}

public sealed class LayoutFitDataTable : LayoutModeExample
{
    public override string Name => "layout-fitdatatable";

    protected override LayoutMode Mode => LayoutMode.FitDataTable;
}

/// <summary>Column width and layout: FitColumns (minimal code).</summary>
public sealed class LayoutFitColumns : DocExample
{
    public override string Name => "layout-fitcolumns";

    public override int Height => 150;

    public override TableOptions CreateOptions()
    {
        // <fitcolumns>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),

            // Adjust the column widths to fit the table width exactly
            Layout = LayoutMode.FitColumns,
            Columns =
            {
                new ColumnDefinition("Code", "Code"),

                // Gets twice as much of the remaining width as the other columns
                new ColumnDefinition("Name", "Name") { WidthGrow = 2 },
                new ColumnDefinition("Price", "Price") { HozAlign = HorizontalAlign.Right },
            },
        };
        // </fitcolumns>
        return options;
    }
}

/// <summary>Column width and layout: setting the width (pixels and percentages).</summary>
public sealed class LayoutWidth : DocExample
{
    public override string Name => "layout-width";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <width>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // Set in pixels
                new ColumnDefinition("Code", "Code") { Width = 80 },

                // A column without a width fits the header and values, but starts at 60 at most
                new ColumnDefinition("Name", "Name") { MaxInitialWidth = 60 },

                // Set as a percentage of the table width
                new ColumnDefinition("Category", "Category") { Width = "20%" },
            },
        };
        // </width>
        return options;
    }

    public override string? Output(GridTable table) =>
        string.Join(", ", table.GetColumns().Select(c => $"{c.Title}={c.Width}")) + "\n";
}

/// <summary>Column width and layout: working with columns from code.</summary>
public sealed class LayoutCode : DocExample
{
    public override string Name => "layout-code";

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <events>
        table.ColumnMoved += (_, e) => Log($"Moved: {e.Column.Title}");
        table.ColumnResized += (_, e) => Log($"Resized: {e.Column.Title} = {e.Column.Width}");
        table.ColumnVisibilityChanged += (_, e) => Log($"Visibility changed: {e.Column.Title} = {e.Column.Visible}");
        table.ColumnAdded += (_, e) => Log($"Added: {e.Column.Title}");
        table.ColumnDeleted += (_, e) => Log($"Deleted: {e.Column.Title}");
        // </events>

        // <code>
        // Find columns by field name
        var code = table.GetColumn("Code")!;
        var name = table.GetColumn("Name")!;
        var price = table.GetColumn("Price")!;

        // Move the Price column before the Name column
        table.MoveColumn(price, name, after: false);

        // Set the width of the Name column to 120
        name.SetWidth(120);

        // Hide the Code column (Show brings it back)
        code.Hide();

        // Add a Release date column after the Stock column
        var stock = table.GetColumn("Stock")!;
        table.AddColumn(
            new ColumnDefinition("Release date", "ReleaseDate")
            {
                Formatter = "datetime",
                FormatterParams = new ParamBag().With("outputFormat", "yyyy/MM/dd"),
            },
            relativeTo: stock);

        // Delete the Category column
        table.DeleteColumn(table.GetColumn("Category")!);

        // List the current columns in display order
        Log(string.Join(", ", table.GetColumns().Select(c => c.Title)));
        // </code>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Column width and layout: allowing columns to be moved.</summary>
public sealed class LayoutMovable : DocExample
{
    public override string Name => "layout-movable";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <movable>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),

            // Let the user move columns by dragging the header
            MovableColumns = true,
            Columns =
            {
                // Only this column cannot be moved
                new ColumnDefinition("Code", "Code") { Movable = false },
                new ColumnDefinition("Name", "Name"),
                new ColumnDefinition("Category", "Category"),
            },
        };
        // </movable>
        return options;
    }
}

/// <summary>Column width and layout: let the user change row heights.</summary>
public sealed class LayoutResizableRows : DocExample
{
    public override string Name => "layout-resizable-rows";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <resizable-rows>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // Let the user change the height of a row by dragging its bottom edge
            ResizableRows = true,
        };
        // </resizable-rows>
        return options;
    }

    public override void AfterLoad(GridTable table)
    {
        // <row-resized>
        table.RowResized += (sender, e) => Console.WriteLine($"Height of row {e.Row.Position}: {e.Row.Height}");
        // </row-resized>
    }
}

/// <summary>Column width and layout: hide columns that do not fit and list them under the rows.</summary>
public sealed class LayoutResponsive : DocExample
{
    public override string Name => "layout-responsive";

    public override int Width => 360;

    public override int Height => 260;

    public override TableOptions CreateOptions()
    {
        // <responsive>
        var columns = ProductColumns();
        columns[1].Responsive = 0; // Never hide the name
        columns[2].Responsive = 2; // Hide the category first

        // A column of buttons that open and close the list of hidden columns of each row (shown only while columns are hidden)
        columns.Insert(0, new ColumnDefinition { Formatter = "responsiveCollapse", Responsive = 0, HeaderSort = false, Width = 30 });

        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = columns,

            // Hide the columns that do not fit the table width, and list their values under each row
            ResponsiveLayout = ResponsiveLayoutMode.Collapse,
        };
        // </responsive>
        return options;
    }
}
