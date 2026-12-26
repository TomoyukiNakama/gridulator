// Ported from Tabulator (MIT) src/js/modules/Persistence/Persistence.js
namespace Gridulator.Modules;

/// <summary>
/// Saves and restores sort, filters, grouping, paging and column layout (Tabulator <c>persistence</c>) as a string.
/// Upstream writes to localStorage/cookies; here <see cref="Save"/> returns a string and <see cref="Restore"/> applies one.
/// Where the string is kept (settings file, registry, database) is up to the application.
/// </summary>
public sealed class PersistenceModule : GridModule
{
    private PersistedState? _initial;

    internal PersistenceModule(GridTable table) : base(table) { }

    /// <inheritdoc />
    public override string Name => "persistence";

    /// <inheritdoc />
    public override int InitOrder => -10;

    /// <summary>The parsed <see cref="TableOptions.InitialState"/>, read once before the columns are built.</summary>
    private PersistedState? Initial =>
        _initial ??= Table.Options.InitialState is { Length: > 0 } text ? PersistedStateJson.Read(text) : null;

    /// <inheritdoc />
    internal override void Initialize()
    {
        if (Initial is { } state) ApplyToOptions(state);
    }

    /// <summary>Upstream reads persisted settings into the initial options, so the modules start from them.</summary>
    private void ApplyToOptions(PersistedState state)
    {
        var o = Table.Options;
        if (state.Sort is { } sort)
            o.InitialSort = sort.Where(s => s.Dir != SortDirection.None).Select(s => new SortSpec(s.Field, s.Dir)).ToList();
        if (state.Filter is { } filter)
            o.InitialFilter = filter.Select(f => new FilterSpec(f.Field, f.Type ?? "=", f.Value)).ToList();
        if (state.HeaderFilter is { } headers)
            o.InitialHeaderFilter = headers.ToDictionary(h => h.Field, h => h.Value, StringComparer.Ordinal);
        if (state.GroupBy is { } group)
        {
            o.GroupBy = group;
            o.GroupByFunctions = null;
        }

        if (state.PageSize is { } size) o.PaginationSize = size;
        if (state.Page is { } page) o.PaginationInitialPage = page;
    }

    /// <summary>
    /// Applies persisted column order, widths and visibility to definitions (upstream <c>mergeDefinition</c>).
    /// Columns not in the saved state keep their place after the saved ones; saved columns that no longer exist are ignored.
    /// </summary>
    internal IList<ColumnDefinition> MergeColumns(IList<ColumnDefinition> definitions) =>
        Initial?.Columns is { } saved ? Merge(definitions, saved) : definitions;

    private static List<ColumnDefinition> Merge(IList<ColumnDefinition> definitions, List<PersistedColumn> saved)
    {
        var remaining = definitions.ToList();
        var output = new List<ColumnDefinition>();
        foreach (var s in saved)
        {
            var match = remaining.FirstOrDefault(d => Matches(d, s));
            if (match is null) continue;
            remaining.Remove(match);
            var copy = match.Clone();
            copy.Visible = s.Visible;
            if (s.Width is { } w && copy.Columns is not { Count: > 0 }) copy.Width = w;
            if (copy.Columns is { Count: > 0 } children && s.Columns is { } savedChildren) copy.Columns = Merge(children, savedChildren);
            output.Add(copy);
        }

        output.AddRange(remaining);
        return output;
    }

    private static bool Matches(ColumnDefinition d, PersistedColumn s) =>
        d.Field is not null ? d.Field == s.Field : s.Field is null && d.Title == s.Title;

    /// <summary>
    /// Returns the current layout as a string (JSON) containing the requested <paramref name="parts"/>.
    /// Keep it wherever suits the application and pass it to <see cref="Restore"/> or <see cref="TableOptions.InitialState"/>.
    /// </summary>
    public string Save(PersistenceParts parts = PersistenceParts.All) => PersistedStateJson.Write(GetState(parts));

