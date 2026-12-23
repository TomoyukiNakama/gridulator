// Ported from Tabulator (MIT) src/js/modules/Page/Page.js (local pagination)
namespace Gridulator.Modules;

/// <summary>Local pagination (Tabulator "page" module). Display pipeline priority 50.</summary>
public sealed class PageModule : GridModule
{
    internal PageModule(GridTable table)
        : base(table)
    {
        Table.RowManager.RegisterDisplayPipelineHandler(GetRows, 50);
    }

    /// <inheritdoc />
    public override string Name => "page";

    /// <summary>True when pagination is on.</summary>
    public bool IsEnabled => Table.Options.Pagination;

    /// <summary>Current page (1-based).</summary>
    public int Page { get; private set; } = 1;

    /// <summary>Number of pages.</summary>
    public int MaxPage { get; private set; } = 1;

    /// <summary>Rows per page; 0 shows all ("all" option).</summary>
    public int Size { get; private set; }

    /// <summary>Number of rows on all pages (display rows before paging).</summary>
    public int TotalRows { get; private set; }

    /// <summary>Data rows (excluding group/calc rows) on all pages; used by the page counter.</summary>
    public int CounterTotalRows { get; private set; }

    /// <summary>Data rows on the current page; used by the page counter.</summary>
    public int CounterPageRows { get; private set; }

    /// <summary>1-based position of the first data row of the current page among all data rows (0 if none).</summary>
    public int CounterStartRow { get; private set; }

    /// <inheritdoc />
    internal protected override void Initialize()
    {
        Size = Table.Options.PaginationSize;
        Page = Math.Max(1, Table.Options.PaginationInitialPage);
    }

    /// <summary>Goes to a page (Tabulator <c>setPage</c>). Returns false if out of range.</summary>
    public bool SetPage(int page)
    {
        if (page < 1 || page > MaxPage) return false;
        Page = page;
        Refresh();
        return true;
    }

    /// <summary>Turns pagination on or off at run time (sets <see cref="TableOptions.Pagination"/>).</summary>
    public void SetEnabled(bool enabled)
    {
        if (Table.Options.Pagination == enabled) return;
        Table.Options.Pagination = enabled;
        if (enabled) Page = 1;
        Refresh();
        Table.Invalidate(InvalidationKind.Layout);
    }

    /// <summary>Next page; false if already on the last.</summary>
    public bool NextPage() => Page < MaxPage && SetPage(Page + 1);

    /// <summary>Previous page; false if already on the first.</summary>
    public bool PreviousPage() => Page > 1 && SetPage(Page - 1);

    /// <summary>Changes the page size (Tabulator <c>setPageSize</c>); 0 shows all rows.</summary>
    public void SetPageSize(int size)
    {
        Size = Math.Max(0, size);
        Refresh();
    }

    /// <summary>Goes to the page containing a row (Tabulator <c>setPageToRow</c>).</summary>
    public bool SetPageToRow(Row row)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));
        var rows = _input;
        var i = -1;
        for (var k = 0; k < rows.Count; k++)
        {
            if (rows[k] == row) { i = k; break; }
        }

        if (i < 0 || Size <= 0) return false;
        return SetPage(i / Size + 1);
    }

    private void Refresh()
    {
        Table.RowManager.RefreshActiveData(GetRows);
        Table.RaisePageLoaded();
    }

    private List<DisplayRow> _input = new();

    private List<DisplayRow>? GetRows(List<DisplayRow> rows)
    {
        _input = rows;
        TotalRows = rows.Count;
        var dataRows = rows.OfType<Row>().ToList();
        CounterTotalRows = dataRows.Count;
        if (!IsEnabled) return null;
        if (Size <= 0)
        {
            MaxPage = 1;
            Page = 1;
            CounterPageRows = CounterTotalRows;
            CounterStartRow = CounterTotalRows > 0 ? 1 : 0;
            return null;
        }

        MaxPage = Math.Max(1, (int)Math.Ceiling(rows.Count / (double)Size));
        if (Page > MaxPage) Page = MaxPage;
        var start = (Page - 1) * Size;
        var output = rows.Skip(start).Take(Size).ToList();

        // Upstream Page.js counts only "row" type rows for the counter (actualRows / actualRowPageSize).
        var pageRows = output.OfType<Row>().ToList();
        CounterPageRows = pageRows.Count;
        CounterStartRow = pageRows.Count > 0 ? dataRows.IndexOf(pageRows[0]) + 1 : 0;
        return output;
    }

    /// <summary>Page numbers to show as buttons (centered on the current page).</summary>
    public IReadOnlyList<int> GetPageButtons()
    {
        var count = Math.Max(1, Table.Options.PaginationButtonCount);
        var min = Math.Max(1, Page - (count / 2));
        var max = Math.Min(MaxPage, min + count - 1);
        min = Math.Max(1, max - count + 1);
        return Enumerable.Range(min, max - min + 1).ToList();
    }
}
