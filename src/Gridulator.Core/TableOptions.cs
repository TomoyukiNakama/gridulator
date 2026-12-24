using System.Collections;
using Gridulator.Data;

namespace Gridulator;

/// <summary>
/// Table options, mirroring Tabulator's constructor options object.
/// Property names follow the upstream option names (in PascalCase).
/// </summary>
public class TableOptions
{
    // ---- core ----

    /// <summary>Column definitions (<c>columns</c>).</summary>
    public IList<ColumnDefinition> Columns { get; set; } = new List<ColumnDefinition>();

    /// <summary>Generate columns from the first data row when no columns are defined (<c>autoColumns</c>).</summary>
    public bool AutoColumns { get; set; }

    /// <summary>
    /// Follow the data's change notifications (Tabulator <c>reactiveData</c>; default true here, false upstream).
    /// Items added to, removed from or moved in an <see cref="System.Collections.Specialized.INotifyCollectionChanged"/>
    /// or <see cref="System.ComponentModel.IBindingList"/> appear in the grid, item property changes
    /// (<see cref="System.ComponentModel.INotifyPropertyChanged"/>) are redrawn, and rows added, deleted or edited in
    /// the grid are written back to such a collection. Change the collection's items (add, remove, move) on the UI
    /// thread only; property changes may come from any thread.
    /// </summary>
    public bool ReactiveData { get; set; } = true;

    /// <summary>Initial data (<c>data</c>). Items may be dictionaries or plain objects.</summary>
    public IEnumerable? Data { get; set; }

    /// <summary>Field used as the row index (<c>index</c>, default "id").</summary>
    public string Index { get; set; } = "id";

    /// <summary>Separator for nested field names (<c>nestedFieldSeparator</c>); null disables nesting.</summary>
    public string? NestedFieldSeparator { get; set; } = ".";

    /// <summary>Column layout mode (<c>layout</c>).</summary>
    public LayoutMode Layout { get; set; } = LayoutMode.FitData;

    /// <summary>Re-run the layout when new data is loaded (<c>layoutColumnsOnNewData</c>).</summary>
    public bool LayoutColumnsOnNewData { get; set; }

    /// <summary>Fixed row height in DIPs; null uses the theme's height (<c>rowHeight</c>).</summary>
    public double? RowHeight { get; set; }

    /// <summary>Show the column headers (<c>headerVisible</c>).</summary>
    public bool HeaderVisible { get; set; } = true;

    /// <summary>Text shown when there are no rows (<c>placeholder</c>).</summary>
    public string? Placeholder { get; set; }

    /// <summary>
    /// Creates a data object from field values (used by paste and by <see cref="GridTable.CreateDataObject"/>).
    /// When null, the type of the existing rows is instantiated if it has a parameterless constructor,
    /// otherwise a <c>Dictionary&lt;string, object?&gt;</c> is used.
    /// </summary>
    public Func<IDictionary<string, object?>, object>? RowFactory { get; set; }

    /// <summary>Where <see cref="GridTable.AddRow"/> inserts by default (<c>addRowPos</c>).</summary>
    public AddRowPosition AddRowPos { get; set; } = AddRowPosition.Bottom;

    /// <summary>Extra rows rendered above/below the viewport (<c>renderVerticalBuffer</c>).</summary>
    public int RenderVerticalBuffer { get; set; }

    // ---- sort ----

    /// <summary>Initial sort (<c>initialSort</c>). As upstream, the last entry is the primary sort.</summary>
    public IList<SortSpec>? InitialSort { get; set; }

    /// <summary>Shift/Ctrl+click adds sorts (<c>columnHeaderSortMulti</c>).</summary>
    public bool ColumnHeaderSortMulti { get; set; } = true;

    /// <summary>Reverse sorter priority (<c>sortOrderReverse</c>).</summary>
    public bool SortOrderReverse { get; set; }

    // ---- filter ----

    /// <summary>Initial filters (<c>initialFilter</c>).</summary>
    public IList<FilterSpec>? InitialFilter { get; set; }

    /// <summary>Initial header filter values by field (<c>initialHeaderFilter</c>).</summary>
    public IDictionary<string, object?>? InitialHeaderFilter { get; set; }

    /// <summary>Delay before typing in a header filter applies it, ms (<c>headerFilterLiveFilterDelay</c>).</summary>
    public int HeaderFilterLiveFilterDelay { get; set; } = 300;

    // ---- selection ----

    /// <summary>Allow row selection (<c>selectableRows</c>).</summary>
    public bool SelectableRows { get; set; }

    /// <summary>Maximum selected rows, null for unlimited (<c>selectableRows: n</c>).</summary>
    public int? SelectableRowsMax { get; set; }