    internal PersistedState GetState(PersistenceParts parts)
    {
        bool Has(PersistenceParts p) => (parts & p) != 0;
        return new PersistedState
        {
            Sort = Has(PersistenceParts.Sort) ? Table.Sort.GetSorters().Select(s => new PersistedSort { Field = s.Field, Dir = s.Dir }).ToList() : null,
            Filter = Has(PersistenceParts.Filter)
                ? Table.Filter.GetFilters().Where(f => f.Field is not null && f.Function is null && f.AnyOf is null)
                    .Select(f => new PersistedFilter { Field = f.Field!, Type = f.Type, Value = f.Value }).ToList()
                : null,
            HeaderFilter = Has(PersistenceParts.HeaderFilter)
                ? Table.Columns.Leaves.Where(c => c.Field is not null && c.HeaderFilterValue is not null)
                    .Select(c => new PersistedFilter { Field = c.Field!, Value = c.HeaderFilterValue }).ToList()
                : null,
            GroupBy = Has(PersistenceParts.Group) && Table.Options.GroupByFunctions is not { Count: > 0 }
                ? Table.Options.GroupBy?.ToList() ?? new List<string>()
                : null,
            PageSize = Has(PersistenceParts.Page) ? Table.Pages.Size : null,
            Page = Has(PersistenceParts.Page) ? Table.Pages.Page : null,
            // Differs from upstream: the row header column (TableOptions.RowHeader) is not saved; it is made again from the option.
            Columns = Has(PersistenceParts.Columns) ? Table.Columns.DataRoots.Select(SaveColumn).ToList() : null,
        };
    }

    /// <summary>
    /// Upstream <c>parseColumns</c>: saves the current <c>column.visible</c> (not the definition) and <c>getWidth()</c>.
    /// A width that is not known yet (0: before the first layout, or a column that has never been visible) is omitted,
    /// so restoring keeps the definition width instead of shrinking the column to its minimum.
    /// </summary>
    private static PersistedColumn SaveColumn(Column c) => new()
    {
        Field = c.Field,
        Title = c.Title,
        Width = c.IsGroup || !(c.Width > 0) ? null : c.Width,
        Visible = c.Visible,
        Columns = c.IsGroup ? c.Children.Select(SaveColumn).ToList() : null,
    };

    /// <summary>
    /// Applies a string from <see cref="Save"/> to the live table. Only <paramref name="parts"/> that the string contains are
    /// changed. Columns that no longer exist are ignored; new columns keep their place after the saved ones.
    /// </summary>
    /// <exception cref="FormatException">The string is not a saved table state.</exception>
    public void Restore(string state, PersistenceParts parts = PersistenceParts.All)
    {
        if (state is null) throw new ArgumentNullException(nameof(state));
        var s = PersistedStateJson.Read(state);
        bool Has(PersistenceParts p) => (parts & p) != 0;
        Table.BlockRedraw();
        try
        {
            if (Has(PersistenceParts.Columns) && s.Columns is { } columns)
            {
                // Rebuilding the columns resets sorters and header filters; keep the ones not being restored.
                var sorters = Table.Sort.GetSorters().ToList();
                var headerValues = Table.Columns.Leaves.Where(c => c.Field is not null && c.HeaderFilterValue is not null)
                    .Select(c => (Field: c.Field!, Value: c.HeaderFilterValue)).ToList();
                Table.Columns.SetColumns(Merge(Table.Columns.DataRoots.Select(c => c.Definition).ToList(), columns));
                if (!(Has(PersistenceParts.Sort) && s.Sort is not null))
                    Table.Sort.SetSort(sorters.Where(x => Table.Columns.FindColumn(x.Field) is not null).ToList());
                if (!(Has(PersistenceParts.HeaderFilter) && s.HeaderFilter is not null))
                {
                    foreach (var h in headerValues)
                    {
                        if (Table.Columns.FindColumn(h.Field) is { } c) Table.Filter.SetHeaderFilterValue(c, h.Value);
                    }
                }
            }

            if (Has(PersistenceParts.Sort) && s.Sort is { } sort)
                Table.Sort.SetSort(sort.Select(x => new SortSpec(x.Field, x.Dir)).ToList());
            if (Has(PersistenceParts.Filter) && s.Filter is { } filter)
                Table.Filter.SetFilter(filter.Select(f => new FilterSpec(f.Field, f.Type ?? "=", f.Value)).ToList());
            if (Has(PersistenceParts.HeaderFilter) && s.HeaderFilter is { } headers)
            {
                Table.Filter.ClearHeaderFilter();
                foreach (var h in headers)
                {
                    if (Table.Columns.FindColumn(h.Field) is { } c) Table.Filter.SetHeaderFilterValue(c, h.Value);
                }
            }

            if (Has(PersistenceParts.Group) && s.GroupBy is { } group) Table.Groups.SetGroupBy(group.ToArray());
            if (Has(PersistenceParts.Page))
            {
                if (s.PageSize is { } size) Table.Pages.SetPageSize(size);
                if (s.Page is { } page) Table.Pages.SetPage(page);
            }
        }
        finally
        {
            Table.RestoreRedraw();
        }
    }
}
