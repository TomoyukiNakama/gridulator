// Ported from Tabulator (MIT) src/js/modules/DataTree/DataTree.js
using System.Collections;
using Gridulator.Data;
using Gridulator.Rendering;

namespace Gridulator.Modules;

/// <summary>
/// Nested child rows (Tabulator <c>dataTree</c>). Children come from each row's <see cref="TableOptions.DataTreeChildField"/>
/// and are inserted after their parent by a display pipeline handler (priority 30: after grouping, before paging).
/// Child rows are not part of <see cref="RowManager.Rows"/>, as upstream.
/// </summary>
public sealed class DataTreeModule : GridModule
{
    /// <summary>Size of the expand/collapse control (upstream <c>.tabulator-data-tree-control</c>: 11px, 5px margin).</summary>
    internal const double ControlSize = 11;

    private const double ControlMargin = 5;
    private const double BranchWidth = 7;

    internal DataTreeModule(GridTable table) : base(table) { }

    /// <inheritdoc />
    public override string Name => "dataTree";

    /// <summary>True when <see cref="TableOptions.DataTree"/> is on.</summary>
    public bool IsEnabled => Table.Options.DataTree;

    /// <summary>A row was expanded (<c>dataTreeRowExpanded</c>).</summary>
    public event EventHandler<RowEventArgs>? RowExpanded;

    /// <summary>A row was collapsed (<c>dataTreeRowCollapsed</c>).</summary>
    public event EventHandler<RowEventArgs>? RowCollapsed;

    /// <inheritdoc />
    internal override void Initialize()
    {
        Table.RowManager.RegisterDisplayPipelineHandler(GetRows, 30);
    }

    private string ChildField => Table.Options.DataTreeChildField;

    private FieldAccessor? _accessor;

    // Upstream reads row.getData()[field] directly: no nested-field splitting.
    private FieldAccessor Accessor => _accessor is { } a && a.Field == ChildField ? a : (_accessor = new FieldAccessor(ChildField, null));

    private object? ChildValue(Row row) => Accessor.GetValue(row.Data);

    /// <summary>True if the row has a child field holding an array or object.</summary>
    public bool HasChildren(Row row)
    {
        if (row is null || !IsEnabled) return false;
        var value = ChildValue(row);
        return value is not null && value is not string && !ValueConverter.IsNumericType(value.GetType()) && value is not bool;
    }

    /// <summary>The column that shows the tree controls.</summary>
    public Column? ElementColumn
    {
        get
        {
            var leaves = Table.Columns.VisibleLeaves;
            if (Table.Options.DataTreeElementColumn is { } name && Table.Columns.FindColumn(name) is { Visible: true } named) return named;

            // Upstream uses the first visible column's field, or the row's first cell when it has none: both are the first column.
            return leaves.Count > 0 ? leaves[0] : null;
        }
    }

    private void EnsureInitialized(Row row)
    {
        if (row.TreeInitialized) return;
        row.TreeInitialized = true;
        if (HasChildren(row)) row.IsTreeExpanded = StartOpen(row);
    }

    private bool StartOpen(Row row) =>
        Table.Options.DataTreeStartExpandedFunction?.Invoke(row, row.TreeLevel) ?? Table.Options.DataTreeStartExpanded;

