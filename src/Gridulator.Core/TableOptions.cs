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
    /// A row header column (<c>rowHeader</c>): an extra column, always first, drawn in the colours of the column
    /// headers. Typical settings: <c>Formatter = "rownum"</c> (row numbers), <c>HeaderSort = false</c>,
    /// <c>Resizable = false</c>, <c>Frozen = true</c>. Null (default) adds none; upstream <c>true</c> is an empty
    /// <c>new ColumnDefinition()</c>. Columns cannot be moved in front of it, and it is not saved by persistence.
    /// With <see cref="SelectableRangeRows"/>, a press on it selects whole rows.
    /// </summary>
    public ColumnDefinition? RowHeader { get; set; }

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

    /// <summary>
    /// Fixed row height in DIPs (<c>rowHeight</c>). When null, rows have the theme's height (a line of
    /// <see cref="Rendering.GridTheme.CellFont"/> plus <see cref="Rendering.GridTheme.CellPaddingY"/>), and a row grows
    /// when a cell needs more: text wrapped by the <c>textarea</c> or multiline <c>json</c> formatter, an image, or
    /// such content returned by a <see cref="ColumnDefinition.FormatterFunction"/>.
    /// </summary>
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

    // ---- range selection ----

    /// <summary>
    /// Select rectangular ranges of cells (<c>selectableRange</c>): the number of ranges that can be selected at once
    /// (Ctrl+drag adds one; past the limit the oldest is dropped). 0 (default) turns range selection off;
    /// <see cref="int.MaxValue"/> allows any number (upstream <c>true</c>). Range selection does not work together
    /// with <see cref="SelectableRows"/>: while that is on, ranges stay off (and a warning is written).
    /// </summary>
    public int SelectableRange { get; set; }

    /// <summary>Delete and Backspace clear the values of the active range (<c>selectableRangeClearCells</c>).</summary>
    public bool SelectableRangeClearCells { get; set; }

    /// <summary>The value Delete and <see cref="Modules.CellRange.ClearValues"/> write (<c>selectableRangeClearCellsValue</c>). Default null.</summary>
    public object? SelectableRangeClearCellsValue { get; set; }

    /// <summary>
    /// When data is loaded, select the first cell as the range (<c>selectableRangeInitializeDefault</c>). Default true.
    /// When false, there is no range until the user selects one.
    /// </summary>
    public bool SelectableRangeInitializeDefault { get; set; } = true;

    /// <summary>
    /// A press on a column header selects the whole column, and dragging over the headers selects several columns
    /// (<c>selectableRangeColumns</c>). Shift and Ctrl work as on cells. Default false. The header click still sorts
    /// when the column is sortable, so set <see cref="ColumnDefinition.HeaderSort"/> to false on such tables.
    /// </summary>
    public bool SelectableRangeColumns { get; set; }

    /// <summary>
    /// The first visible column becomes the range row header (<c>selectableRangeRows</c>): a press on one of its
    /// cells selects the whole row, dragging down it selects several rows, and its column header selects every cell
    /// (with <see cref="SelectableRangeColumns"/>). Ranges never start in that column. Default false. Use it with
    /// <see cref="RowHeader"/>, which adds such a first column.
    /// </summary>
    public bool SelectableRangeRows { get; set; }

    /// <summary>
    /// Show a fill handle, a small dot at the bottom right corner of the active range (<c>selectableRangeFill</c>).
    /// Dragging it down, up, left or right fills the cells passed over with the range's values, repeated as a pattern
    /// (only cells that can be edited change; one undo restores them). Default false.
    /// </summary>
    public bool SelectableRangeFill { get; set; }

    // ---- move rows ----

    /// <summary>
    /// Lets the user reorder rows by dragging them (<c>movableRows</c>). When a column has
    /// <see cref="ColumnDefinition.RowHandle"/>, rows are dragged by the cells of that column; otherwise by pressing on
    /// a row for a moment and then dragging. Default false.
    /// </summary>
    public bool MovableRows { get; set; }

    // ---- responsive layout ----

    /// <summary>
    /// Hides columns, starting with the highest <see cref="ColumnDefinition.Responsive"/>, while the columns do not fit
    /// the table width, and shows them again when there is room (<c>responsiveLayout</c>). Default
    /// <see cref="ResponsiveLayoutMode.None"/>.
    /// </summary>
    public ResponsiveLayoutMode ResponsiveLayout { get; set; }

    /// <summary>
    /// With <see cref="ResponsiveLayoutMode.Collapse"/>, whether the values of hidden columns start shown under each row
    /// (<c>responsiveLayoutCollapseStartOpen</c>). Default true.
    /// </summary>
    public bool ResponsiveLayoutCollapseStartOpen { get; set; } = true;

    /// <summary>
    /// With <see cref="ResponsiveLayoutMode.Collapse"/>, show the values of hidden columns as their formatters show them
    /// (as text), rather than the raw values (<c>responsiveLayoutCollapseUseFormatters</c>). Default true.
    /// </summary>
    public bool ResponsiveLayoutCollapseUseFormatters { get; set; } = true;

    // ---- resize rows ----

    /// <summary>
    /// Lets the user change the height of a data row by dragging its bottom edge (<c>resizableRows</c>). The new height is
    /// kept in <see cref="DisplayRow.Height"/>. Default false.
    /// </summary>
    public bool ResizableRows { get; set; }

    /// <summary>
    /// With <see cref="ResizableRows"/>, show a guide line while dragging and change the height only when the mouse
    /// button is released (<c>resizableRowGuide</c>). Default false.
    /// </summary>
    public bool ResizableRowGuide { get; set; }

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

    /// <summary>
    /// Text drawn instead of the box with a plus on a collapsed row with children, such as <c>"▶"</c>
    /// (<c>dataTreeExpandElement</c>; upstream takes HTML). Null for the default box.
    /// </summary>
    public string? DataTreeExpandElement { get; set; }

    /// <summary>
    /// Text drawn instead of the box with a minus on an expanded row with children, such as <c>"▼"</c>
    /// (<c>dataTreeCollapseElement</c>; upstream takes HTML). Null for the default box.
    /// </summary>
    public string? DataTreeCollapseElement { get; set; }

    /// <summary>
    /// Include the child rows that are shown (their parents are expanded and they pass the filters) in the column
    /// calculations (<c>dataTreeChildColumnCalcs</c>). Default false: only top-level rows are calculated.
    /// </summary>
    public bool DataTreeChildColumnCalcs { get; set; }

    /// <summary>
    /// Selecting or deselecting a row also selects or deselects all its child rows (<c>dataTreeSelectPropagate</c>).
    /// Default false.
    /// </summary>
    public bool DataTreeSelectPropagate { get; set; }

    // ---- frozen rows ----

    /// <summary>
    /// Number of rows to freeze at the top of the table when data is loaded (<c>frozenRows</c> number form; 0 = none).
    /// The first rows in display order (after sorting and filtering, on the current page) are frozen. Rows added later
    /// are not frozen by this option.
    /// </summary>
    public int FrozenRows { get; set; }

    /// <summary>
    /// Values of <see cref="FrozenRowsField"/> whose rows are frozen (<c>frozenRows</c> array form). Checked when data is
    /// loaded and when a row is added. Numbers match regardless of their numeric type; other values use
    /// <see cref="object.Equals(object)"/>.
    /// </summary>
    public IList<object?>? FrozenRowsValues { get; set; }

    /// <summary>
    /// Returns true for rows to freeze (<c>frozenRows</c> function form). Called for every row when data is loaded and
    /// for each added row.
    /// </summary>
    public Func<Row, bool>? FrozenRowsFunction { get; set; }

    /// <summary>Field whose value is looked up in <see cref="FrozenRowsValues"/> (<c>frozenRowsField</c>, default "id").</summary>
    public string FrozenRowsField { get; set; } = "id";

    // ---- calcs ----

    /// <summary>
    /// Where column calculations are shown (<c>columnCalcs</c>). The default, <see cref="ColumnCalcsMode.Group"/>
    /// (upstream <c>true</c>), hides the table-level calculation rows while the table is grouped; use
    /// <see cref="ColumnCalcsMode.Both"/> to keep them.
    /// </summary>
    public ColumnCalcsMode ColumnCalcs { get; set; } = ColumnCalcsMode.Group;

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

    /// <summary>
    /// Shows a page size selector in the pagination bar (<c>paginationSizeSelector</c>). Null (the default) shows none.
    /// A list gives the choices; 0 in it is "All" (every row on one page). When the current page size is not in the list,
    /// it is added in front. An empty list shows the page size and its 2, 3 and 4 times (upstream <c>true</c>).
    /// </summary>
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
    /// What paste does: "insert" (default, add rows at <see cref="AddRowPos"/>), "update" (update rows matched by
    /// <see cref="Index"/> and add the rest, like <see cref="GridTable.UpdateOrAddData"/>), "replace" (replace all, like
    /// <see cref="GridTable.SetData"/>), "range" (write into cells from the focused cell, spreadsheet style)
    /// (<c>clipboardPasteAction</c>).
    /// </summary>
    public string ClipboardPasteAction { get; set; } = "insert";

    /// <summary>Allow pasting (Tabulator <c>clipboard: true</c> or <c>"paste"</c>).</summary>
    public bool ClipboardPaste { get; set; } = true;

    // ---- import ----

    /// <summary>
    /// Changes each header of imported CSV or array data (<c>importHeaderTransform</c>). Called with the header and
    /// the whole header row; returns the new header.
    /// </summary>
    public Func<object?, IReadOnlyList<object?>, object?>? ImportHeaderTransform { get; set; }

    /// <summary>
    /// Changes each value of imported CSV or array data (<c>importValueTransform</c>). Called with the value and the
    /// whole row; returns the new value.
    /// </summary>
    public Func<object?, IReadOnlyList<object?>, object?>? ImportValueTransform { get; set; }

    /// <summary>
    /// Checks imported rows before they replace the table's data (<c>importDataValidator</c>). Called with the rows as
    /// field-to-value dictionaries; returns null to accept them, or an error message to reject the import.
    /// </summary>
    public Func<IReadOnlyList<IDictionary<string, object?>>, string?>? ImportDataValidator { get; set; }

    /// <summary>Enable keyboard navigation and shortcuts (<c>keybindings</c>).</summary>
    public bool Keybindings { get; set; } = true;

    // ---- localization ----

    /// <summary>
    /// Language of the grid's own text, such as "ja" (<c>locale</c>). Null or "default" is English (upstream
    /// <c>locale: false</c>); <see cref="SystemLocale"/> follows the operating system's display language.
    /// </summary>
    public string? Locale { get; set; }

    /// <summary>
    /// The <see cref="Locale"/> value that uses the display language of the operating system
    /// (<see cref="System.Globalization.CultureInfo.CurrentUICulture"/>), like upstream <c>locale: true</c>.
    /// </summary>
    public const string SystemLocale = "system";

    // ---- menu ----

    /// <summary>Menu shown when a data row is right-clicked (<c>rowContextMenu</c>). The items' actions receive the row (<see cref="GridComponentKind.Row"/>).</summary>
    public IList<GridMenuItem>? RowContextMenu { get; set; }

    /// <summary>Builds the menu for a data row is right-clicked (<c>rowContextMenu: function(e, component)</c>); takes precedence over <see cref="RowContextMenu"/>. Return null or an empty list to show no menu.</summary>
    public Func<GridComponent, IList<GridMenuItem>?>? RowContextMenuFunction { get; set; }

    /// <summary>Menu shown when a data row is clicked (<c>rowClickMenu</c>). The items' actions receive the row (<see cref="GridComponentKind.Row"/>).</summary>
    public IList<GridMenuItem>? RowClickMenu { get; set; }

    /// <summary>Builds the menu for a data row is clicked (<c>rowClickMenu: function(e, component)</c>); takes precedence over <see cref="RowClickMenu"/>. Return null or an empty list to show no menu.</summary>
    public Func<GridComponent, IList<GridMenuItem>?>? RowClickMenuFunction { get; set; }

    /// <summary>Menu shown when a data row is double-clicked (<c>rowDblClickMenu</c>). The items' actions receive the row (<see cref="GridComponentKind.Row"/>).</summary>
    public IList<GridMenuItem>? RowDblClickMenu { get; set; }

    /// <summary>Builds the menu for a data row is double-clicked (<c>rowDblClickMenu: function(e, component)</c>); takes precedence over <see cref="RowDblClickMenu"/>. Return null or an empty list to show no menu.</summary>
    public Func<GridComponent, IList<GridMenuItem>?>? RowDblClickMenuFunction { get; set; }

    /// <summary>Menu shown when a group header is right-clicked (<c>groupContextMenu</c>). The items' actions receive the group (<see cref="GridComponentKind.Group"/>).</summary>
    public IList<GridMenuItem>? GroupContextMenu { get; set; }

    /// <summary>Builds the menu for a group header is right-clicked (<c>groupContextMenu: function(e, component)</c>); takes precedence over <see cref="GroupContextMenu"/>. Return null or an empty list to show no menu.</summary>
    public Func<GridComponent, IList<GridMenuItem>?>? GroupContextMenuFunction { get; set; }

    /// <summary>Menu shown when a group header is clicked (<c>groupClickMenu</c>). The items' actions receive the group (<see cref="GridComponentKind.Group"/>).</summary>
    public IList<GridMenuItem>? GroupClickMenu { get; set; }

    /// <summary>Builds the menu for a group header is clicked (<c>groupClickMenu: function(e, component)</c>); takes precedence over <see cref="GroupClickMenu"/>. Return null or an empty list to show no menu.</summary>
    public Func<GridComponent, IList<GridMenuItem>?>? GroupClickMenuFunction { get; set; }

    /// <summary>Menu shown when a group header is double-clicked (<c>groupDblClickMenu</c>). The items' actions receive the group (<see cref="GridComponentKind.Group"/>).</summary>
    public IList<GridMenuItem>? GroupDblClickMenu { get; set; }

    /// <summary>Builds the menu for a group header is double-clicked (<c>groupDblClickMenu: function(e, component)</c>); takes precedence over <see cref="GroupDblClickMenu"/>. Return null or an empty list to show no menu.</summary>
    public Func<GridComponent, IList<GridMenuItem>?>? GroupDblClickMenuFunction { get; set; }

    // ---- popup ----

    /// <summary>Text shown in a popup when a data row is right-clicked (<c>rowContextPopup</c>). Plain text: upstream accepts HTML here.</summary>
    public string? RowContextPopup { get; set; }

    /// <summary>
    /// Builds the popup content for a data row is right-clicked (<c>rowContextPopup: function(e, component, onRendered)</c>); takes precedence over
    /// <see cref="RowContextPopup"/>. Return a string for a text popup, or a control of the platform (a WinForms <c>Control</c>,
    /// a WPF <c>UIElement</c>, an Avalonia <c>Control</c>) to show it as the content; return null to show nothing.
    /// The function receives the row (<see cref="GridComponentKind.Row"/>).
    /// </summary>
    public Func<GridComponent, object?>? RowContextPopupFunction { get; set; }

    /// <summary>Text shown in a popup when a data row is clicked (<c>rowClickPopup</c>). Plain text: upstream accepts HTML here.</summary>
    public string? RowClickPopup { get; set; }

    /// <summary>
    /// Builds the popup content for a data row is clicked (<c>rowClickPopup: function(e, component, onRendered)</c>); takes precedence over
    /// <see cref="RowClickPopup"/>. Return a string for a text popup, or a control of the platform (a WinForms <c>Control</c>,
    /// a WPF <c>UIElement</c>, an Avalonia <c>Control</c>) to show it as the content; return null to show nothing.
    /// The function receives the row (<see cref="GridComponentKind.Row"/>).
    /// </summary>
    public Func<GridComponent, object?>? RowClickPopupFunction { get; set; }

    /// <summary>Text shown in a popup when a data row is double-clicked (<c>rowDblClickPopup</c>). Plain text: upstream accepts HTML here.</summary>
    public string? RowDblClickPopup { get; set; }

    /// <summary>
    /// Builds the popup content for a data row is double-clicked (<c>rowDblClickPopup: function(e, component, onRendered)</c>); takes precedence over
    /// <see cref="RowDblClickPopup"/>. Return a string for a text popup, or a control of the platform (a WinForms <c>Control</c>,
    /// a WPF <c>UIElement</c>, an Avalonia <c>Control</c>) to show it as the content; return null to show nothing.
    /// The function receives the row (<see cref="GridComponentKind.Row"/>).
    /// </summary>
    public Func<GridComponent, object?>? RowDblClickPopupFunction { get; set; }

    /// <summary>Text shown in a popup when a group header is right-clicked (<c>groupContextPopup</c>). Plain text: upstream accepts HTML here.</summary>
    public string? GroupContextPopup { get; set; }

    /// <summary>
    /// Builds the popup content for a group header is right-clicked (<c>groupContextPopup: function(e, component, onRendered)</c>); takes precedence over
    /// <see cref="GroupContextPopup"/>. Return a string for a text popup, or a control of the platform (a WinForms <c>Control</c>,
    /// a WPF <c>UIElement</c>, an Avalonia <c>Control</c>) to show it as the content; return null to show nothing.
    /// The function receives the group (<see cref="GridComponentKind.Group"/>).
    /// </summary>
    public Func<GridComponent, object?>? GroupContextPopupFunction { get; set; }

    /// <summary>Text shown in a popup when a group header is clicked (<c>groupClickPopup</c>). Plain text: upstream accepts HTML here.</summary>
    public string? GroupClickPopup { get; set; }

    /// <summary>
    /// Builds the popup content for a group header is clicked (<c>groupClickPopup: function(e, component, onRendered)</c>); takes precedence over
    /// <see cref="GroupClickPopup"/>. Return a string for a text popup, or a control of the platform (a WinForms <c>Control</c>,
    /// a WPF <c>UIElement</c>, an Avalonia <c>Control</c>) to show it as the content; return null to show nothing.
    /// The function receives the group (<see cref="GridComponentKind.Group"/>).
    /// </summary>
    public Func<GridComponent, object?>? GroupClickPopupFunction { get; set; }

    /// <summary>Text shown in a popup when a group header is double-clicked (<c>groupDblClickPopup</c>). Plain text: upstream accepts HTML here.</summary>
    public string? GroupDblClickPopup { get; set; }

    /// <summary>
    /// Builds the popup content for a group header is double-clicked (<c>groupDblClickPopup: function(e, component, onRendered)</c>); takes precedence over
    /// <see cref="GroupDblClickPopup"/>. Return a string for a text popup, or a control of the platform (a WinForms <c>Control</c>,
    /// a WPF <c>UIElement</c>, an Avalonia <c>Control</c>) to show it as the content; return null to show nothing.
    /// The function receives the group (<see cref="GridComponentKind.Group"/>).
    /// </summary>
    public Func<GridComponent, object?>? GroupDblClickPopupFunction { get; set; }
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
