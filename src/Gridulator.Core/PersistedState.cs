// Ported from Tabulator (MIT) src/js/modules/Persistence/Persistence.js
namespace Gridulator;

/// <summary>What to persist (Tabulator <c>persistence: { sort, filter, headerFilter, group, page, columns }</c>).</summary>
public sealed class PersistenceOptions
{
    /// <summary>Everything (upstream <c>persistence: true</c>).</summary>
    public static PersistenceOptions All => new();

    /// <summary>Sorters.</summary>
    public bool Sort { get; set; } = true;

    /// <summary>Programmatic filters (function filters are skipped, as upstream).</summary>
    public bool Filter { get; set; } = true;

    /// <summary>Header filter values.</summary>
    public bool HeaderFilter { get; set; } = true;

    /// <summary>Group-by fields.</summary>
    public bool Group { get; set; } = true;

    /// <summary>Page size and current page.</summary>
    public bool Page { get; set; } = true;

    /// <summary>Column order, widths and visibility.</summary>
    public bool Columns { get; set; } = true;
}

/// <summary>Saved table layout. Plain settable properties so any serializer can store it.</summary>
public sealed class PersistedState
{
    /// <summary>Sorters, primary last (same order as <see cref="TableOptions.InitialSort"/>).</summary>
    public List<PersistedSort>? Sort { get; set; }

    /// <summary>Programmatic filters.</summary>
    public List<PersistedFilter>? Filter { get; set; }

    /// <summary>Header filter values.</summary>
    public List<PersistedFilter>? HeaderFilter { get; set; }

    /// <summary>Group-by fields.</summary>
    public List<string>? GroupBy { get; set; }

    /// <summary>Page size.</summary>
    public int? PageSize { get; set; }

    /// <summary>Current page.</summary>
    public int? Page { get; set; }

    /// <summary>Columns in display order (groups contain their children).</summary>
    public List<PersistedColumn>? Columns { get; set; }
}

/// <summary>A saved sorter.</summary>
public sealed class PersistedSort
{
    /// <summary>Column field.</summary>
    public string Field { get; set; } = string.Empty;

    /// <summary>Direction.</summary>
    public SortDirection Dir { get; set; }
}

/// <summary>A saved filter.</summary>
public sealed class PersistedFilter
{
    /// <summary>Field.</summary>
    public string Field { get; set; } = string.Empty;

    /// <summary>Filter type ("=", "like", ...); unused for header filters.</summary>
    public string? Type { get; set; }

    /// <summary>Value.</summary>
    public object? Value { get; set; }
}

/// <summary>A saved column.</summary>
public sealed class PersistedColumn
{
    /// <summary>Field (leaf columns).</summary>
    public string? Field { get; set; }

    /// <summary>Title (identifies column groups and field-less columns).</summary>
    public string? Title { get; set; }

    /// <summary>Width in DIPs, if the column had a width.</summary>
    public double? Width { get; set; }

    /// <summary>Visibility.</summary>
    public bool Visible { get; set; } = true;

    /// <summary>Children of a column group.</summary>
    public List<PersistedColumn>? Columns { get; set; }
}