    /// <summary>Selecting past the maximum drops the oldest selection (<c>selectableRowsRollingSelection</c>).</summary>
    public bool SelectableRowsRollingSelection { get; set; } = true;

    /// <summary>Keep selection when rows are filtered/sorted (<c>selectableRowsPersistence</c>).</summary>
    public bool SelectableRowsPersistence { get; set; } = true;

    /// <summary>
    /// "drag" (upstream default): click toggles a row, Shift+drag selects a range.
    /// "click": click selects only that row, Ctrl+click toggles, Shift+click selects a range (<c>selectableRowsRangeMode</c>).
    /// </summary>
    public string SelectableRowsRangeMode { get; set; } = "drag";

    /// <summary>Decides if a row may be selected (<c>selectableRowsCheck</c>).</summary>
    public Func<Row, bool>? SelectableRowsCheck { get; set; }

    // ---- edit / history ----

    /// <summary>What starts editing (<c>editTriggerEvent</c>).</summary>
    public EditTrigger EditTriggerEvent { get; set; } = EditTrigger.Focus;

    /// <summary>Enable undo/redo (<c>history</c>).</summary>
    public bool History { get; set; }

    /// <summary>When validation fails: "blocking" keeps the editor open, "highlight" commits and marks, "manual" (<c>validationMode</c>).</summary>
    public string ValidationMode { get; set; } = "blocking";

    // ---- group ----

    /// <summary>Fields to group by, outermost first (<c>groupBy</c>).</summary>
    public IList<string>? GroupBy { get; set; }

    /// <summary>Custom group key functions; takes precedence over <see cref="GroupBy"/>.</summary>
    public IList<Func<object, object?>>? GroupByFunctions { get; set; }

    /// <summary>Groups start expanded (<c>groupStartOpen</c>).</summary>
    public bool GroupStartOpen { get; set; } = true;

    /// <summary>Group header text builder per level (<c>groupHeader</c>).</summary>
    public IList<GroupHeaderFunc>? GroupHeader { get; set; }

    /// <summary>Clicking a group header toggles it (<c>groupToggleElement: "header"</c>).</summary>
    public bool GroupToggleOnHeaderClick { get; set; } = true;

    /// <summary>
    /// A layout saved with <see cref="Modules.PersistenceModule.Save"/> to start from (Tabulator <c>persistence</c> on load).
    /// Applied before the columns are built, so the table opens with the saved sort, filters, grouping, page and columns.
    /// </summary>
    public string? InitialState { get; set; }

    /// <summary>Show nested child rows (<c>dataTree</c>).</summary>
    public bool DataTree { get; set; }

    /// <summary>Field holding a row's children (<c>dataTreeChildField</c>).</summary>
    public string DataTreeChildField { get; set; } = "_children";

    /// <summary>Indent per tree level in DIPs (<c>dataTreeChildIndent</c>).</summary>
    public double DataTreeChildIndent { get; set; } = 9;

    /// <summary>Field of the column that shows the tree controls; null = first visible column (<c>dataTreeElementColumn</c>).</summary>
    public string? DataTreeElementColumn { get; set; }

    /// <summary>Draw the branch line before child rows (<c>dataTreeBranchElement</c>).</summary>
    public bool DataTreeBranchElement { get; set; } = true;

    /// <summary>Expand rows with children initially (<c>dataTreeStartExpanded</c> boolean form).</summary>
    public bool DataTreeStartExpanded { get; set; }

    /// <summary>Per-row initial expansion (<c>dataTreeStartExpanded</c> function form): (row, level) → expanded. Overrides <see cref="DataTreeStartExpanded"/>.</summary>
    public Func<Row, int, bool>? DataTreeStartExpandedFunction { get; set; }

    /// <summary>Apply filters to child rows (<c>dataTreeFilter</c>).</summary>
    public bool DataTreeFilter { get; set; } = true;

    /// <summary>Apply sorting to child rows (<c>dataTreeSort</c>).</summary>
    public bool DataTreeSort { get; set; } = true;

    // ---- calcs ----

    /// <summary>Where column calculations are shown (<c>columnCalcs</c>).</summary>
    public ColumnCalcsMode ColumnCalcs { get; set; } = ColumnCalcsMode.Both;

    // ---- pagination ----

    /// <summary>Enable local pagination (<c>pagination</c>).</summary>
    public bool Pagination { get; set; }

    /// <summary>Rows per page (<c>paginationSize</c>).</summary>
    public int PaginationSize { get; set; } = 10;

    /// <summary>First page shown (<c>paginationInitialPage</c>).</summary>
    public int PaginationInitialPage { get; set; } = 1;

