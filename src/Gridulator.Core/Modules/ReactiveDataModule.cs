// Ported from Tabulator (MIT) src/js/modules/ReactiveData/ReactiveData.js
using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Gridulator.Modules;

/// <summary>
/// Keeps the table in step with the collection it was loaded from (Tabulator <c>reactiveData</c>).
/// </summary>
/// <remarks>
/// <para>Upstream replaces the data array's push/pop/splice and each row's properties with watchers. .NET has change
/// notification interfaces for that, so this module listens to them instead:</para>
/// <list type="bullet">
/// <item><see cref="INotifyCollectionChanged"/> (ObservableCollection) and <see cref="IBindingList"/> (BindingList,
/// DataView, BindingSource): items added, removed, moved, replaced, or the whole list reset.</item>
/// <item><see cref="INotifyPropertyChanged"/> on each item (for an <see cref="IBindingList"/>, its ItemChanged instead):
/// the row is redrawn like Tabulator's <c>row.update</c> (mutators run; no re-sort or re-filter).</item>
/// </list>
/// <para>Changes made through the grid (cell edits, <see cref="GridTable.AddRow"/>, <see cref="GridTable.DeleteRow"/>,
/// undo/redo) are written to an observable source; a plain list or array is only read. Upstream does not write
/// added or deleted rows back to the array; .NET bindings are expected to.</para>
/// <para>Threads: changes to the list's structure must be made on the UI thread and throw
/// <see cref="InvalidOperationException"/> otherwise, because they are reported by index and a later replay could
/// not be matched. Item property changes from other threads are queued to the UI thread and coalesced per row.</para>
/// </remarks>
internal sealed class ReactiveDataModule : GridModule
{
    internal const string WrongThreadMessage =
        "The data shown in the grid was changed from a thread other than the UI thread. Make the change on the UI thread " +
        "(WPF: Dispatcher.Invoke, WinForms: Control.Invoke, Avalonia: Dispatcher.UIThread.Post).";

    private readonly Dictionary<object, Row> _rows = new(ReferenceComparer.Instance);
    private readonly HashSet<INotifyPropertyChanged> _watchedItems = new(ReferenceComparer.Instance);

    // Data tree: each watched child collection and the row whose children it holds (upstream watchTreeChildren).
    private readonly Dictionary<object, Row> _treeSources = new(ReferenceComparer.Instance);
    private readonly int _creationThread = Environment.CurrentManagedThreadId;
    private readonly object _pendingLock = new();
    private Dictionary<object, HashSet<string>?> _pendingItems = new(ReferenceComparer.Instance);
    private bool _pendingPosted;
    private bool _refreshDeferred;
    private IEnumerable? _source;
    private List<object>? _shadow; // IBindingList: items in list order, to resolve ItemDeleted by index
    private bool _subscribed;
    private bool _suspended;
    private int _blocked;

    internal ReactiveDataModule(GridTable table)
        : base(table)
    {
    }

    /// <inheritdoc />
    public override string Name => "reactiveData";

    private bool Enabled => Table.Options.ReactiveData;

    /// <summary>
    /// Runs an action later on the UI thread. Set by the platform control; null for a table used without one, in
    /// which case list changes are applied at once and item changes from other threads are rejected.
    /// </summary>
    internal Action<Action>? PostToUi { get; set; }

    /// <summary>True on the UI thread. Set by the platform control; defaults to the thread that created the table.</summary>
    internal Func<bool>? IsUiThread { get; set; }

    /// <summary>The watched collection, or null.</summary>
    internal IEnumerable? Source => _source;

    internal bool IsSubscribed => _subscribed;

    private bool OnUiThread => IsUiThread?.Invoke() ?? Environment.CurrentManagedThreadId == _creationThread;

    // ---------------------------------------------------------------- blocking (upstream block/unblock)

    /// <summary>Ignores notifications caused by the grid's own writes until the scope is disposed.</summary>
    internal BlockScope Block()
    {
        _blocked++;
        return new BlockScope(this);
    }

