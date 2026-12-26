// Ported from Tabulator (MIT) src/js/core/ColumnManager.js and modules/FrozenColumns/FrozenColumns.js
using System.ComponentModel;

namespace Gridulator;

/// <summary>Holds the table's columns.</summary>
internal sealed class ColumnManager
{
    private readonly GridTable _table;
    private readonly List<Column> _roots = new();
    private readonly List<Column> _leaves = new();

    internal ColumnManager(GridTable table) => _table = table;

    /// <summary>Top-level columns (including groups), in display order.</summary>
    public IReadOnlyList<Column> Roots => _roots;

    /// <summary>All leaf (data) columns, in display order.</summary>
    public IReadOnlyList<Column> Leaves => _leaves;

    /// <summary>Visible leaf columns, in display order (left frozen, normal, right frozen).</summary>
    public IReadOnlyList<Column> VisibleLeaves { get; private set; } = Array.Empty<Column>();

    /// <summary>The row header column (<see cref="TableOptions.RowHeader"/>), always the first root, or null.</summary>
    public Column? RowHeader { get; private set; }

    /// <summary>The top-level columns without the row header: the columns made from the user's definitions.</summary>
    public IEnumerable<Column> DataRoots => _roots.Where(c => !c.IsRowHeader);

    /// <summary>Number of header rows (depth of column groups among visible columns).</summary>
    public int HeaderDepth { get; private set; } = 1;

    /// <summary>Replaces all columns.</summary>
    public void SetColumns(IEnumerable<ColumnDefinition> definitions)
    {
        if (definitions is null) throw new ArgumentNullException(nameof(definitions));
        _roots.Clear();

        // Upstream ColumnManager.setColumns: the row header column is created first, from options.rowHeader.
        RowHeader = _table.Options.RowHeader is { } rowHeader ? new Column(_table, rowHeader, null, rowHeader: true) : null;
        if (RowHeader is not null) _roots.Add(RowHeader);
        foreach (var def in definitions) _roots.Add(Create(def, null));
        Rebuild();
        _table.OnColumnsChanged();
    }

    private Column Create(ColumnDefinition def, Column? parent)
    {
        GridWarnings.CheckColumn(def);
        var col = new Column(_table, def, parent);
        if (def.Columns is { Count: > 0 })
        {
            foreach (var child in def.Columns) col.AddChild(Create(child, col));
        }

        return col;
    }

    /// <summary>Finds a leaf column by field.</summary>
    public Column? FindColumn(string field) =>
        _leaves.FirstOrDefault(c => string.Equals(c.Field, field, StringComparison.Ordinal));

    /// <summary>Adds a column at the end, or before/after another top-level or sibling column.</summary>
    public Column AddColumn(ColumnDefinition definition, Column? relativeTo = null, bool before = false)
    {
        if (definition is null) throw new ArgumentNullException(nameof(definition));
        var parent = relativeTo?.Parent;
        var col = Create(definition, parent);
        var list = parent is null ? _roots : (List<Column>)parent.Children;

        // Upstream _addColumn: a column is never added in front of the row header.
        if (relativeTo is not null && relativeTo.IsRowHeader && before) before = false;
        if (relativeTo is null)
        {
            list.Add(col);
        }
        else
        {
            var i = list.IndexOf(relativeTo);
            list.Insert(before ? i : i + 1, col);
        }

        Rebuild();
        _table.OnColumnsChanged();
        return col;
    }

    /// <summary>Removes a column. Returns false if it was not in the table.</summary>
    public bool DeleteColumn(Column column)
    {
        if (column is null) throw new ArgumentNullException(nameof(column));
        var list = column.Parent is null ? _roots : (List<Column>)column.Parent.Children;
        if (!list.Remove(column)) return false;
        if (column == RowHeader) RowHeader = null;
        foreach (var row in _table.RowManager.Rows)
        {
            foreach (var leaf in column.GetLeaves()) row.ForgetCell(leaf);
        }

        Rebuild();
        _table.OnColumnsChanged();
        return true;
    }

    /// <summary>
    /// Moves <paramref name="from"/> next to <paramref name="to"/> (Tabulator <c>moveColumn</c>).
    /// Both must share the same parent.
    /// </summary>
    public void MoveColumn(Column from, Column to, bool after)
    {
        if (from is null) throw new ArgumentNullException(nameof(from));
        if (to is null) throw new ArgumentNullException(nameof(to));
        if (from == to) return;

        // Upstream MoveColumns never drags the row header; Gridulator also keeps other columns behind it.
        if (from.IsRowHeader) return;
        if (to.IsRowHeader) after = true;
        if (from.Parent != to.Parent) throw new InvalidOperationException("Columns must share the same parent to be moved.");
        var list = from.Parent is null ? _roots : (List<Column>)from.Parent.Children;
        list.Remove(from);
        var i = list.IndexOf(to);
        list.Insert(after ? i + 1 : i, from);
        Rebuild();
        _table.RaiseColumnMoved(from);
        _table.Invalidate(InvalidationKind.Layout);
    }

