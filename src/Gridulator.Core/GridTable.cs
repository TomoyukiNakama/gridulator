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
        FrozenRows = Add(new FrozenRowsModule(this));
        Pages = Add(new PageModule(this));
        Format = Add(new FormatModule(this));
        Selection = Add(new SelectRowModule(this));
        Validate = Add(new ValidateModule(this));
        Edit = Add(new EditModule(this));
        History = Add(new HistoryModule(this));
        Calcs = Add(new ColumnCalcsModule(this));
        Clipboard = Add(new ClipboardModule(this));
        Export = Add(new ExportModule(this));
        Import = Add(new ImportModule(this));
        SelectRange = Add(new SelectRangeModule(this));
        ReactiveData = Add(new ReactiveDataModule(this));
        Menu = Add(new MenuModule(this));
        Popup = Add(new PopupModule(this));
        MoveRows = Add(new MoveRowsModule(this));
        Responsive = Add(new ResponsiveLayoutModule(this));
        Images = new Rendering.ImageCache(this);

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

    /// <summary>Rows frozen at the top of the table.</summary>
    public FrozenRowsModule FrozenRows { get; }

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

    /// <summary>Import: makes CSV or JSON text the table's data.</summary>
    public ImportModule Import { get; }

    /// <summary>Selection of rectangular cell ranges (<see cref="TableOptions.SelectableRange"/>).</summary>
    public SelectRangeModule SelectRange { get; }

    /// <summary>Follows the source collection's change notifications (<see cref="TableOptions.ReactiveData"/>).</summary>
    internal ReactiveDataModule ReactiveData { get; }

    /// <summary>The bytes of the images shown by the <c>image</c> formatter.</summary>
    internal Rendering.ImageCache Images { get; }

    /// <summary>Menus from the menu options (Tabulator "menu" module).</summary>
    internal MenuModule Menu { get; }

    internal MoveRowsModule MoveRows { get; }

    internal ResponsiveLayoutModule Responsive { get; }

    /// <summary>Popups from the popup options (Tabulator "popup" module).</summary>
    internal PopupModule Popup { get; }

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

    /// <summary>A cell was right-clicked (Tabulator <c>cellContext</c>). Raised when the right button is released.</summary>
    public event EventHandler<Input.CellClickEventArgs>? CellContextMenu;

    /// <summary>A data row was clicked (Tabulator <c>rowClick</c>). Raised right after <see cref="CellClick"/>.</summary>
    public event EventHandler<Input.RowClickEventArgs>? RowClick;

    /// <summary>A data row was double-clicked (Tabulator <c>rowDblClick</c>). Raised right after <see cref="CellDoubleClick"/>.</summary>
    public event EventHandler<Input.RowClickEventArgs>? RowDoubleClick;

    /// <summary>
    /// A data row was right-clicked (Tabulator <c>rowContext</c>). Raised right after <see cref="CellContextMenu"/>,
    /// when the right button is released.
    /// </summary>
    public event EventHandler<Input.RowClickEventArgs>? RowContextMenu;

    /// <summary>The mouse pointer moved onto a data row (Tabulator <c>rowMouseEnter</c>).</summary>
    public event EventHandler<RowEventArgs>? RowMouseEnter;

    /// <summary>The mouse pointer left a data row (Tabulator <c>rowMouseLeave</c>).</summary>
    public event EventHandler<RowEventArgs>? RowMouseLeave;

    /// <summary>
    /// The focused cell (the keyboard navigation target drawn with a focus outline) changed: by a click, the arrow keys,
    /// editing, the control's <c>FocusedCell</c> property, or because the focused row was deleted or its column hidden.
    /// </summary>
    public event EventHandler<Input.FocusedCellChangedEventArgs>? FocusedCellChanged;

    internal void RaiseCellClick(Input.CellClickEventArgs e) => CellClick?.Invoke(this, e);

    internal void RaiseCellDoubleClick(Input.CellClickEventArgs e) => CellDoubleClick?.Invoke(this, e);

    internal void RaiseCellContextMenu(Input.CellClickEventArgs e) => CellContextMenu?.Invoke(this, e);

    internal void RaiseRowClick(Input.RowClickEventArgs e) => RowClick?.Invoke(this, e);

    internal void RaiseRowDoubleClick(Input.RowClickEventArgs e) => RowDoubleClick?.Invoke(this, e);

    internal void RaiseRowContextMenu(Input.RowClickEventArgs e) => RowContextMenu?.Invoke(this, e);

    internal void RaiseRowMouseEnter(Row row) => RowMouseEnter?.Invoke(this, new RowEventArgs(row));

    internal void RaiseRowMouseLeave(Row row) => RowMouseLeave?.Invoke(this, new RowEventArgs(row));

    internal void RaiseFocusedCellChanged(Cell? oldCell, Cell? newCell) =>
        FocusedCellChanged?.Invoke(this, new Input.FocusedCellChangedEventArgs(oldCell, newCell));

    internal void RaiseHeaderClick(Input.HeaderClickEventArgs e) => HeaderClick?.Invoke(this, e);

    /// <summary>
    /// A column header was double-clicked (Tabulator <c>headerDblClick</c>). Raised on the second click, right after
    /// <see cref="HeaderClick"/> (which is raised for each click).
    /// </summary>
    public event EventHandler<Input.HeaderClickEventArgs>? HeaderDoubleClick;

    /// <summary>A column header was right-clicked (Tabulator <c>headerContext</c>), when the right button is released.</summary>
    public event EventHandler<Input.HeaderClickEventArgs>? HeaderContextMenu;

    /// <summary>The mouse pointer moved onto a column header, its filter or its menu button (Tabulator <c>headerMouseEnter</c>).</summary>
    public event EventHandler<ColumnEventArgs>? HeaderMouseEnter;

    /// <summary>The mouse pointer left a column header (Tabulator <c>headerMouseLeave</c>).</summary>
    public event EventHandler<ColumnEventArgs>? HeaderMouseLeave;

    /// <summary>The mouse pointer moved onto a cell (Tabulator <c>cellMouseEnter</c>).</summary>
    public event EventHandler<CellEventArgs>? CellMouseEnter;

    /// <summary>The mouse pointer left a cell (Tabulator <c>cellMouseLeave</c>).</summary>
    public event EventHandler<CellEventArgs>? CellMouseLeave;

    /// <summary>A group header row was clicked (Tabulator <c>groupClick</c>). Raised for each click.</summary>
    public event EventHandler<GroupEventArgs>? GroupClick;

    /// <summary>A group header row was double-clicked (Tabulator <c>groupDblClick</c>), right after the second <see cref="GroupClick"/>.</summary>
    public event EventHandler<GroupEventArgs>? GroupDoubleClick;

    /// <summary>A group header row was right-clicked (Tabulator <c>groupContext</c>), when the right button is released.</summary>
    public event EventHandler<GroupEventArgs>? GroupContextMenu;

    /// <summary>The mouse pointer moved onto a group header row (Tabulator <c>groupMouseEnter</c>).</summary>
    public event EventHandler<GroupEventArgs>? GroupMouseEnter;

    /// <summary>The mouse pointer left a group header row (Tabulator <c>groupMouseLeave</c>).</summary>
    public event EventHandler<GroupEventArgs>? GroupMouseLeave;

    internal void RaiseHeaderDoubleClick(Column column) => HeaderDoubleClick?.Invoke(this, new Input.HeaderClickEventArgs(column));

    internal void RaiseHeaderContextMenu(Column column) => HeaderContextMenu?.Invoke(this, new Input.HeaderClickEventArgs(column));

    internal void RaiseHeaderMouseEnter(Column column) => HeaderMouseEnter?.Invoke(this, new ColumnEventArgs(column));

    internal void RaiseHeaderMouseLeave(Column column) => HeaderMouseLeave?.Invoke(this, new ColumnEventArgs(column));

    internal void RaiseCellMouseEnter(Cell cell) => CellMouseEnter?.Invoke(this, new CellEventArgs(cell));

    internal void RaiseCellMouseLeave(Cell cell) => CellMouseLeave?.Invoke(this, new CellEventArgs(cell));

    internal void RaiseGroupClick(GroupRow group) => GroupClick?.Invoke(this, new GroupEventArgs(group));

    internal void RaiseGroupDoubleClick(GroupRow group) => GroupDoubleClick?.Invoke(this, new GroupEventArgs(group));

    internal void RaiseGroupContextMenu(GroupRow group) => GroupContextMenu?.Invoke(this, new GroupEventArgs(group));

    internal void RaiseGroupMouseEnter(GroupRow group) => GroupMouseEnter?.Invoke(this, new GroupEventArgs(group));

    internal void RaiseGroupMouseLeave(GroupRow group) => GroupMouseLeave?.Invoke(this, new GroupEventArgs(group));

    /// <summary>A menu from the menu options (such as <see cref="TableOptions.RowContextMenu"/>) was opened (Tabulator <c>menuOpened</c>).</summary>
    public event EventHandler<GridComponentEventArgs>? MenuOpened;

    /// <summary>A menu opened by the grid was closed, with or without choosing an item (Tabulator <c>menuClosed</c>).</summary>
    public event EventHandler<GridComponentEventArgs>? MenuClosed;

    /// <summary>A popup from the popup options (such as <see cref="TableOptions.RowContextPopup"/>) was opened (Tabulator <c>popupOpened</c>).</summary>
    public event EventHandler<GridComponentEventArgs>? PopupOpened;

    /// <summary>A popup opened by the grid was closed (Tabulator <c>popupClosed</c>).</summary>
    public event EventHandler<GridComponentEventArgs>? PopupClosed;

    internal void RaiseMenuOpened(GridComponent c) => MenuOpened?.Invoke(this, new GridComponentEventArgs(c));

    internal void RaiseMenuClosed(GridComponent c) => MenuClosed?.Invoke(this, new GridComponentEventArgs(c));

    internal void RaisePopupOpened(GridComponent c) => PopupOpened?.Invoke(this, new GridComponentEventArgs(c));

    internal void RaisePopupClosed(GridComponent c) => PopupClosed?.Invoke(this, new GridComponentEventArgs(c));

    // internal hooks for modules
    internal event Action? DataLoadingInternal;

    /// <summary>Raised by every data load (SetData, ReplaceData, ClearData) once the rows are in place, before <see cref="DataLoaded"/>.</summary>
    internal event Action? DataLoadedInternal;

    /// <summary>
    /// <see cref="SetData"/>, <see cref="ReplaceData"/> or <see cref="ClearData"/> made the table show (and, with
    /// <see cref="TableOptions.ReactiveData"/>, watch) another collection. Controls keep their ItemsSource/DataSource
    /// in step with it. Not raised when the rows were written into the watched collection.
    /// </summary>
    internal event Action<IEnumerable?>? DataSourceChangedInternal;

    /// <summary>Raised by <see cref="SetData"/> (not <see cref="ReplaceData"/>): views scroll back to the top left.</summary>
    internal event Action? ScrollResetInternal;
    internal event Action<Row>? RowDeletingInternal;
    internal event Action<Row>? RowAddedInternal;
    internal event Action<CellValueChangedEventArgs>? CellValueChangedInternal;

    // ---- data API ----

    /// <summary>
    /// Replaces all data (Tabulator <c>setData</c>). The table scrolls back to the top left and pagination returns to
    /// the first page; the current sort, filters and grouping are applied to the new rows. To keep the scroll
    /// position and the current page, use <see cref="ReplaceData"/>.
    /// </summary>
    /// <param name="data">The new rows (dictionaries or objects); null clears the table. With
    /// <see cref="TableOptions.ReactiveData"/>, the table watches this collection from now on instead of the previous one.</param>
    /// <remarks>
    /// The previous collection is not changed. A control showing this table through its <c>ItemsSource</c>
    /// (WPF, Avalonia) or <c>DataSource</c> (WinForms) switches that property to <paramref name="data"/> too, so it
    /// always names the collection the grid shows; a WPF or Avalonia binding on it stays in place. To keep a bound
    /// collection, change the collection itself, or call <see cref="ClearData"/>, which empties it.
    /// </remarks>
    public void SetData(IEnumerable? data) => LoadData(data, replace: false);

    /// <summary>
    /// Replaces all data without moving the view (Tabulator <c>replaceData</c>): unlike <see cref="SetData"/>, the
    /// scroll position and the current page are kept, and <see cref="TableOptions.AutoColumns"/> does not create
    /// columns. The current sort, filters and grouping are applied to the new rows, as with <see cref="SetData"/>.
    /// </summary>
    /// <param name="data">The new rows (dictionaries or objects); null clears the table. With
    /// <see cref="TableOptions.ReactiveData"/>, the table watches this collection from now on instead of the previous
    /// one, as with <see cref="SetData"/>; the previous collection is not changed, and a control's <c>ItemsSource</c>
    /// or <c>DataSource</c> switches to <paramref name="data"/>.</param>
    /// <remarks>
    /// Rows are not matched by <see cref="TableOptions.Index"/>: every row is created again, so the selection and the
    /// undo history are cleared, as with <see cref="SetData"/>. To change some rows and keep the others, use
    /// <see cref="UpdateData"/> or <see cref="UpdateOrAddData"/>.
    /// </remarks>
    public void ReplaceData(IEnumerable? data) => LoadData(data, replace: true);

    // Upstream DataLoader.load(data, params, config, replace, silent): replaceData passes replace = true, which renders
    // in position (RowManager.setData(data, renderInPosition) skips resetScroll, and Page.restOnRenderBefore skips the
    // reset to page 1) and columnsChanged = false (no autoColumns generation).
    // intoSource: the rows replace the items of the watched collection, which stays watched (ClearData and the
    // "replace" paste while bound, see ReactiveDataModule.CanReplaceSourceItems). Otherwise data becomes the source.
    private void LoadData(IEnumerable? data, bool replace, bool intoSource = false)
    {
        DataLoadingInternal?.Invoke();
        ReactiveData.Flush();
        foreach (var r in RowManager.Rows) r.IsDeleted = true;
        RowManager.Rows.Clear();
        FrozenRows.Clear();
        if (intoSource) ReactiveData.ClearSource();
        else ReactiveData.OnDataLoading(data);
        var items = data?.Cast<object?>().Where(x => x is not null).Cast<object>().ToList() ?? new List<object>();

        if (!replace && Options.AutoColumns && Columns.Leaves.All(c => c.IsRowHeader))
        {
            if (items.Count > 0) Columns.SetColumns(ColumnManager.GenerateAutoColumns(items[0]));
            else if (data is ITypedList typed) Columns.SetColumns(ColumnManager.GenerateAutoColumns(typed.GetItemProperties(null)));
        }

        if (!replace) Pages.ResetToFirstPage();

        foreach (var item in items)
        {
            var row = CreateRow(item);
            RowManager.Rows.Add(row);
            ReactiveData.OnRowAdded(row, fromGrid: intoSource);
        }

        RowManager.ResetPipelineCache();
        RowManager.RefreshActiveData();
        FrozenRows.InitializeRows();
        if (!replace) ScrollResetInternal?.Invoke();
        Invalidate(Options.LayoutColumnsOnNewData ? InvalidationKind.ColumnLayout | InvalidationKind.Layout : InvalidationKind.Rows);
        if (!intoSource) DataSourceChangedInternal?.Invoke(data);
        DataLoadedInternal?.Invoke();
        if (IsBuilt || DataLoaded is not null) DataLoaded?.Invoke(this, EventArgs.Empty);
        DataChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Removes all rows (Tabulator <c>clearData</c>). As with <see cref="SetData"/>, the table scrolls back to the top
    /// left and returns to the first page.
    /// </summary>
    /// <remarks>
    /// When the table watches a collection it can change (<see cref="TableOptions.ReactiveData"/> with an
    /// <c>ObservableCollection</c>, <c>BindingList</c>, <c>BindingSource</c> or <c>DataView</c> that is not read-only),
    /// the collection is emptied and stays watched, so a bound <c>ItemsSource</c> or <c>DataSource</c> keeps working.
    /// Otherwise the table lets go of the collection without changing it, as <c>SetData(null)</c> does, and a
    /// control's <c>ItemsSource</c> or <c>DataSource</c> becomes null. (Upstream always switches to a new empty array.)
    /// </remarks>
    public void ClearData() => SetRows(Array.Empty<object>());

    /// <summary>
    /// Replaces all rows like <see cref="SetData"/>, but writes them into the watched collection when it can be
    /// changed (see <see cref="ClearData"/>) instead of switching to a new one. Used by the "replace" paste.
    /// </summary>
    internal void SetRows(IReadOnlyCollection<object> items)
    {
        ReactiveData.Flush();
        if (ReactiveData.CanReplaceSourceItems) LoadData(items, replace: false, intoSource: true);
        else LoadData(items.Count == 0 ? null : items, replace: false);
    }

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
        FrozenRows.InitializeRow(row);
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

            // When adding to the top, insert in reverse so the given order is kept in the table
            // (upstream RowManager.addRows reverses the data array in place for the same reason).
            var toTop = top ?? Options.AddRowPos == AddRowPosition.Top;
            if (toTop) items.Reverse();
            foreach (var item in items) added.Add(AddRow(item, top));

            // Return the rows in the order of the given data. Upstream returns them in insertion order, but its
            // in-place reverse also reverses the caller's array, so result[i] still matches data[i] there.
            if (toTop) added.Reverse();
        }
        finally
        {
            RowManager.RestoreRedraw();
        }

        return added;
    }

    /// <summary>Updates fields of a row (Tabulator <c>row.update</c>). Does not re-sort or re-filter.</summary>
    public void UpdateRow(Row row, IDictionary<string, object?> changes) => UpdateRowInternal(row, changes, skipConversionErrors: false);

    /// <summary>
    /// <see cref="UpdateRow"/>; with <paramref name="skipConversionErrors"/>, fields whose
    /// value cannot be converted to the field's type are left unchanged instead of throwing (used by paste).
    /// </summary>
    internal void UpdateRowInternal(Row row, IDictionary<string, object?> changes, bool skipConversionErrors)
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
                try
                {
                    column.SetFieldValue(row.Data, value);
                }
                catch (ValueConversionException) when (skipConversionErrors)
                {
                    continue;
                }

                cell.OldValue = old;
                var args = new CellValueChangedEventArgs(cell, old, value, CellChangeSource.Api);
                CellValueChangedInternal?.Invoke(args);
            }
            else
            {
                try
                {
                    using (ReactiveData.Block()) new FieldAccessor(kv.Key, Options.NestedFieldSeparator).SetValue(row.Data, value);
                }
                catch (ValueConversionException) when (skipConversionErrors)
                {
                    // Leave the field unchanged.
                }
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

    /// <summary>
    /// Updates the rows matched by <see cref="TableOptions.Index"/> and adds the items that match no row
    /// (Tabulator <c>updateOrAddData</c>). Returns the updated and added rows in the order of <paramref name="items"/>.
    /// </summary>
    /// <param name="items">Field values by field name. An item whose index value matches a row updates that row like
    /// <see cref="UpdateRow"/>; an item without a match (or without the index field) becomes a new row, created with
    /// <see cref="CreateDataObject"/> and placed by <see cref="TableOptions.AddRowPos"/>.</param>
    /// <remarks>
    /// <para>As upstream, each new row is added on its own, so with <see cref="AddRowPosition.Top"/> the added items end
    /// up in reverse order at the top. Neither updated nor added rows are re-sorted or re-filtered until the next
    /// refresh, as with <see cref="UpdateRow"/> and <see cref="AddRow"/>.</para>
    /// <para>For an updated row, a value that cannot be converted to the field's type throws
    /// <see cref="FormatException"/>, as with <see cref="UpdateRow"/>; for a new row, such a value is left
    /// at its default, as with <see cref="CreateDataObject"/>.</para>
    /// </remarks>
    public IReadOnlyList<Row> UpdateOrAddData(IEnumerable<IDictionary<string, object?>> items) =>
        UpdateOrAddDataInternal(items, skipConversionErrors: false);

    internal IReadOnlyList<Row> UpdateOrAddDataInternal(IEnumerable<IDictionary<string, object?>> items, bool skipConversionErrors)
    {
        if (items is null) throw new ArgumentNullException(nameof(items));
        var result = new List<Row>();
        RowManager.BlockRedraw();
        try
        {
            foreach (var item in items)
            {
                if (item is null) continue;

                // Upstream: rowManager.findRow(item[index]); a missing index value finds no row, so the item is added.
                var row = item.TryGetValue(Options.Index, out var key) ? GetRow(key) : null;
                if (row is not null)
                {
                    UpdateRowInternal(row, item, skipConversionErrors);
                }
                else
                {
                    // Upstream rowManager.addRows(item) with no position: follows addRowPos.
                    row = AddRow(CreateDataObject(item));
                }

                result.Add(row);
            }
        }
        finally
        {
            RowManager.RestoreRedraw();
        }

        return result;
    }

    /// <summary>
    /// Moves a row above or below another row (Tabulator <c>moveRow</c> / <c>row.move</c>). Moved into another group,
    /// the row takes that group's values of the grouped fields. Works without <see cref="TableOptions.MovableRows"/>.
    /// Like upstream, this is not recorded in the history and raises no <see cref="RowMoved"/>; sorting and filtering
    /// are not run again (the next sort puts the row back in sorted order).
    /// </summary>
    /// <param name="row">The row to move.</param>
    /// <param name="to">The row to move it next to.</param>
    /// <param name="before">True to put it above <paramref name="to"/>, false (the default) below.</param>
    /// <exception cref="ArgumentException">A row is not a data row of this table (child rows of a data tree cannot be moved).</exception>
    public void MoveRow(Row row, Row to, bool before = false)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));
        if (to is null) throw new ArgumentNullException(nameof(to));
        if (!RowManager.Rows.Contains(row)) throw new ArgumentException("The row is not a top-level row of this table.", nameof(row));
        if (!RowManager.Rows.Contains(to)) throw new ArgumentException("The row is not a top-level row of this table.", nameof(to));
        MoveRows.Move(row, to, after: !before);
    }

    /// <summary>The user started dragging the edge of a row to change its height (Tabulator <c>rowResizing</c>).</summary>
    public event EventHandler<RowEventArgs>? RowResizing;

    /// <summary>The user released the edge of a row after changing its height (Tabulator <c>rowResized</c>).</summary>
    public event EventHandler<RowEventArgs>? RowResized;

    internal void RaiseRowResizing(Row row) => RowResizing?.Invoke(this, new RowEventArgs(row));

    internal void RaiseRowResized(Row row) => RowResized?.Invoke(this, new RowEventArgs(row));

    /// <summary>The user started dragging a row (Tabulator <c>rowMoving</c>).</summary>
    public event EventHandler<RowEventArgs>? RowMoving;

    /// <summary>
    /// The user dropped a dragged row and it was moved (Tabulator <c>rowMoved</c>). Not raised by <see cref="MoveRow"/>.
    /// </summary>
    public event EventHandler<RowEventArgs>? RowMoved;

    /// <summary>The user dropped a dragged row where it does not move (Tabulator <c>rowMoveCancelled</c>).</summary>
    public event EventHandler<RowEventArgs>? RowMoveCancelled;

    internal void RaiseRowMoving(Row row) => RowMoving?.Invoke(this, new RowEventArgs(row));

    internal void RaiseRowMoved(Row row) => RowMoved?.Invoke(this, new RowEventArgs(row));

    internal void RaiseRowMoveCancelled(Row row) => RowMoveCancelled?.Invoke(this, new RowEventArgs(row));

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
        FrozenRows.Detach(row);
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
            catch (ValueConversionException)
            {
                // Leave the default value when text cannot be converted (e.g. "abc" into an int property).
                // Exceptions from the item's own setter are not caught.
            }
            catch (InvalidOperationException)
            {
                // Unknown member on a typed object: ignore, as JavaScript would just add a property.
            }
        }

        return target;
    }

    /// <summary>
    /// Finds a row by its index field value, using loose equality as upstream. Returns <see langword="null"/> when
    /// <paramref name="index"/> is <see langword="null"/> or no row matches (upstream <c>findRow</c> returns
    /// <c>false</c> for <c>null</c>/<c>undefined</c>), so rows without an index value are never found.
    /// </summary>
    public Row? GetRow(object? index) =>
        index is null ? null : RowManager.Rows.FirstOrDefault(r => JsValue.LooseEquals(r.Index, index));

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
            // A copy, as for the other ranges (upstream getRows builds a new array of components), so rows can
            // be deleted while iterating the result.
            _ => RowManager.Rows.ToList().AsReadOnly(),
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
    /// <remarks>Raises <see cref="ColumnAdded"/>.</remarks>
    public Column AddColumn(ColumnDefinition definition, Column? relativeTo = null, bool before = false)
    {
        var column = Columns.AddColumn(definition, relativeTo, before);
        ColumnAdded?.Invoke(this, new ColumnEventArgs(column));
        return column;
    }

    /// <summary>Removes a column (Tabulator <c>deleteColumn</c>).</summary>
    /// <remarks>Raises <see cref="ColumnDeleted"/> when the column was in the table.</remarks>
    public void DeleteColumn(Column column)
    {
        if (Columns.DeleteColumn(column)) ColumnDeleted?.Invoke(this, new ColumnEventArgs(column));
    }

    /// <summary>A column was added with <see cref="AddColumn"/>. Tabulator has no matching event.</summary>
    public event EventHandler<ColumnEventArgs>? ColumnAdded;

    /// <summary>A column was removed with <see cref="DeleteColumn"/>. Tabulator has no matching event.</summary>
    public event EventHandler<ColumnEventArgs>? ColumnDeleted;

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
    /// <summary>
    /// Runs <paramref name="action"/> without notifying the view (it is updating itself and takes the changes into
    /// account). Used by the responsive layout, which shows and hides columns while the view lays out the columns.
    /// </summary>
    internal void WithoutInvalidation(Action action)
    {
        var pending = _pendingInvalidation;
        _invalidateBlock++;
        try
        {
            action();
        }
        finally
        {
            _invalidateBlock--;
            _pendingInvalidation = pending;
        }
    }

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
