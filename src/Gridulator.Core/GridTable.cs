// Ported from Tabulator (MIT) src/js/core/Tabulator.js and RowManager.js (data API).
using System.Collections;
using System.ComponentModel;
using Gridulator.Data;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator;

/// <summary>
/// The platform-independent table (Tabulator's <c>Tabulator</c> object). Platform controls
/// own one instance and draw it; all logic lives here and in its modules.
/// </summary>
public sealed class GridTable
{
    private readonly List<GridModule> _modules = new();
    private int _invalidateBlock;
    private InvalidationKind _pendingInvalidation;

    /// <summary>Creates a table and loads <see cref="TableOptions.Columns"/> and <see cref="TableOptions.Data"/>.</summary>
    public GridTable(TableOptions? options = null)
    {
        Options = options ?? new TableOptions();
        IndexAccessor = new FieldAccessor(Options.Index, Options.NestedFieldSeparator);
        Columns = new ColumnManager(this);
        RowManager = new RowManager(this);

        // Modules (order of construction = pipeline registration; priorities decide run order).
        Localize = Add(new LocalizeModule(this));
        Persistence = Add(new PersistenceModule(this));
        Mutator = Add(new MutatorModule(this));
        Filter = Add(new FilterModule(this));
        Sort = Add(new SortModule(this));
        Groups = Add(new GroupRowsModule(this));
        DataTree = Add(new DataTreeModule(this));
        Pages = Add(new PageModule(this));
        Format = Add(new FormatModule(this));
        Selection = Add(new SelectRowModule(this));
        Validate = Add(new ValidateModule(this));
        Edit = Add(new EditModule(this));
        History = Add(new HistoryModule(this));
        Calcs = Add(new ColumnCalcsModule(this));
        Clipboard = Add(new ClipboardModule(this));
        Export = Add(new ExportModule(this));
        ReactiveData = Add(new ReactiveDataModule(this));

        _invalidateBlock++;
        try
        {
            // Persistence (upstream initOrder -10) rewrites the column definitions before they are built.
            Columns.SetColumns(Persistence.MergeColumns(Options.Columns));
            foreach (var m in _modules.OrderBy(m => m.InitOrder)) m.Initialize();
            SetData(Options.Data);
        }
        finally
        {
            _invalidateBlock--;
            _pendingInvalidation = InvalidationKind.None;
        }

        IsBuilt = true;
    }

    private T Add<T>(T module) where T : GridModule
    {
        _modules.Add(module);
        return module;
    }

    /// <summary>The options the table was created with.</summary>
    public TableOptions Options { get; }

    /// <summary>The columns.</summary>
    internal ColumnManager Columns { get; }

    /// <summary>The rows and pipelines.</summary>
    internal RowManager RowManager { get; }

    /// <summary>Visual theme shared by every platform.</summary>
    public GridTheme Theme
    {
        get => _theme;
        set
        {
            _theme = value ?? throw new ArgumentNullException(nameof(value));
            Invalidate(InvalidationKind.Layout | InvalidationKind.ColumnLayout);
        }
    }

    private GridTheme _theme = GridTheme.Default;

    /// <summary>Text measurer; set by the platform control.</summary>
    internal ITextMeasurer TextMeasurer
    {
        get => _measurer;
        set => _measurer = value ?? ApproximateTextMeasurer.Instance;
    }

    private ITextMeasurer _measurer = ApproximateTextMeasurer.Instance;

    /// <summary>True after construction finished.</summary>
    internal bool IsBuilt { get; }

    internal FieldAccessor IndexAccessor { get; }

    // ---- modules ----

    /// <summary>Localization.</summary>
    public LocalizeModule Localize { get; }

    /// <summary>Mutators and accessors.</summary>
    public MutatorModule Mutator { get; }

    /// <summary>Filtering.</summary>
    public FilterModule Filter { get; }

    /// <summary>Sorting.</summary>
    public SortModule Sort { get; }

    /// <summary>Row grouping.</summary>
    public GroupRowsModule Groups { get; }

