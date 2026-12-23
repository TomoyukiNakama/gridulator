// Ported from Tabulator (MIT) src/js/modules/Persistence/Persistence.js
namespace Gridulator.Modules;

/// <summary>
/// Saves and restores sort, filters, grouping, paging and column layout (Tabulator <c>persistence</c>).
/// Upstream stores each part under its own key in localStorage/cookies; here the whole <see cref="PersistedState"/>
/// goes through <see cref="TableOptions.PersistenceReader"/> / <see cref="TableOptions.PersistenceWriter"/>.
/// </summary>
public sealed class PersistenceModule : GridModule
{
    private PersistedState? _loaded;
    private bool _loadedRead;
    private bool _restoring;

    internal PersistenceModule(GridTable table) : base(table) { }

    /// <inheritdoc />
    public override string Name => "persistence";

    /// <inheritdoc />
    public override int InitOrder => -10;

    private PersistenceOptions? Config => Table.Options.Persistence;

    private PersistedState? Loaded
    {
        get
        {
            if (!_loadedRead)
            {
                _loadedRead = true;
                if (Config is not null) _loaded = Table.Options.PersistenceReader?.Invoke(Table.Options.PersistenceId);
            }

            return _loaded;
        }
    }

    /// <inheritdoc />
    internal protected override void Initialize()
    {
        if (Config is not { } config) return;
        if (Loaded is { } state) ApplyToOptions(state, config);

        Table.DataSorted += (_, _) => Save();
        Table.DataFiltered += (_, _) => Save();
        Table.ColumnResized += (_, _) => Save();
        Table.ColumnMoved += (_, _) => Save();
        Table.ColumnVisibilityChanged += (_, _) => Save();
        Table.PageLoaded += (_, _) => Save();
    }

    /// <summary>Upstream reads persisted settings into the initial options, so the modules start from them.</summary>
    private void ApplyToOptions(PersistedState state, PersistenceOptions config)
    {
        var o = Table.Options;
        if (config.Sort && state.Sort is { } sort)
            o.InitialSort = sort.Where(s => s.Dir != SortDirection.None).Select(s => new SortSpec(s.Field, s.Dir)).ToList();
        if (config.Filter && state.Filter is { } filter)
            o.InitialFilter = filter.Select(f => new FilterSpec(f.Field, f.Type ?? "=", f.Value)).ToList();
        if (config.HeaderFilter && state.HeaderFilter is { } headers)
            o.InitialHeaderFilter = headers.ToDictionary(h => h.Field, h => h.Value, StringComparer.Ordinal);
        if (config.Group && state.GroupBy is { } group)
        {
            o.GroupBy = group;
            o.GroupByFunctions = null;
        }

        if (config.Page)
        {
            if (state.PageSize is { } size) o.PaginationSize = size;
            if (state.Page is { } page) o.PaginationInitialPage = page;
        }
    }

    /// <summary>
    /// Applies persisted column order, widths and visibility to definitions (upstream <c>mergeDefinition</c>).
    /// Columns not in the saved state keep their place after the saved ones; saved columns that no longer exist are ignored.
    /// </summary>
    internal IList<ColumnDefinition> MergeColumns(IList<ColumnDefinition> definitions)
    {
        if (Config is not { Columns: true } || Loaded?.Columns is not { } saved) return definitions;
        return Merge(definitions, saved);
    }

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

    /// <summary>Current state of the persisted parts (all parts, regardless of <see cref="TableOptions.Persistence"/>).</summary>
    public PersistedState GetState()
    {
        var state = new PersistedState
        {
            Sort = Table.Sort.GetSorters().Select(s => new PersistedSort { Field = s.Field, Dir = s.Dir }).ToList(),
            Filter = Table.Filter.GetFilters().Where(f => f.Field is not null && f.Function is null && f.AnyOf is null)
                .Select(f => new PersistedFilter { Field = f.Field!, Type = f.Type, Value = f.Value }).ToList(),
            HeaderFilter = Table.Columns.Leaves.Where(c => c.Field is not null && c.HeaderFilterValue is not null)
                .Select(c => new PersistedFilter { Field = c.Field!, Value = c.HeaderFilterValue }).ToList(),
            GroupBy = Table.Options.GroupByFunctions is { Count: > 0 } ? null : Table.Options.GroupBy?.ToList() ?? new List<string>(),
            PageSize = Table.Pages.Size,
            Page = Table.Pages.Page,
            Columns = Table.Columns.Roots.Select(Save).ToList(),
        };
        return state;
    }

    private static PersistedColumn Save(Column c) => new()
    {
        Field = c.Field,
        Title = c.Title,
        Width = c.IsGroup ? null : c.Width,
        Visible = c.Definition.Visible && (c.IsGroup || c.Visible),
        Columns = c.IsGroup ? c.Children.Select(Save).ToList() : null,
    };

    /// <summary>Applies a saved state to the live table (only the parts enabled in <paramref name="options"/>).</summary>
    public void ApplyState(PersistedState state, PersistenceOptions? options = null)
    {
        if (state is null) throw new ArgumentNullException(nameof(state));
        var config = options ?? PersistenceOptions.All;
        _restoring = true;
        Table.BlockRedraw();
        try
        {
            if (config.Columns && state.Columns is { } columns)
                Table.Columns.SetColumns(Merge(Table.Columns.Roots.Select(c => c.Definition).ToList(), columns));
            if (config.Sort && state.Sort is { } sort)
                Table.Sort.SetSort(sort.Select(s => new SortSpec(s.Field, s.Dir)).ToList());
            if (config.Filter && state.Filter is { } filter)
                Table.Filter.SetFilter(filter.Select(f => new FilterSpec(f.Field, f.Type ?? "=", f.Value)).ToList());
            if (config.HeaderFilter && state.HeaderFilter is { } headers)
            {
                Table.Filter.ClearHeaderFilter();
                foreach (var h in headers)
                {
                    if (Table.Columns.FindColumn(h.Field) is { } c) Table.Filter.SetHeaderFilterValue(c, h.Value);
                }
            }

            if (config.Group && state.GroupBy is { } group) Table.Groups.SetGroupBy(group.ToArray());
            if (config.Page)
            {
                if (state.PageSize is { } size) Table.Pages.SetPageSize(size);
                if (state.Page is { } page) Table.Pages.SetPage(page);
            }
        }
        finally
        {
            Table.RestoreRedraw();
            _restoring = false;
        }

        Save();
    }

    /// <summary>Writes the current state through <see cref="TableOptions.PersistenceWriter"/> (no-op when persistence is off).</summary>
    public void Save()
    {
        if (_restoring || !Table.IsBuilt || Config is null || Table.Options.PersistenceWriter is not { } writer) return;
        var state = GetState();
        var config = Config;
        if (!config.Sort) state.Sort = null;
        if (!config.Filter) state.Filter = null;
        if (!config.HeaderFilter) state.HeaderFilter = null;
        if (!config.Group) state.GroupBy = null;
        if (!config.Page)
        {
            state.PageSize = null;
            state.Page = null;
        }

        if (!config.Columns) state.Columns = null;
        writer(Table.Options.PersistenceId, state);
    }
}