    internal readonly struct BlockScope : IDisposable
    {
        private readonly ReactiveDataModule _owner;

        public BlockScope(ReactiveDataModule owner) => _owner = owner;

        public void Dispose() => _owner._blocked--;
    }

    // ---------------------------------------------------------------- source (upstream watchData / unwatchData)

    /// <summary>Called by <see cref="GridTable.SetData"/> before the rows are created.</summary>
    internal void OnDataLoading(IEnumerable? data)
    {
        Unsubscribe();
        _rows.Clear();
        _source = Enabled ? data : null;
        Subscribe();
    }

    /// <summary>
    /// True when the watched collection can be emptied and refilled by the grid, so <see cref="GridTable.ClearData"/>
    /// and the "replace" paste change the collection instead of switching the table to a new one (a .NET binding
    /// would otherwise silently stop showing the bound collection). Upstream always switches (<c>setData([])</c>).
    /// </summary>
    internal bool CanReplaceSourceItems =>
        WritableSource is { IsFixedSize: false } && _source is not IBindingList { AllowRemove: false };

    /// <summary>
    /// Removes every item from the watched collection and forgets its rows; the collection stays watched. The caller
    /// then adds the new rows with <see cref="OnRowAdded"/> (<c>fromGrid: true</c>), which writes them to the collection.
    /// </summary>
    internal void ClearSource()
    {
        if (WritableSource is not { } list) return;
        using (Block())
        {
            try
            {
                list.Clear();
            }
            catch (Exception ex) when (ex is NotSupportedException or ArgumentException)
            {
                // A view that only removes items one by one (DataView: IList.Clear throws ArgumentException).
                for (var i = list.Count - 1; i >= 0; i--) list.RemoveAt(i);
            }
        }

        foreach (var item in _watchedItems) item.PropertyChanged -= OnItemPropertyChanged;
        _watchedItems.Clear();
        _rows.Clear();
        lock (_pendingLock) _pendingItems.Clear();
    }

    private void Subscribe()
    {
        if (_subscribed || _suspended || _source is null) return;
        switch (_source)
        {
            case IBindingList { SupportsChangeNotification: true } list:
                list.ListChanged += OnListChanged;
                _shadow = list.Cast<object?>().Where(x => x is not null).Cast<object>().ToList();
                break;
            case INotifyCollectionChanged incc:
                incc.CollectionChanged += OnCollectionChanged;
                break;
        }

        _subscribed = true;
        var inList = ListReportsItems ? new HashSet<object>(_shadow!, ReferenceComparer.Instance) : null;
        foreach (var row in _rows.Values)
        {
            if (inList is null || !inList.Contains(row.Data)) WatchItem(row.Data);
        }
    }

    /// <summary>An IBindingList reports its items' property changes itself (ListChanged/ItemChanged).</summary>
    private bool ListReportsItems => _source is IBindingList { SupportsChangeNotification: true };

    private void Unsubscribe()
    {
        if (!_subscribed) return;
        switch (_source)
        {
            case IBindingList { SupportsChangeNotification: true } list:
                list.ListChanged -= OnListChanged;
                break;
            case INotifyCollectionChanged incc:
                incc.CollectionChanged -= OnCollectionChanged;
                break;
        }

        foreach (var item in _watchedItems) item.PropertyChanged -= OnItemPropertyChanged;
        _watchedItems.Clear();
        foreach (var tree in _treeSources.Keys.ToList()) UnwatchTreeSource(tree);
        _shadow = null;
        _subscribed = false;
        lock (_pendingLock) _pendingItems.Clear();
    }

    /// <summary>
    /// Stops listening to the source and its items (control unloaded or disposed) so the source does not keep the
    /// table alive. <see cref="Resume"/> listens again and catches up with changes made in between.
    /// </summary>
    internal void Suspend()
    {
        Flush();
        Unsubscribe();
        _suspended = true;
    }

    /// <summary>Listens to the source again after <see cref="Suspend"/> and applies what changed meanwhile.</summary>
    internal void Resume()
    {
        if (!_suspended) return;
        _suspended = false;
        if (_source is null) return;
        Subscribe();
        using (Block()) Resync();
        RewatchTrees();
        Flush();
    }