    /// <summary>Saving and restoring the table layout.</summary>
    public PersistenceModule Persistence { get; }

    /// <summary>Nested child rows.</summary>
    public DataTreeModule DataTree { get; }

    /// <summary>Pagination.</summary>
    public PageModule Pages { get; }

    /// <summary>Cell formatting.</summary>
    public FormatModule Format { get; }

    /// <summary>Row selection.</summary>
    public SelectRowModule Selection { get; }

    /// <summary>Validation.</summary>
    public ValidateModule Validate { get; }

    /// <summary>Editing.</summary>
    public EditModule Edit { get; }

    /// <summary>Undo/redo.</summary>
    public HistoryModule History { get; }

    /// <summary>Column calculations.</summary>
    public ColumnCalcsModule Calcs { get; }

    /// <summary>Clipboard text conversion.</summary>
    public ClipboardModule Clipboard { get; }

    /// <summary>CSV/JSON export.</summary>
    public ExportModule Export { get; }

    /// <summary>Follows the source collection's change notifications (<see cref="TableOptions.ReactiveData"/>).</summary>
    internal ReactiveDataModule ReactiveData { get; }

    // ---- events ----

    /// <summary>Something needs to be redrawn or re-laid out.</summary>
    internal event EventHandler<InvalidatedEventArgs>? Invalidated;

    /// <summary>Data was loaded with <see cref="SetData"/>.</summary>
    public event EventHandler? DataLoaded;

    /// <summary>Any data change (load, add, update, delete, edit).</summary>
    public event EventHandler? DataChanged;

    /// <summary>Data was sorted.</summary>
    public event EventHandler<DataSortedEventArgs>? DataSorted;

    /// <summary>Data was filtered.</summary>
    public event EventHandler<DataFilteredEventArgs>? DataFiltered;

    /// <summary>A row was added.</summary>
    public event EventHandler<RowEventArgs>? RowAdded;

    /// <summary>A row was deleted.</summary>
    public event EventHandler<RowEventArgs>? RowDeleted;

    /// <summary>A row was updated via <see cref="UpdateRow"/>.</summary>
    public event EventHandler<RowEventArgs>? RowUpdated;

    /// <summary>A cell value changed (any source).</summary>
    public event EventHandler<CellValueChangedEventArgs>? CellValueChanged;

    /// <summary>A user edit was committed (Tabulator <c>cellEdited</c>).</summary>
    public event EventHandler<CellValueChangedEventArgs>? CellEdited;

    /// <summary>Validation failed for an edit.</summary>
    public event EventHandler<ValidationFailedEventArgs>? ValidationFailed;

    /// <summary>Row selection changed.</summary>
    public event EventHandler<RowSelectionChangedEventArgs>? RowSelectionChanged;

    /// <summary>A column was resized.</summary>
    public event EventHandler<ColumnEventArgs>? ColumnResized;

    /// <summary>A column was moved.</summary>
    public event EventHandler<ColumnEventArgs>? ColumnMoved;

    /// <summary>A column was shown or hidden.</summary>
    public event EventHandler<ColumnEventArgs>? ColumnVisibilityChanged;

    /// <summary>A group was expanded or collapsed.</summary>
    public event EventHandler<GroupEventArgs>? GroupVisibilityChanged;

    /// <summary>The page changed.</summary>
    public event EventHandler? PageLoaded;

    /// <summary>A cell was clicked (Tabulator <c>cellClick</c>).</summary>
    public event EventHandler<Input.CellClickEventArgs>? CellClick;

    /// <summary>A cell was double-clicked (Tabulator <c>cellDblClick</c>).</summary>
    public event EventHandler<Input.CellClickEventArgs>? CellDoubleClick;

    /// <summary>A column header was clicked (Tabulator <c>headerClick</c>).</summary>
    public event EventHandler<Input.HeaderClickEventArgs>? HeaderClick;

    internal void RaiseCellClick(Input.CellClickEventArgs e) => CellClick?.Invoke(this, e);

    internal void RaiseCellDoubleClick(Input.CellClickEventArgs e) => CellDoubleClick?.Invoke(this, e);

