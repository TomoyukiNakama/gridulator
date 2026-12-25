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
    internal override void Initialize()
    {
        Size = Table.Options.PaginationSize;
        Page = Math.Max(1, Table.Options.PaginationInitialPage);

        // Upstream initializeCounter: an unknown counter name is warned about and no counter is shown.
        if (Table.Options.PaginationCounter is { } counter && counter != "rows" && counter != "pages")
        {
            GridWarnings.Warn($"No such page counter found: '{counter}' (PaginationCounter). No counter is shown.");
        }
    }

    private bool _initialLoad = true;

    /// <summary>
    /// Called by <see cref="GridTable.SetData"/> before the new rows are processed (upstream <c>restOnRenderBefore</c>
    /// -> <c>reset</c>, which runs when data is not rendered in position): back to page 1, except for the initial
    /// load, which keeps <see cref="TableOptions.PaginationInitialPage"/>. <see cref="GridTable.ReplaceData"/> does not call it.
    /// </summary>
    internal void ResetToFirstPage()
    {
        if (_initialLoad)
        {
            _initialLoad = false;
            return;
        }

        Page = 1;
    }

    /// <summary>
    /// Back to page 1 without raising <see cref="GridTable.PageLoaded"/> (upstream <c>reset()</c>, run by a refresh that
    /// is not rendered in position, e.g. GroupRows <c>refreshData()</c> after <c>setGroupBy</c>). The caller refreshes.
    /// </summary>
    internal void GoToFirstPageSilently()
    {
        if (IsEnabled) Page = 1;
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

    /// <summary>
    /// Changes the page size (Tabulator <c>setPageSize</c>); 0 shows all rows. Like upstream, the table then goes to
    /// page 1 and raises <see cref="GridTable.PageLoaded"/>.
    /// </summary>
    public void SetPageSize(int size)
    {
        // Upstream userSetPageSize(): setPageSize(size) then setPage(1), which triggers "pageLoaded".
        Size = Math.Max(0, size);
        Page = 1;
        Refresh();
    }

    private List<int>? _autoSizes;

    /// <summary>
    /// The choices of the page size selector (upstream <c>generatePageSizeSelectList</c>); 0 is "All". Empty when
    /// <see cref="TableOptions.PaginationSizeSelector"/> is null.
    /// </summary>
    internal IReadOnlyList<int> GetPageSizeChoices()
    {
        var option = Table.Options.PaginationSizeSelector;
        if (option is null) return Array.Empty<int>();
        if (option.Count > 0)
        {
            // An array: the listed sizes, with the current size added in front when it is not one of them.
            var list = option.Select(x => Math.Max(0, x)).ToList();
            if (!list.Contains(Size)) list.Insert(0, Size);
            return list;
        }

        // true: the page size and its 2, 3 and 4 times, kept while the current size is one of them.
        if (_autoSizes is null || !_autoSizes.Contains(Size))
        {
            var basis = Size > 0 ? Size : Math.Max(1, Table.Options.PaginationSize);
            _autoSizes = Enumerable.Range(1, 4).Select(i => basis * i).ToList();
            if (!_autoSizes.Contains(Size)) _autoSizes.Insert(0, Size);
        }

        return _autoSizes;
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
