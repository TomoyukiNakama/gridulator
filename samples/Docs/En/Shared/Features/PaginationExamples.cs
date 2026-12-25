namespace Gridulator.Docs.Features;

/// <summary>Pagination: split rows into pages of a fixed size.</summary>
public sealed class PaginationBasic : DocExample
{
    public override string Name => "pagination-basic";

    public override int Width => 560;

    public override int Height => 300;

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // Split into pages of 8 rows
            Pagination = true,
            PaginationSize = 8,

            // Show "which rows are shown" at the bottom left
            PaginationCounter = "rows",
        };
        // </basic>
        return options;
    }

    public override void Prepare(GridTable table)
    {
        // For the image, show the state after clicking the "Next" button
        table.Pages.NextPage();
    }
}

/// <summary>Pagination: let the user choose the number of rows per page.</summary>
public sealed class PaginationSizeSelector : DocExample
{
    public override string Name => "pagination-sizeselector";

    public override int Width => 560;

    public override int Height => 300;

    public override TableOptions CreateOptions()
    {
        // <sizeselector>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),
            Pagination = true,
            PaginationSize = 8,

            // The choices for the number of rows per page. 0 is "All"
            PaginationSizeSelector = new List<int> { 8, 16, 0 },
        };
        // </sizeselector>
        return options;
    }
}

/// <summary>Pagination: change pages from code. Get the result with PageLoaded.</summary>
public sealed class PaginationCode : DocExample
{
    public override string Name => "pagination-code";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns = ProductColumns(),
        Pagination = true,
        PaginationSize = 8,
    };

    public override void AfterLoad(GridTable table)
    {
        // <event>
        table.PageLoaded += (_, _) =>
        {
            var pages = table.Pages;
            var first = (Product)table.GetRows(RowRange.Display)[0].Data;
            Log($"Page {pages.Page} of {pages.MaxPage} (first row: {first.Name})");
        };
        // </event>

        // <code>
        var pages = table.Pages;

        // Go to page 3. If the page is out of range, it returns false and the page does not change
        pages.SetPage(3);
        Log($"Moved to page 10: {pages.SetPage(10)}");

        // Previous page, next page
        pages.PreviousPage();
        pages.NextPage();

        // Set the page size to 5 rows (goes back to page 1)
        pages.SetPageSize(5);

        // Go to the page that has the "Green tea" row
        var row = table.GetRows().First(r => ((Product)r.Data).Name == "Green tea");
        pages.SetPageToRow(row);
        // </code>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