    // ---------------------------------------------------------------- rows (upstream watchRow / unwatchRow)

    /// <summary>A top-level row was created from the source or added through the grid.</summary>
    /// <remarks>While blocked, the add comes from this module reacting to the source, so the item is in the source.</remarks>
    internal void OnRowAdded(Row row, bool fromGrid)
    {
        if (_source is null) return;
        _rows[row.Data] = row;
        var inList = !fromGrid || _blocked > 0 || WriteBackAdd(row);
        if (!(ListReportsItems && inList)) WatchItem(row.Data);
    }

    /// <summary>A top-level row left the table.</summary>
    internal void OnRowRemoved(Row row, bool fromGrid)
    {
        if (_source is null) return;
        if (_rows.TryGetValue(row.Data, out var r) && r == row) _rows.Remove(row.Data);
        if (row.Data is INotifyPropertyChanged npc && _watchedItems.Remove(npc)) npc.PropertyChanged -= OnItemPropertyChanged;
        if (fromGrid && _blocked == 0) WriteBackRemove(row);
    }

    private void WatchItem(object data)
    {
        if (!_subscribed || data is not INotifyPropertyChanged npc) return;
        if (_watchedItems.Add(npc)) npc.PropertyChanged += OnItemPropertyChanged;
    }

    // ---------------------------------------------------------------- data tree (upstream watchTreeChildren)

    // Upstream replaces push/unshift/shift/pop/splice of each row's child array and watches the child rows' data
    // like the top-level rows. Here the child collection's change notifications (ObservableCollection, BindingList)
    // rebuild the row's children, and the child items' property changes redraw their rows.

    /// <summary>The child rows of <paramref name="parent"/> were (re)generated from <paramref name="source"/> (null: none).</summary>
    internal void OnTreeChildrenGenerated(Row parent, object? source, IReadOnlyList<Row> children)
    {
        if (_source is null || !Table.Options.DataTree) return;
        foreach (var watched in _treeSources.Where(kv => kv.Value == parent && !ReferenceEquals(kv.Key, source)).Select(kv => kv.Key).ToList())
            UnwatchTreeSource(watched);
        if (source is not null && _subscribed && !_treeSources.ContainsKey(source) && WatchTreeSource(source)) _treeSources[source] = parent;
        var listReportsItems = source is IBindingList { SupportsChangeNotification: true };
        foreach (var child in children)
        {
            _rows[child.Data] = child;
            if (!listReportsItems) WatchItem(child.Data);
        }
    }

    /// <summary>A child row left its parent (deleted, or its item left the child collection).</summary>
    internal void OnTreeRowDropped(Row row)
    {
        if (_source is null) return;
        if (_rows.TryGetValue(row.Data, out var r) && r == row) _rows.Remove(row.Data);
        if (row.Data is INotifyPropertyChanged npc && _watchedItems.Remove(npc)) npc.PropertyChanged -= OnItemPropertyChanged;
        foreach (var watched in _treeSources.Where(kv => kv.Value == row).Select(kv => kv.Key).ToList()) UnwatchTreeSource(watched);
    }

    private bool WatchTreeSource(object source)
    {
        switch (source)
        {
            case IBindingList { SupportsChangeNotification: true } list:
                list.ListChanged += OnTreeListChanged;
                return true;
            case INotifyCollectionChanged incc:
                incc.CollectionChanged += OnTreeCollectionChanged;
                return true;
            default:
                return false;
        }
    }

    private void UnwatchTreeSource(object source)
    {
        switch (source)
        {
            case IBindingList { SupportsChangeNotification: true } list:
                list.ListChanged -= OnTreeListChanged;
                break;
            case INotifyCollectionChanged incc:
                incc.CollectionChanged -= OnTreeCollectionChanged;
                break;
        }

        _treeSources.Remove(source);
    }

    private void OnTreeCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => OnTreeSourceChanged(sender);