    /// <summary>The row's child rows (generated on first use; regenerated if the child field was replaced).</summary>
    public IReadOnlyList<Row> GetChildren(Row row)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));
        if (!HasChildren(row)) return Array.Empty<Row>();
        var source = ChildValue(row);
        if (row.TreeChildRows is null || !ReferenceEquals(source, row.TreeChildSource)) GenerateChildren(row, source!);
        return row.TreeChildRows!;
    }

    // Rows of items that are still there are kept (with their expanded state and selection); the rows of items that
    // are gone are dropped like deleted rows. Upstream rebuildTree() creates the child rows again.
    private void GenerateChildren(Row row, object source)
    {
        var items = source is IEnumerable e && source is not IDictionary<string, object?> && source is not string
            ? e.Cast<object?>().ToList()
            : new List<object?> { source };
        var previous = new Dictionary<object, Row>(ReactiveDataModule.ReferenceComparer.Instance);
        foreach (var old in row.TreeChildRows ?? new List<Row>())
        {
            if (!previous.ContainsKey(old.Data)) previous[old.Data] = old;
        }

        var children = new List<Row>(items.Count);
        foreach (var item in items)
        {
            if (item is not null && previous.TryGetValue(item, out var kept))
            {
                previous.Remove(item);
                children.Add(kept);
                continue;
            }

            var child = Table.CreateRow(item ?? new Dictionary<string, object?>());
            child.TreeLevel = row.TreeLevel + 1;
            child.TreeParent = row;
            EnsureInitialized(child);
            children.Add(child);
        }

        row.TreeChildRows = children;
        row.TreeChildSource = source;
        foreach (var gone in previous.Values) DropRow(gone);
        Table.ReactiveData.OnTreeChildrenGenerated(row, source, children);
    }

    /// <summary>A child row whose item left the child collection: removed as a deleted row is, with its descendants.</summary>
    private void DropRow(Row row)
    {
        if (row.IsDeleted) return;
        foreach (var child in row.TreeChildRows ?? new List<Row>()) DropRow(child);
        if (Table.Edit.EditingCell?.Row == row) Table.Edit.Cancel();
        Table.Selection.OnRowDeleted(row);
        Table.FrozenRows.Detach(row);
        Table.ReactiveData.OnTreeRowDropped(row);
        row.IsDeleted = true;
    }

    /// <summary>
    /// The row's child collection changed (items added, removed or replaced, or the child field set to another
    /// collection): regenerates the child rows and redraws (upstream ReactiveData.rebuildTree).
    /// </summary>
    internal void RebuildChildren(Row row, bool refresh = true)
    {
        if (row.IsDeleted) return;
        if (HasChildren(row)) GenerateChildren(row, ChildValue(row)!);
        else if (row.TreeChildRows is { } old)
        {
            // Upstream initializeRow: no child array any more = no children and closed.
            row.TreeChildRows = null;
            row.TreeChildSource = null;
            row.IsTreeExpanded = false;
            foreach (var gone in old) DropRow(gone);
            Table.ReactiveData.OnTreeChildrenGenerated(row, null, Array.Empty<Row>());
        }

        if (!refresh) return;
        Table.RowManager.RefreshActiveData(PipelineStage.Display);
        Table.RaiseDataChanged();
    }

    /// <summary>Visible descendants in display order: filtered and sorted per the options (upstream <c>getChildren</c>).</summary>
    internal List<Row> GetVisibleDescendants(Row row)
    {
        var output = new List<Row>();
        EnsureInitialized(row);
        if (!row.IsTreeExpanded) return output;
        var children = GetChildren(row).ToList();
        if (Table.Options.DataTreeFilter) children = Table.Filter.FilterList(children);
        if (Table.Options.DataTreeSort) children = Table.Sort.SortList(children);
        foreach (var child in children)
        {
            output.Add(child);
            output.AddRange(GetVisibleDescendants(child));
        }

        return output;
    }

    private List<DisplayRow>? GetRows(List<DisplayRow> rows)
    {
        if (!IsEnabled) return null;
        var output = new List<DisplayRow>(rows.Count);
        foreach (var r in rows)
        {
            output.Add(r);
            if (r is Row row && row.TreeLevel == 0 && HasChildren(row))
            {
                foreach (var child in GetVisibleDescendants(row))
                {
                    child.Group = row.Group;
                    output.Add(child);
                }
            }
        }

        return output;
    }

    /// <summary>Expands a row (Tabulator <c>treeExpand</c>).</summary>
    public void Expand(Row row) => SetExpanded(row, true);

    /// <summary>Collapses a row (Tabulator <c>treeCollapse</c>).</summary>
    public void Collapse(Row row) => SetExpanded(row, false);

    /// <summary>Toggles a row (Tabulator <c>treeToggle</c>).</summary>
    public void Toggle(Row row)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));
        EnsureInitialized(row);
        SetExpanded(row, !row.IsTreeExpanded);
    }

    private void SetExpanded(Row row, bool expanded)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));
        if (!HasChildren(row)) return;
        EnsureInitialized(row);
        if (row.IsTreeExpanded == expanded) return;
        row.IsTreeExpanded = expanded;
        Table.RowManager.RefreshActiveData(PipelineStage.Display);
        (expanded ? RowExpanded : RowCollapsed)?.Invoke(Table, new RowEventArgs(row));
    }

    /// <summary>Adds a child row (Tabulator <c>addTreeChild</c>). Creates the child field if needed.</summary>
    public Row AddChild(Row parent, object data, bool top = false)
    {
        if (parent is null) throw new ArgumentNullException(nameof(parent));
        if (data is null) throw new ArgumentNullException(nameof(data));
        var current = ChildValue(parent);
        if (current is IList { IsFixedSize: false, IsReadOnly: false } list)
        {
            using (Table.ReactiveData.Block())
            {
                if (top) list.Insert(0, data);
                else list.Add(data);
            }
        }
        else
        {
            // Upstream replaces a missing (or non-array) child field with a new array. Here the new collection
            // has the type the field needs (e.g. ObservableCollection<T>, T[] or List<T> for IList<T>).
            var copy = current is IEnumerable e and not string and not IDictionary<string, object?> ? e.Cast<object?>().ToList() : new List<object?>();
            if (top) copy.Insert(0, data);
            else copy.Add(data);
            using (Table.ReactiveData.Block()) Accessor.SetValue(parent.Data, CreateChildCollection(parent, current, copy));
        }

        EnsureInitialized(parent);
        GenerateChildren(parent, ChildValue(parent)!); // keeps the rows of the other children
        var children = parent.TreeChildRows!;
        Table.RowManager.RefreshActiveData(PipelineStage.Display);
        Table.RaiseDataChanged();
        return children[top ? 0 : children.Count - 1];
    }

    /// <summary>Removes a child row from its parent's data (called when a child row is deleted).</summary>
    internal void RemoveChild(Row child)
    {
        var parent = child.TreeParent!;
        var siblings = GetChildren(parent);
        var index = -1;
        for (var i = 0; i < siblings.Count; i++)
        {
            if (siblings[i] == child) index = i;
        }

        if (index < 0) return;
        var current = ChildValue(parent);
        int remainingCount;
        if (current is IList { IsFixedSize: false, IsReadOnly: false } list)
        {
            using (Table.ReactiveData.Block()) list.RemoveAt(index);
            remainingCount = list.Count;
        }
        else
        {
            var copy = ((IEnumerable)current!).Cast<object?>().ToList();
            copy.RemoveAt(index);
            remainingCount = copy.Count;
            if (remainingCount > 0)
            {
                using (Table.ReactiveData.Block()) Accessor.SetValue(parent.Data, CreateChildCollection(parent, current, copy));
            }
        }

        // Upstream deletes the child field when the last child goes.
        if (remainingCount == 0)
        {
            using (Table.ReactiveData.Block())
            {
                if (parent.Data is IDictionary<string, object?> dict) dict.Remove(ChildField);
                else Accessor.SetValue(parent.Data, null);
            }

            parent.IsTreeExpanded = false;
            parent.TreeChildRows = null;
            parent.TreeChildSource = null;
            Table.ReactiveData.OnTreeRowDropped(child);
            Table.ReactiveData.OnTreeChildrenGenerated(parent, null, Array.Empty<Row>());
        }
        else
        {
            parent.TreeChildRows = siblings.Where(s => s != child).ToList();
            parent.TreeChildSource = ChildValue(parent);
            Table.ReactiveData.OnTreeRowDropped(child);
            Table.ReactiveData.OnTreeChildrenGenerated(parent, parent.TreeChildSource!, parent.TreeChildRows);
        }
    }

    /// <summary>
    /// A new collection holding <paramref name="items"/> that can be stored in the parent's child field: the field's
    /// declared type when the data is a typed object, else the type of an existing array, else <c>List&lt;object?&gt;</c>.
    /// </summary>
    private object CreateChildCollection(Row parent, object? current, List<object?> items)
    {
        var type = Accessor.GetMemberType(parent.Data);
        if (type is null || type == typeof(object)) type = current is Array ? current.GetType() : null;
        return type is null ? items : CreateCollection(type, items);
    }

    /// <summary>
    /// Creates a collection of <paramref name="type"/> holding <paramref name="items"/>. Arrays become a new array;
    /// interfaces such as <c>IList&lt;T&gt;</c>, <c>ICollection&lt;T&gt;</c>, <c>IEnumerable&lt;T&gt;</c> or
    /// <c>IReadOnlyList&lt;T&gt;</c> become <c>List&lt;T&gt;</c>; concrete types such as
    /// <c>ObservableCollection&lt;T&gt;</c> are created with their parameterless constructor.
    /// </summary>
    internal static object CreateCollection(Type type, IList<object?> items)
    {
        if (type is null) throw new ArgumentNullException(nameof(type));
        if (items is null) throw new ArgumentNullException(nameof(items));
        if (type.IsArray)
        {
            var array = Array.CreateInstance(type.GetElementType()!, items.Count);
            for (var i = 0; i < items.Count; i++) array.SetValue(items[i], i);
            return array;
        }

        var elementType = ElementType(type);
        var concrete = type;
        if (type.IsInterface || type.IsAbstract)
        {
            concrete = elementType is null ? typeof(List<object>) : typeof(List<>).MakeGenericType(elementType);
            if (!type.IsAssignableFrom(concrete))
                throw new InvalidOperationException($"Cannot create a child collection of type '{type}'. Set the field to an empty collection first.");
        }

        var collection = Activator.CreateInstance(concrete)
            ?? throw new InvalidOperationException($"Cannot create a child collection of type '{type}'.");
        if (collection is IList list)
        {
            foreach (var item in items) list.Add(item);
            return collection;
        }

        var add = elementType is null ? null : typeof(ICollection<>).MakeGenericType(elementType).GetMethod(nameof(ICollection<object>.Add));
        if (add is null || !add.DeclaringType!.IsAssignableFrom(concrete))
            throw new InvalidOperationException($"Cannot add child rows to a collection of type '{type}'.");
        foreach (var item in items) add.Invoke(collection, new[] { item });
        return collection;
    }

    private static Type? ElementType(Type type)
    {
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>)) return type.GetGenericArguments()[0];
        return type.GetInterfaces()
            .Where(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            .Select(i => i.GetGenericArguments()[0])
            .FirstOrDefault();
    }

    // ---------------- geometry shared by painter and controller ----------------

    /// <summary>Horizontal space taken before the cell content of the element column (indent, branch, control).</summary>
    internal double ContentOffset(Row row)
    {
        if (row is null || !IsEnabled) return 0;
        var x = 0.0;
        if (row.TreeLevel > 0)
        {
            x += row.TreeLevel * Table.Options.DataTreeChildIndent;
            if (Table.Options.DataTreeBranchElement) x += BranchWidth + ControlMargin;
        }

        if (HasChildren(row)) x += ControlSize + ControlMargin;
        return x;
    }

    /// <summary>Where the expand/collapse control is drawn inside a cell's padded content area (empty if none).</summary>
    internal GridRect ControlRect(Row row, GridRect contentArea)
    {
        if (row is null || !IsEnabled || !HasChildren(row)) return default;
        var x = contentArea.X + ContentOffset(row) - ControlSize - ControlMargin;
        return new GridRect(Math.Round(x), Math.Round(contentArea.Y + ((contentArea.Height - ControlSize) / 2)), ControlSize, ControlSize);
    }

    /// <summary>Where the branch (└) is drawn inside a cell's padded content area (empty if none).</summary>
    internal GridRect BranchRect(Row row, GridRect contentArea)
    {
        if (row is null || !IsEnabled || row.TreeLevel == 0 || !Table.Options.DataTreeBranchElement) return default;
        var x = contentArea.X + (row.TreeLevel * Table.Options.DataTreeChildIndent);
        var mid = contentArea.Y + (contentArea.Height / 2);
        return new GridRect(Math.Round(x), Math.Round(mid - 9), BranchWidth, 9);
    }
}