    /// <summary>Number of page buttons shown (<c>paginationButtonCount</c>).</summary>
    public int PaginationButtonCount { get; set; } = 5;

    /// <summary>Footer counter: null (none), "rows" ("Showing 1-10 of 50 rows") or "pages" (<c>paginationCounter</c>).</summary>
    public string? PaginationCounter { get; set; }

    /// <summary>Page size choices (<c>paginationSizeSelector</c>).</summary>
    public IList<int>? PaginationSizeSelector { get; set; }

    // ---- columns ----

    /// <summary>Allow dragging columns to reorder them (<c>movableColumns</c>).</summary>
    public bool MovableColumns { get; set; }

    /// <summary>Allow column resizing by dragging header edges (<c>resizableColumns</c>; per-column <c>resizable</c>).</summary>
    public bool ResizableColumns { get; set; } = true;

    // ---- clipboard / keys ----

    /// <summary>Enable clipboard copy/paste (<c>clipboard</c>).</summary>
    public bool Clipboard { get; set; } = true;

    /// <summary>Include the header row when copying (<c>clipboardCopyHeader</c>).</summary>
    public bool ClipboardCopyHeader { get; set; } = true;

    /// <summary>Which rows are copied: "active" (filtered, default), "visible", "selected", "all" (<c>clipboardCopyRowRange</c>).</summary>
    public string ClipboardCopyRowRange { get; set; } = "active";

    /// <summary>
    /// What paste does: "insert" (default, add rows at the top), "update" (match by index), "replace" (replace all),
    /// "range" (write into cells from the focused cell, spreadsheet style) (<c>clipboardPasteAction</c>).
    /// </summary>
    public string ClipboardPasteAction { get; set; } = "insert";

    /// <summary>Allow pasting (Tabulator <c>clipboard: true</c> or <c>"paste"</c>).</summary>
    public bool ClipboardPaste { get; set; } = true;

    /// <summary>Enable keyboard navigation and shortcuts (<c>keybindings</c>).</summary>
    public bool Keybindings { get; set; } = true;

    // ---- localization ----

    /// <summary>Locale code such as "en" or "ja" (<c>locale</c>).</summary>
    public string? Locale { get; set; }
}

/// <summary>A sorter entry (Tabulator <c>{column, dir}</c>).</summary>
public sealed class SortSpec
{
    /// <summary>Creates a sort entry.</summary>
    public SortSpec(string field, SortDirection dir)
    {
        Field = field;
        Dir = dir;
    }

    /// <summary>The column field.</summary>
    public string Field { get; }

    /// <summary>The direction.</summary>
    public SortDirection Dir { get; }

    /// <inheritdoc />
    public override string ToString() => Field + " " + Dir;
}

/// <summary>
/// A filter entry (Tabulator <c>{field, type, value}</c>), a custom function filter,
/// or an OR group of filters (Tabulator nested array).
/// </summary>
public sealed class FilterSpec
{
    /// <summary>Field/type/value filter.</summary>
    public FilterSpec(string field, string type, object? value, ParamBag? parameters = null)
    {
        Field = field;
        Type = type;
        Value = value;
        Params = parameters ?? ParamBag.Empty;
    }

    private FilterSpec(RowFilterFunc function, ParamBag? parameters)
    {
        Function = function;
        Params = parameters ?? ParamBag.Empty;
    }

    private FilterSpec(IReadOnlyList<FilterSpec> anyOf)
    {
        AnyOf = anyOf;
        Params = ParamBag.Empty;
    }

    /// <summary>A custom function filter.</summary>
    public static FilterSpec FromFunction(RowFilterFunc function, ParamBag? parameters = null) =>
        new(function ?? throw new ArgumentNullException(nameof(function)), parameters);

    /// <summary>An OR group: the row matches if any child matches.</summary>
    public static FilterSpec Or(params FilterSpec[] filters) => new(filters);

    /// <summary>The field, for field filters.</summary>
    public string? Field { get; }

    /// <summary>The filter type ("=", "like", ...), for field filters.</summary>
    public string? Type { get; }

    /// <summary>The comparison value, for field filters.</summary>
    public object? Value { get; }

    /// <summary>The custom function, for function filters.</summary>
    public RowFilterFunc? Function { get; }

    /// <summary>Filter parameters.</summary>
    public ParamBag Params { get; }

    /// <summary>The OR group members, for OR filters.</summary>
    public IReadOnlyList<FilterSpec>? AnyOf { get; }

    /// <inheritdoc />
    public override string ToString() => AnyOf is not null
        ? "(" + string.Join(" OR ", AnyOf) + ")"
        : Function is not null ? "function" : $"{Field} {Type} {JsValue.ToDisplayString(Value)}";
}