    private void OnTreeListChanged(object? sender, ListChangedEventArgs e)
    {
        if (e.ListChangedType == ListChangedType.ItemChanged)
        {
            // A BindingList reports its items' property changes itself.
            if (_blocked > 0 || sender is null || !_treeSources.TryGetValue(sender, out var parent)) return;
            if (parent.TreeChildRows is { } rows && e.NewIndex >= 0 && e.NewIndex < rows.Count)
                OnItemChanged(rows[e.NewIndex].Data, e.PropertyDescriptor?.Name);
            return;
        }

        if (e.ListChangedType is ListChangedType.PropertyDescriptorAdded or ListChangedType.PropertyDescriptorDeleted or ListChangedType.PropertyDescriptorChanged) return;
        OnTreeSourceChanged(sender);
    }

    private void OnTreeSourceChanged(object? sender)
    {
        if (_blocked > 0 || !_subscribed || sender is null || !_treeSources.TryGetValue(sender, out var parent)) return;
        EnsureUiThread();
        Table.DataTree.RebuildChildren(parent);
    }

    // After Resume: watch the child collections again and catch up with what changed while not listening.
    private void RewatchTrees()
    {
        if (!Table.Options.DataTree) return;
        var any = false;
        foreach (var row in Table.RowManager.Rows.ToList()) any |= Rewatch(row);
        if (any) Table.RowManager.RefreshActiveData(PipelineStage.Display);

        bool Rewatch(Row row)
        {
            if (row.TreeChildRows is null) return false;
            Table.DataTree.RebuildChildren(row, refresh: false);
            foreach (var child in row.TreeChildRows ?? new List<Row>()) Rewatch(child);
            return true;
        }
    }

    // ---------------------------------------------------------------- grid -> source

    private IList? WritableSource =>
        _source is IList list && (_source is INotifyCollectionChanged || _source is IBindingList { SupportsChangeNotification: true }) && !list.IsReadOnly
            ? list
            : null;

    /// <summary>Adds a row created through the grid to the source. Returns true if the item is now in the source.</summary>
    private bool WriteBackAdd(Row row)
    {
        if (WritableSource is not { } list) return false;
        if (IndexOf(list, row.Data) >= 0) return true;
        using (Block())
        {
            // Insert before the next row (in load order) that is in the source, so the source keeps the grid's order.
            var rows = Table.RowManager.Rows;
            var index = list.Count;
            for (var i = rows.IndexOf(row) + 1; i < rows.Count; i++)
            {
                var at = IndexOf(list, rows[i].Data);
                if (at >= 0)
                {
                    index = at;
                    break;
                }
            }

            try
            {
                if (list.IsFixedSize) throw new NotSupportedException();
                list.Insert(index, row.Data);
                return true;
            }
            catch (Exception ex) when (ex is NotSupportedException or ArgumentException or InvalidCastException)
            {
                return AddNewInto(list, row);
            }
        }
    }

    /// <summary>A DataView (or any list that only creates its own items): AddNew, copy the values, and adopt the new item.</summary>
    private bool AddNewInto(IList list, Row row)
    {
        if (list is not IBindingList { AllowNew: true } binding) return false; // the row stays in the grid only
        var old = row.Data;
        var item = binding.AddNew();
        if (item is null) return false;
        foreach (var column in Table.Columns.Leaves)
        {
            if (column.Accessor is null || !column.Accessor.HasValue(old)) continue;
            try
            {
                column.SetFieldValue(item, column.GetFieldValue(old));
            }
            catch (Exception ex) when (ex is FormatException or InvalidOperationException or ArgumentException or InvalidCastException)
            {
                // Leave the column's default value.
            }
        }

        (item as IEditableObject)?.EndEdit();
        (binding as ICancelAddNew)?.EndNew(list.IndexOf(item));
        _rows.Remove(old);
        row.Data = item;
        _rows[item] = row;
        return true;
    }

    private void WriteBackRemove(Row row)
    {
        if (WritableSource is not { } list) return;
        var index = IndexOf(list, row.Data);
        if (index < 0) return;
        using (Block())
        {
            try
            {
                list.RemoveAt(index);
            }
            catch (NotSupportedException)
            {
                // A read-only view: the row only leaves the grid.
            }
        }
    }