    internal void RaiseHeaderClick(Input.HeaderClickEventArgs e) => HeaderClick?.Invoke(this, e);

    // internal hooks for modules
    internal event Action? DataLoadingInternal;
    internal event Action<Row>? RowDeletingInternal;
    internal event Action<Row>? RowAddedInternal;
    internal event Action<CellValueChangedEventArgs>? CellValueChangedInternal;

    // ---- data API ----

    /// <summary>Replaces all data (Tabulator <c>setData</c>).</summary>
    public void SetData(IEnumerable? data)
    {
        DataLoadingInternal?.Invoke();
        ReactiveData.Flush();
        foreach (var r in RowManager.Rows) r.IsDeleted = true;
        RowManager.Rows.Clear();
        ReactiveData.OnDataLoading(data);
        var items = data?.Cast<object?>().Where(x => x is not null).Cast<object>().ToList() ?? new List<object>();

        if (Options.AutoColumns && Columns.Leaves.Count == 0)
        {
            if (items.Count > 0) Columns.SetColumns(ColumnManager.GenerateAutoColumns(items[0]));
            else if (data is ITypedList typed) Columns.SetColumns(ColumnManager.GenerateAutoColumns(typed.GetItemProperties(null)));
        }

        foreach (var item in items)
        {
            var row = CreateRow(item);
            RowManager.Rows.Add(row);
            ReactiveData.OnRowAdded(row, fromGrid: false);
        }

        RowManager.ResetPipelineCache();
        RowManager.RefreshActiveData();
        Invalidate(Options.LayoutColumnsOnNewData ? InvalidationKind.ColumnLayout | InvalidationKind.Layout : InvalidationKind.Rows);
        if (IsBuilt || DataLoaded is not null) DataLoaded?.Invoke(this, EventArgs.Empty);
        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Removes all rows (Tabulator <c>clearData</c>).</summary>
    public void ClearData() => SetData(null);

    internal Row CreateRow(object data)
    {
        var row = new Row(this, data);
        Mutator.MutateRow(row, "data");
        return row;
    }

    /// <summary>Adds a row (Tabulator <c>addRow</c>).</summary>
    /// <param name="data">The row data.</param>
    /// <param name="top">Insert at the top; null uses <see cref="TableOptions.AddRowPos"/>.</param>
    /// <param name="relativeTo">Insert next to this row instead of at an end.</param>
    public Row AddRow(object data, bool? top = null, Row? relativeTo = null) =>
        AddRowInternal(data, top, relativeTo, recordHistory: true);

    internal Row AddRowInternal(object data, bool? top, Row? relativeTo, bool recordHistory, int? exactIndex = null)
    {
        if (data is null) throw new ArgumentNullException(nameof(data));
        var row = CreateRow(data);
        var atTop = top ?? Options.AddRowPos == AddRowPosition.Top;
        var rows = RowManager.Rows;
        if (exactIndex is { } ix)
        {
            rows.Insert(Math.Max(0, Math.Min(ix, rows.Count)), row);
        }
        else if (relativeTo is not null && rows.IndexOf(relativeTo) is var ri && ri >= 0)
        {
            rows.Insert(atTop ? ri : ri + 1, row);
        }
        else if (atTop)
        {
            rows.Insert(0, row);
        }
        else
        {
            rows.Add(row);
        }

        ReactiveData.OnRowAdded(row, fromGrid: true);
        RowManager.RefreshActiveData();
        if (recordHistory) RowAddedInternal?.Invoke(row);
        RowAdded?.Invoke(this, new RowEventArgs(row));
        DataChanged?.Invoke(this, EventArgs.Empty);
        return row;
    }

    /// <summary>Adds several rows (Tabulator <c>addData</c>).</summary>
    public IReadOnlyList<Row> AddData(IEnumerable data, bool? top = null)
    {
        if (data is null) throw new ArgumentNullException(nameof(data));
        var added = new List<Row>();
        RowManager.BlockRedraw();
        try
        {
            var items = data.Cast<object?>().Where(x => x is not null).Cast<object>().ToList();

            // When adding to the top, insert in reverse so the given order is kept.
            if (top ?? Options.AddRowPos == AddRowPosition.Top) items.Reverse();
            foreach (var item in items) added.Add(AddRow(item, top));
        }
        finally
        {
            RowManager.RestoreRedraw();
        }

        return added;
    }

    /// <summary>Updates fields of a row (Tabulator <c>row.update</c>). Does not re-sort or re-filter.</summary>
    public void UpdateRow(Row row, IDictionary<string, object?> changes)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));
        if (changes is null) throw new ArgumentNullException(nameof(changes));
        foreach (var kv in changes)
        {
            var column = Columns.FindColumn(kv.Key);
            var value = column is null ? kv.Value : Mutator.MutateValue(column, kv.Value, row.Data, "data", null);
            if (column is not null)
            {
                var cell = row.GetCell(column);
                var old = cell.Value;
                column.SetFieldValue(row.Data, value);
                cell.OldValue = old;
                var args = new CellValueChangedEventArgs(cell, old, value, CellChangeSource.Api);
                CellValueChangedInternal?.Invoke(args);
            }
            else
            {
                using (ReactiveData.Block()) new FieldAccessor(kv.Key, Options.NestedFieldSeparator).SetValue(row.Data, value);
            }
        }

        Calcs.Recalculate();
        RowUpdated?.Invoke(this, new RowEventArgs(row));
        DataChanged?.Invoke(this, EventArgs.Empty);
        Invalidate(InvalidationKind.Render);
    }

    /// <summary>Updates rows matched by index field (Tabulator <c>updateData</c>). Returns rows updated.</summary>
    public IReadOnlyList<Row> UpdateData(IEnumerable<IDictionary<string, object?>> items)
    {
        if (items is null) throw new ArgumentNullException(nameof(items));
        var updated = new List<Row>();
        foreach (var item in items)
        {
            if (!item.TryGetValue(Options.Index, out var key)) continue;
            var row = GetRow(key);
            if (row is null) continue;
            UpdateRow(row, item);
            updated.Add(row);
        }

        return updated;
    }

    /// <summary>Deletes a row (Tabulator <c>row.delete</c>).</summary>
    public void DeleteRow(Row row) => DeleteRowInternal(row, recordHistory: true);

    internal void DeleteRowInternal(Row row, bool recordHistory)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));
        if (row.IsDeleted) return;
        if (Edit.EditingCell?.Row == row) Edit.Cancel();
        // Child rows of a data tree are removed from their parent's data; history only tracks top-level rows.
        var isTreeChild = row.TreeParent is not null;
        if (recordHistory && !isTreeChild) RowDeletingInternal?.Invoke(row);
        Selection.OnRowDeleted(row);
        if (isTreeChild)
        {
            DataTree.RemoveChild(row);
        }
        else
        {
            RowManager.Rows.Remove(row);
            ReactiveData.OnRowRemoved(row, fromGrid: true);
        }

        row.IsDeleted = true;
        RowManager.RefreshActiveData();
        RowDeleted?.Invoke(this, new RowEventArgs(row));
        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Creates a data object for this table from field values (see <see cref="TableOptions.RowFactory"/>).</summary>
    public object CreateDataObject(IDictionary<string, object?> values)
    {
        if (values is null) throw new ArgumentNullException(nameof(values));
        if (Options.RowFactory is { } factory) return factory(values);
        var sample = RowManager.Rows.FirstOrDefault()?.Data;
        var type = sample?.GetType();
        object target;
        if (type is null || sample is IDictionary<string, object?> || type.GetConstructor(Type.EmptyTypes) is null)
        {
            target = new Dictionary<string, object?>(StringComparer.Ordinal);
        }
        else
        {
            target = Activator.CreateInstance(type)!;
        }

        foreach (var kv in values)
        {
            var column = Columns.FindColumn(kv.Key);
            try
            {
                if (column is not null) column.SetFieldValue(target, kv.Value);
                else new FieldAccessor(kv.Key, Options.NestedFieldSeparator).SetValue(target, kv.Value);
            }
            catch (FormatException)
            {
                // Leave the default value when text cannot be converted (e.g. "abc" into an int property).
            }
            catch (InvalidOperationException)
            {
                // Unknown member on a typed object: ignore, as JavaScript would just add a property.
            }
        }

        return target;
    }

    /// <summary>Finds a row by its index field value, using loose equality as upstream.</summary>
    public Row? GetRow(object? index) => RowManager.Rows.FirstOrDefault(r => JsValue.LooseEquals(r.Index, index));

    /// <summary>
    /// Data rows (Tabulator <c>getRows</c>): all rows in load order, the filtered and sorted rows, or the rows in
    /// display order (current page, expanded groups and tree children). Group and calculation rows are not included.
    /// </summary>
    public IReadOnlyList<Row> GetRows(RowRange range = RowRange.All)
    {
        ReactiveData.Flush();
        return range switch
        {
            RowRange.Active => RowManager.ActiveRows.ToList().AsReadOnly(),
            RowRange.Display => RowManager.DisplayRows.OfType<Row>().ToList().AsReadOnly(),
            _ => RowManager.Rows.AsReadOnly(),
        };
    }

    /// <summary>Data objects (Tabulator <c>getData</c>). <paramref name="activeOnly"/> returns filtered/sorted data.</summary>
    public IReadOnlyList<object> GetData(bool activeOnly = false)
    {
        ReactiveData.Flush();
        return (activeOnly ? RowManager.ActiveRows : RowManager.Rows).Select(r => r.Data).ToList();
    }

    /// <summary>Row count (all, or after filtering).</summary>
    public int GetDataCount(bool activeOnly = false)
    {
        ReactiveData.Flush();
        return activeOnly ? RowManager.ActiveRows.Count : RowManager.Rows.Count;
    }

    /// <summary>A source item changed (reactive data): like <see cref="UpdateRow"/> after the values were written.</summary>
    internal void OnRowRefreshedFromSource(Row row)
    {
        Calcs.Recalculate();
        RowUpdated?.Invoke(this, new RowEventArgs(row));
        DataChanged?.Invoke(this, EventArgs.Empty);
        Invalidate(InvalidationKind.Render);
    }

    // ---- columns ----

    /// <summary>Replaces the column definitions (Tabulator <c>setColumns</c>).</summary>
    public void SetColumns(IEnumerable<ColumnDefinition> definitions) => Columns.SetColumns(definitions);

    /// <summary>Gets a column by field.</summary>
    public Column? GetColumn(string field) => Columns.FindColumn(field);

    /// <summary>
    /// Columns (Tabulator <c>getColumns</c>): leaf columns in display order, or with <paramref name="structured"/>
    /// the top-level columns and column groups (children through <see cref="Column.Children"/>).
    /// </summary>
    public IReadOnlyList<Column> GetColumns(bool structured = false) => (structured ? Columns.Roots : Columns.Leaves).ToList().AsReadOnly();

    /// <summary>Adds a column (Tabulator <c>addColumn</c>), at the end or next to <paramref name="relativeTo"/>.</summary>
    public Column AddColumn(ColumnDefinition definition, Column? relativeTo = null, bool before = false) =>
        Columns.AddColumn(definition, relativeTo, before);

    /// <summary>Removes a column (Tabulator <c>deleteColumn</c>).</summary>
    public void DeleteColumn(Column column) => Columns.DeleteColumn(column);

    /// <summary>Moves a column next to another (Tabulator <c>moveColumn</c>).</summary>
    public void MoveColumn(Column from, Column to, bool after) => Columns.MoveColumn(from, to, after);

    // ---- cells ----

    /// <summary>Sets a cell value, recording history and raising events.</summary>
    public void SetCellValue(Cell cell, object? value, CellChangeSource source)
    {
        if (cell is null) throw new ArgumentNullException(nameof(cell));
        var old = cell.Value;
        if (Equals(old, value) && source != CellChangeSource.History) return;
        if (source == CellChangeSource.Edit || source == CellChangeSource.Paste)
            value = Mutator.MutateValue(cell.Column, value, cell.Row.Data, "edit", cell);

        cell.Column.SetFieldValue(cell.Row.Data, value);
        var newValue = cell.Value;
        cell.OldValue = old;
        if (source == CellChangeSource.Edit || source == CellChangeSource.Paste)
        {
            if (!cell.IsEdited)
            {
                cell.InitialValue = old;
                cell.IsEdited = true;
            }
        }

        var args = new CellValueChangedEventArgs(cell, old, newValue, source);
        CellValueChangedInternal?.Invoke(args);
        Calcs.Recalculate();
        CellValueChanged?.Invoke(this, args);
        if (source == CellChangeSource.Edit) CellEdited?.Invoke(this, args);
        DataChanged?.Invoke(this, EventArgs.Empty);
        Invalidate(InvalidationKind.Render);
    }

    // ---- refresh ----

    /// <summary>Requests a redraw; platforms listen to <see cref="Invalidated"/>.</summary>
    internal void Invalidate(InvalidationKind kind)
    {
        if (_invalidateBlock > 0)
        {
            _pendingInvalidation |= kind;
            return;
        }

        Invalidated?.Invoke(this, new InvalidatedEventArgs(kind));
    }

    /// <summary>Batches changes: pipelines and redraws run once at <see cref="RestoreRedraw"/>.</summary>
    public void BlockRedraw()
    {
        _invalidateBlock++;
        RowManager.BlockRedraw();
    }

    /// <summary>Ends a <see cref="BlockRedraw"/> batch.</summary>
    public void RestoreRedraw()
    {
        RowManager.RestoreRedraw();
        if (_invalidateBlock == 0) return;
        _invalidateBlock--;
        if (_invalidateBlock == 0 && _pendingInvalidation != InvalidationKind.None)
        {
            var k = _pendingInvalidation;
            _pendingInvalidation = InvalidationKind.None;
            Invalidated?.Invoke(this, new InvalidatedEventArgs(k));
        }
    }

    /// <summary>Forces a full redraw, optionally recalculating column widths (Tabulator <c>redraw(force)</c>).</summary>
    public void Redraw(bool force = false) =>
        Invalidate(InvalidationKind.Layout | InvalidationKind.Rows | (force ? InvalidationKind.ColumnLayout : InvalidationKind.None));

    internal void OnColumnsChanged()
    {
        foreach (var m in _modules) m.OnColumnsChanged();
        Invalidate(InvalidationKind.Layout | InvalidationKind.ColumnLayout);
    }

    // ---- event raisers for modules ----
    internal void RaiseDataSorted(DataSortedEventArgs e) => DataSorted?.Invoke(this, e);

    internal void RaiseDataFiltered(DataFilteredEventArgs e) => DataFiltered?.Invoke(this, e);

    internal void RaiseRowSelectionChanged(RowSelectionChangedEventArgs e) => RowSelectionChanged?.Invoke(this, e);

    internal void RaiseValidationFailed(ValidationFailedEventArgs e) => ValidationFailed?.Invoke(this, e);

    internal void RaiseColumnResized(Column c) => ColumnResized?.Invoke(this, new ColumnEventArgs(c));

    internal void RaiseColumnMoved(Column c) => ColumnMoved?.Invoke(this, new ColumnEventArgs(c));

    internal void RaiseColumnVisibilityChanged(Column c, bool visible) => ColumnVisibilityChanged?.Invoke(this, new ColumnEventArgs(c));

    internal void RaiseGroupVisibilityChanged(GroupRow g) => GroupVisibilityChanged?.Invoke(this, new GroupEventArgs(g));

    internal void RaisePageLoaded() => PageLoaded?.Invoke(this, EventArgs.Empty);

    internal void RaiseDataChanged() => DataChanged?.Invoke(this, EventArgs.Empty);

    internal bool HasDataSortedSubscribers => DataSorted is not null;

    internal bool HasDataFilteredSubscribers => DataFiltered is not null;
}