    /// <summary>Shows or hides a column (or all leaves of a group).</summary>
    public void SetVisibility(Column column, bool visible)
    {
        if (column is null) throw new ArgumentNullException(nameof(column));
        foreach (var leaf in column.GetLeaves()) leaf.Visible = visible;
        Rebuild();
        _table.RaiseColumnVisibilityChanged(column, visible);
        _table.Invalidate(InvalidationKind.Layout);
    }

    /// <summary>Sets a column width, clamped to min/max, and marks it fixed.</summary>
    public void SetWidth(Column column, double width)
    {
        if (column is null) throw new ArgumentNullException(nameof(column));
        if (column.IsGroup) return;
        column.Width = Clamp(column, width);
        column.WidthFixed = true;
        _table.RaiseColumnResized(column);
        _table.Invalidate(InvalidationKind.Layout);
    }

    internal static double Clamp(Column column, double width)
    {
        if (column.MaxWidth is { } max && width > max) width = max;
        if (width < column.MinWidth) width = column.MinWidth;
        return width;
    }

    internal void Rebuild()
    {
        _leaves.Clear();
        foreach (var r in _roots) _leaves.AddRange(r.GetLeaves());

        // Frozen columns: frozen columns before the first unfrozen column freeze left,
        // those after the last unfrozen column freeze right (Tabulator FrozenColumns).
        var rootsVisible = _roots.Where(r => r.Visible).ToList();
        var firstUnfrozen = rootsVisible.FindIndex(r => !r.Definition.Frozen);
        var lastUnfrozen = rootsVisible.FindLastIndex(r => !r.Definition.Frozen);
        foreach (var r in _roots)
        {
            var i = rootsVisible.IndexOf(r);
            FrozenSide side;
            if (!r.Definition.Frozen || i < 0) side = FrozenSide.None;
            else if (firstUnfrozen < 0 || i < firstUnfrozen) side = FrozenSide.Left;
            else if (i > lastUnfrozen) side = FrozenSide.Right;
            else side = FrozenSide.None;
            SetFrozen(r, side);
        }

        var visible = _leaves.Where(c => c.Visible).ToList();
        VisibleLeaves = visible.Where(c => c.Frozen == FrozenSide.Left)
            .Concat(visible.Where(c => c.Frozen == FrozenSide.None))
            .Concat(visible.Where(c => c.Frozen == FrozenSide.Right))
            .ToList();
        HeaderDepth = Math.Max(1, VisibleLeaves.Count == 0 ? 1 : VisibleLeaves.Max(c => c.Level) + 1);
    }

    private static void SetFrozen(Column c, FrozenSide side)
    {
        c.Frozen = side;
        foreach (var child in c.Children) SetFrozen(child, side);
    }

    /// <summary>Generates column definitions from a data object (Tabulator <c>autoColumns</c>).</summary>
    internal static List<ColumnDefinition> GenerateAutoColumns(object sample)
    {
        var defs = new List<ColumnDefinition>();
        switch (sample)
        {
            case IDictionary<string, object?> d:
                foreach (var kv in d) defs.Add(AutoDef(kv.Key, kv.Value?.GetType()));
                break;
            case IReadOnlyDictionary<string, object?> rd:
                foreach (var kv in rd) defs.Add(AutoDef(kv.Key, kv.Value?.GetType()));
                break;
            case ICustomTypeDescriptor:
                // DataRowView and other descriptor-based items: the descriptor's properties, not the CLR ones.
                return GenerateAutoColumns(TypeDescriptor.GetProperties(sample));
            default:
                foreach (var p in sample.GetType().GetProperties().Where(p => p.CanRead && p.GetIndexParameters().Length == 0))
                    defs.Add(AutoDef(p.Name, p.PropertyType));
                break;
        }

        return defs;
    }

    /// <summary>Columns from property descriptors (ITypedList, e.g. an empty DataView).</summary>
    internal static List<ColumnDefinition> GenerateAutoColumns(PropertyDescriptorCollection properties) =>
        properties.Cast<PropertyDescriptor>().Where(p => !typeof(System.Collections.IList).IsAssignableFrom(p.PropertyType) || p.PropertyType == typeof(string))
            .Select(p => AutoDef(p.Name, p.PropertyType)).ToList();

    private static ColumnDefinition AutoDef(string name, Type? type)
    {
        var def = new ColumnDefinition(name, name);
        var t = type is null ? null : Nullable.GetUnderlyingType(type) ?? type;
        if (t == typeof(bool))
        {
            def.Sorter = "boolean";
            def.Formatter = "tickCross";
            def.HozAlign = HorizontalAlign.Center;
        }
        else if (t is not null && Data.ValueConverter.IsNumericType(t))
        {
            def.Sorter = "number";
            def.HozAlign = HorizontalAlign.Right;
        }
        else if (t == typeof(DateTime) || t == typeof(DateTimeOffset))
        {
            // Gridulator addition: upstream guesses "string" for JS Date objects; typed .NET dates sort by time,
            // and show as yyyy-MM-dd (or yyyy-MM-dd HH:mm:ss when there is a time of day) instead of ISO 8601 text.
            def.Sorter = "datetime";
            def.FormatterFunction = Modules.FormatModule.AutoDateTime;
        }
        else if (t == typeof(TimeSpan))
        {
            // Gridulator addition: the "number" sorter compares TimeSpan by total milliseconds.
            def.Sorter = "number";
        }

        return def;
    }
}