    private static int IndexOf(IList list, object item)
    {
        for (var i = 0; i < list.Count; i++)
        {
            if (ReferenceEquals(list[i], item)) return i;
        }

        return -1;
    }

    // ---------------------------------------------------------------- source -> grid: list structure

    private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (_blocked > 0 || !_subscribed) return;
        EnsureUiThread();
        using (Block())
        {
            DeferRefresh();
            switch (e.Action)
            {
                case NotifyCollectionChangedAction.Add:
                    InsertItems(e.NewItems, e.NewStartingIndex);
                    break;
                case NotifyCollectionChangedAction.Remove:
                    RemoveItems(e.OldItems);
                    break;
                case NotifyCollectionChangedAction.Replace:
                    ReplaceItems(e.OldItems, e.NewItems, e.NewStartingIndex);
                    break;
                case NotifyCollectionChangedAction.Move:
                    MoveItems(e.NewItems ?? e.OldItems, e.NewStartingIndex);
                    break;
                default:
                    Resync();
                    break;
            }
        }
    }

    private void OnListChanged(object? sender, ListChangedEventArgs e)
    {
        var list = (IList)sender!;

        // The shadow copy follows every change, including the grid's own, so deletions can be resolved by index.
        object? removed = null;
        if (_shadow is { } shadow)
        {
            switch (e.ListChangedType)
            {
                case ListChangedType.ItemAdded when e.NewIndex >= 0 && e.NewIndex <= shadow.Count && list[e.NewIndex] is { } added:
                    shadow.Insert(e.NewIndex, added);
                    break;
                case ListChangedType.ItemDeleted when e.NewIndex >= 0 && e.NewIndex < shadow.Count:
                    removed = shadow[e.NewIndex];
                    shadow.RemoveAt(e.NewIndex);
                    break;
                case ListChangedType.ItemMoved when e.OldIndex >= 0 && e.OldIndex < shadow.Count:
                    var moved = shadow[e.OldIndex];
                    shadow.RemoveAt(e.OldIndex);
                    shadow.Insert(Math.Min(e.NewIndex, shadow.Count), moved);
                    break;
                case ListChangedType.ItemChanged when e.NewIndex >= 0 && e.NewIndex < shadow.Count && !ReferenceEquals(shadow[e.NewIndex], list[e.NewIndex]):
                    removed = shadow[e.NewIndex];
                    shadow[e.NewIndex] = list[e.NewIndex]!;
                    break;
                case ListChangedType.Reset:
                case ListChangedType.PropertyDescriptorAdded:
                case ListChangedType.PropertyDescriptorChanged:
                case ListChangedType.PropertyDescriptorDeleted:
                    _shadow = list.Cast<object?>().Where(x => x is not null).Cast<object>().ToList();
                    break;
            }
        }

        if (_blocked > 0 || !_subscribed) return;
        if (e.ListChangedType == ListChangedType.ItemChanged && removed is null && e.NewIndex >= 0 && e.NewIndex < list.Count)
        {
            // A property of an item: same rules as INotifyPropertyChanged.
            if (list[e.NewIndex] is { } item) OnItemChanged(item, e.PropertyDescriptor?.Name);
            return;
        }

        EnsureUiThread();
        using (Block())
        {
            DeferRefresh();
            switch (e.ListChangedType)
            {
                case ListChangedType.ItemAdded when e.NewIndex >= 0 && e.NewIndex < list.Count:
                    InsertItems(new[] { list[e.NewIndex] }, e.NewIndex);
                    break;
                case ListChangedType.ItemDeleted when removed is not null:
                    RemoveItems(new[] { removed });
                    break;
                case ListChangedType.ItemMoved when e.NewIndex >= 0 && e.NewIndex < list.Count:
                    MoveItems(new[] { list[e.NewIndex] }, e.NewIndex);
                    break;
                case ListChangedType.ItemChanged when removed is not null:
                    ReplaceItems(new[] { removed }, new[] { list[e.NewIndex] }, e.NewIndex);
                    break;
                case ListChangedType.Reset:
                case ListChangedType.PropertyDescriptorAdded:
                case ListChangedType.PropertyDescriptorChanged:
                case ListChangedType.PropertyDescriptorDeleted:
                    Resync();
                    break;
            }
        }
    }

    private void EnsureUiThread()
    {
        if (OnUiThread) return;

        // Catch up once the UI thread is free, then report the mistake to the code that changed the list.
        PostToUi?.Invoke(() =>
        {
            if (!_subscribed) return;
            using (Block())
            {
                DeferRefresh();
                Resync();
            }

            Flush();
        });
        throw new InvalidOperationException(WrongThreadMessage);
    }

    /// <summary>Source items starting at <paramref name="sourceIndex"/> were inserted (upstream push/unshift/splice).</summary>
    private void InsertItems(IList? items, int sourceIndex)
    {
        if (items is null) return;
        var anchor = sourceIndex >= 0 ? NextRowInSource(sourceIndex + items.Count) : null;
        foreach (var item in items)
        {
            if (item is null || _rows.ContainsKey(item)) continue;
            if (anchor is not null) Table.AddRowInternal(item, top: true, relativeTo: anchor, recordHistory: false);
            else Table.AddRowInternal(item, top: false, relativeTo: null, recordHistory: false);
        }
    }

    /// <summary>The row of the first source item at or after <paramref name="sourceIndex"/>, to insert before.</summary>
    private Row? NextRowInSource(int sourceIndex)
    {
        if (_source is not IList list) return null;
        for (var i = sourceIndex; i < list.Count; i++)
        {
            if (list[i] is { } item && _rows.TryGetValue(item, out var row) && !row.IsDeleted) return row;
        }

        return null;
    }

    private void RemoveItems(IList? items)
    {
        if (items is null) return;
        foreach (var item in items)
        {
            if (item is not null && _rows.TryGetValue(item, out var row)) Table.DeleteRowInternal(row, recordHistory: false);
        }
    }

    private void ReplaceItems(IList? oldItems, IList? newItems, int sourceIndex)
    {
        RemoveItems(oldItems);
        InsertItems(newItems, sourceIndex);
    }

    private void MoveItems(IList? items, int newIndex)
    {
        if (items is null) return;
        var rows = Table.RowManager.Rows;
        var moving = items.Cast<object?>().Where(x => x is not null && _rows.ContainsKey(x)).Select(x => _rows[x!]).ToList();
        foreach (var row in moving) rows.Remove(row);
        var anchor = newIndex >= 0 ? NextRowInSource(newIndex + items.Count) : null;
        var at = anchor is null ? rows.Count : rows.IndexOf(anchor);
        rows.InsertRange(at < 0 ? rows.Count : at, moving);
        Table.RowManager.RefreshActiveData();
        Table.RaiseDataChanged();
    }

    /// <summary>Makes the rows match the source again (Reset): keeps rows whose item is still there, in source order.</summary>
    private void Resync()
    {
        if (_source is null) return;
        var items = _source.Cast<object?>().Where(x => x is not null).Cast<object>().ToList();
        var present = new HashSet<object>(items, ReferenceComparer.Instance);
        foreach (var row in Table.RowManager.Rows.Where(r => !present.Contains(r.Data) && _rows.ContainsKey(r.Data)).ToList())
        {
            Table.DeleteRowInternal(row, recordHistory: false);
        }

        foreach (var item in items)
        {
            if (!_rows.ContainsKey(item)) Table.AddRowInternal(item, top: false, relativeTo: null, recordHistory: false);
        }

        // Source order first; rows that exist only in the grid keep their place at the end.
        var rows = Table.RowManager.Rows;
        var ordered = items.Select(i => _rows[i]).Concat(rows.Where(r => !present.Contains(r.Data))).ToList();
        if (!ordered.SequenceEqual(rows))
        {
            rows.Clear();
            rows.AddRange(ordered);
            Table.RowManager.RefreshActiveData();
        }

        Table.RaiseDataChanged();
    }

    /// <summary>
    /// Several list changes usually arrive together (an ObservableCollection filled in a loop). Rerunning the sort and
    /// filter pipeline for each would be quadratic, so the refresh waits for the UI thread's next turn. Reads through
    /// the table's API flush first.
    /// </summary>
    private void DeferRefresh()
    {
        if (_refreshDeferred || PostToUi is not { } post) return;
        _refreshDeferred = true;
        Table.RowManager.BlockRedraw();
        post(Flush);
    }

    /// <summary>Applies deferred list changes and queued item changes now.</summary>
    internal void Flush()
    {
        if (_refreshDeferred)
        {
            _refreshDeferred = false;
            Table.RowManager.RestoreRedraw();
        }

        ApplyPendingItems();
    }

    // ---------------------------------------------------------------- source -> grid: item properties (upstream watchKey)

    private void OnItemPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is null || _blocked > 0) return;
        OnItemChanged(sender, e.PropertyName);
    }

    private void OnItemChanged(object item, string? property)
    {
        if (OnUiThread)
        {
            if (_rows.TryGetValue(item, out var row)) RefreshRow(row, property is null || property.Length == 0 ? null : new[] { property });
            return;
        }

        if (PostToUi is not { } post) throw new InvalidOperationException(WrongThreadMessage);
        bool postNow;
        lock (_pendingLock)
        {
            // Coalesce: one refresh per row, with the union of the changed properties (null = all).
            if (!_pendingItems.TryGetValue(item, out var set)) _pendingItems[item] = set = property is null || property.Length == 0 ? null : new HashSet<string>(StringComparer.Ordinal);
            if (set is not null)
            {
                if (property is null || property.Length == 0) _pendingItems[item] = null;
                else set.Add(property);
            }

            postNow = !_pendingPosted;
            _pendingPosted = true;
        }

        if (postNow) post(Flush);
    }

    private void ApplyPendingItems()
    {
        Dictionary<object, HashSet<string>?> pending;
        lock (_pendingLock)
        {
            if (_pendingItems.Count == 0)
            {
                _pendingPosted = false;
                return;
            }

            pending = _pendingItems;
            _pendingItems = new Dictionary<object, HashSet<string>?>(ReferenceComparer.Instance);
            _pendingPosted = false;
        }

        if (!_subscribed) return;
        foreach (var kv in pending)
        {
            if (_rows.TryGetValue(kv.Key, out var row)) RefreshRow(row, kv.Value);
        }
    }

    /// <summary>
    /// A source item changed (upstream <c>row.updateData</c>): applies data mutators, recalculates, redraws. Like
    /// upstream, the row is not re-sorted or re-filtered.
    /// </summary>
    private void RefreshRow(Row row, ICollection<string>? properties)
    {
        if (row.IsDeleted) return;
        using (Block())
        {
            foreach (var column in Table.Columns.Leaves)
            {
                if (column.Field is null || column.Definition.Mutator is null) continue;
                if (properties is not null && !properties.Contains(column.Field)) continue;
                var value = column.GetFieldValue(row.Data);
                var mutated = Table.Mutator.MutateValue(column, value, row.Data, "data", null);
                if (!Equals(mutated, value)) column.SetFieldValue(row.Data, mutated);
            }
        }

        Table.OnRowRefreshedFromSource(row);

        // The child field itself was set to another collection (or to null): the children follow.
        if (Table.Options.DataTree && (properties is null || properties.Contains(Table.Options.DataTreeChildField))
            && (row.TreeChildRows is not null || Table.DataTree.HasChildren(row)))
        {
            Table.DataTree.RebuildChildren(row);
        }
    }

    /// <summary>Compares by reference: two equal records are still two rows.</summary>
    internal sealed class ReferenceComparer : IEqualityComparer<object>, IEqualityComparer<INotifyPropertyChanged>
    {
        public static readonly ReferenceComparer Instance = new();

        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y);

        public int GetHashCode(object obj) => RuntimeHelpers.GetHashCode(obj);

        public bool Equals(INotifyPropertyChanged? x, INotifyPropertyChanged? y) => ReferenceEquals(x, y);

        public int GetHashCode(INotifyPropertyChanged obj) => RuntimeHelpers.GetHashCode(obj);
    }
}
