using Gridulator.Data;

namespace Gridulator;

/// <summary>
/// Definition of a column, mirroring Tabulator's column definition object.
/// Property names follow the upstream option names (in PascalCase).
/// </summary>
public class ColumnDefinition
{
    /// <summary>Creates an empty definition.</summary>
    public ColumnDefinition() { }

    /// <summary>Creates a definition with a title and field.</summary>
    public ColumnDefinition(string title, string? field = null)
    {
        Title = title;
        Field = field;
    }

    // ---- core ----

    /// <summary>Header text (<c>title</c>).</summary>
    public string? Title { get; set; }

    /// <summary>Data field, nested fields use the table's separator (<c>field</c>).</summary>
    public string? Field { get; set; }

    /// <summary>Child columns; makes this a column group (<c>columns</c>).</summary>
    public IList<ColumnDefinition>? Columns { get; set; }

    /// <summary>Whether the column is visible (<c>visible</c>).</summary>
    public bool Visible { get; set; } = true;

    /// <summary>Horizontal alignment of cells (<c>hozAlign</c>).</summary>
    public HorizontalAlign HozAlign { get; set; } = HorizontalAlign.Left;

    /// <summary>Vertical alignment of cells (<c>vertAlign</c>).</summary>
    public VerticalAlign VertAlign { get; set; } = VerticalAlign.Middle;

    /// <summary>Horizontal alignment of the header title (<c>headerHozAlign</c>). Also applies to the title of a column group.</summary>
    public HorizontalAlign HeaderHozAlign { get; set; } = HorizontalAlign.Left;

    /// <summary>Fixed width in pixels or percent (<c>width</c>).</summary>
    public ColumnWidth? Width { get; set; }

    /// <summary>Minimum width (<c>minWidth</c>, default 40).</summary>
    public double MinWidth { get; set; } = 40;

    /// <summary>Maximum width (<c>maxWidth</c>).</summary>
    public double? MaxWidth { get; set; }

    /// <summary>Maximum width when first laid out (<c>maxInitialWidth</c>).</summary>
    public double? MaxInitialWidth { get; set; }

    /// <summary>Relative grow factor for fitColumns (<c>widthGrow</c>, default 1).</summary>
    public double WidthGrow { get; set; } = 1;

    /// <summary>Relative shrink factor for fitColumns (<c>widthShrink</c>, default 0).</summary>
    public double WidthShrink { get; set; }

    /// <summary>
    /// With <see cref="TableOptions.MovableRows"/>, the cells of this column are the handles that rows are dragged by
    /// (<c>rowHandle</c>). Usually combined with the <c>"handle"</c> formatter. Default false.
    /// </summary>
    public bool RowHandle { get; set; }

    /// <summary>
    /// With <see cref="TableOptions.ResponsiveLayout"/>, the order in which columns are hidden when they do not fit
    /// (<c>responsive</c>): higher numbers are hidden first, 0 is never hidden. Default 1.
    /// </summary>
    public int Responsive { get; set; } = 1;

    /// <summary>Whether the user can resize the column (<c>resizable</c>).</summary>
    public bool Resizable { get; set; } = true;

    /// <summary>Freeze the column (<c>frozen</c>). Columns before the first non-frozen column freeze left, after it right.</summary>
    public bool Frozen { get; set; }

    /// <summary>
    /// Whether the column is written to downloads (<see cref="Modules.ExportModule.ToCsv"/> / <see cref="Modules.ExportModule.ToJson"/>)
    /// (<c>download</c>). Null (default): only when the column is visible and has a field. True: always, even when
    /// hidden (upstream <c>Export.columnVisCheck</c>). False: never. Clipboard copies use it too, but only for visible
    /// columns with a field: false leaves the column out, true does not add a hidden column.
    /// </summary>
    public bool? Download { get; set; }

    /// <summary>
    /// Header text used for the column in CSV downloads instead of <see cref="Title"/> (<c>titleDownload</c>).
    /// Null = use the title. JSON keys stay the field name, as upstream.
    /// </summary>
    public string? TitleDownload { get; set; }

    /// <summary>
    /// Cell tooltip (<c>tooltip</c> function form). Use <see cref="ValueTooltip"/> for upstream's <c>tooltip: true</c>
    /// (show the formatted value). Null = no tooltip.
    /// </summary>
    public Func<Cell, string?>? Tooltip { get; set; }

    /// <summary>Tooltip that shows the cell's formatted text, like upstream <c>tooltip: true</c>.</summary>
    public static Func<Cell, string?> ValueTooltip { get; } = cell => cell.Table.Format.FormatText(cell);

    /// <summary>Header tooltip (<c>headerTooltip</c>).</summary>
    public string? HeaderTooltip { get; set; }

    /// <summary>Arbitrary user data attached to the column.</summary>
    public object? Tag { get; set; }

    // ---- sort ----

    /// <summary>Allow sorting by clicking the header (<c>headerSort</c>).</summary>
    public bool HeaderSort { get; set; } = true;

    /// <summary>Built-in sorter name: string, number, alphanum, boolean, exists, date, time, datetime, array (<c>sorter</c>).</summary>
    public string? Sorter { get; set; }

    /// <summary>Custom sorter; takes precedence over <see cref="Sorter"/>.</summary>
    public SorterFunc? SorterFunction { get; set; }

    /// <summary>Sorter parameters (<c>sorterParams</c>).</summary>
    public ParamBag? SorterParams { get; set; }

    /// <summary>First direction when the header is clicked (<c>headerSortStartingDir</c>).</summary>
    public SortDirection HeaderSortStartingDir { get; set; } = SortDirection.Asc;

    /// <summary>Third click clears the sort (<c>headerSortTristate</c>).</summary>
    public bool HeaderSortTristate { get; set; }

    // ---- filter ----

    /// <summary>
    /// Header filter editor: "input", "number", "list", "tickCross" or null for none
    /// (<c>headerFilter</c>). <c>"input"</c> filters with "like", others with "=".
    /// </summary>
    public string? HeaderFilter { get; set; }

    /// <summary>Placeholder text for the header filter (<c>headerFilterPlaceholder</c>).</summary>
    public string? HeaderFilterPlaceholder { get; set; }

    /// <summary>Header filter editor parameters (<c>headerFilterParams</c>).</summary>
    public ParamBag? HeaderFilterParams { get; set; }

    /// <summary>Named filter for the header filter, e.g. "=", "like", "starts" (<c>headerFilterFunc</c>).</summary>
    public string? HeaderFilterFunc { get; set; }

    /// <summary>Custom header filter function; takes precedence over <see cref="HeaderFilterFunc"/>.</summary>
    public FilterFunc? HeaderFilterFunction { get; set; }

    /// <summary>Parameters for the header filter function (<c>headerFilterFuncParams</c>).</summary>
    public ParamBag? HeaderFilterFuncParams { get; set; }

    /// <summary>Decides if a header filter value counts as empty (<c>headerFilterEmptyCheck</c>).</summary>
    public Func<object?, bool>? HeaderFilterEmptyCheck { get; set; }

    // ---- format ----

    /// <summary>Built-in formatter name, e.g. "plaintext", "money", "tickCross", "progress" (<c>formatter</c>).</summary>
    public string? Formatter { get; set; }

    /// <summary>Custom formatter; takes precedence over <see cref="Formatter"/>.</summary>
    public FormatterFunc? FormatterFunction { get; set; }

    /// <summary>Formatter parameters (<c>formatterParams</c>).</summary>
    public ParamBag? FormatterParams { get; set; }

    // ---- edit ----

    /// <summary>Built-in editor: "input", "number", "textarea", "tickCross", "list", "date", "time", "datetime", "star", "progress", "range" (<c>editor</c>).</summary>
    public string? Editor { get; set; }

    /// <summary>Editor parameters (<c>editorParams</c>).</summary>
    public ParamBag? EditorParams { get; set; }

    /// <summary>Whether cells can be edited; null means "yes if an editor is set" (<c>editable</c>).</summary>
    public bool? Editable { get; set; }

    /// <summary>Per-cell editable check; takes precedence over <see cref="Editable"/>.</summary>
    public EditableFunc? EditableFunction { get; set; }

    // ---- validate ----

    /// <summary>
    /// Validators as upstream strings, e.g. "required", "min:5", "maxLength:10", "regex:^[a-z]+$"
    /// (<c>validator</c>).
    /// </summary>
    public IList<string>? Validators { get; set; }

    /// <summary>Custom validators, run after <see cref="Validators"/>.</summary>
    public IList<ValidatorFunc>? ValidatorFunctions { get; set; }

    // ---- calcs ----

    /// <summary>Top calculation: avg, max, min, sum, concat, count, unique (<c>topCalc</c>).</summary>
    public string? TopCalc { get; set; }

    /// <summary>Custom top calculation.</summary>
    public CalcFunc? TopCalcFunction { get; set; }

    /// <summary>Top calculation parameters (<c>topCalcParams</c>).</summary>
    public ParamBag? TopCalcParams { get; set; }

    /// <summary>Bottom calculation: avg, max, min, sum, concat, count, unique (<c>bottomCalc</c>).</summary>
    public string? BottomCalc { get; set; }

    /// <summary>Custom bottom calculation.</summary>
    public CalcFunc? BottomCalcFunction { get; set; }

    /// <summary>Bottom calculation parameters (<c>bottomCalcParams</c>).</summary>
    public ParamBag? BottomCalcParams { get; set; }

    /// <summary>
    /// Formatter name for this column's cell in top calc rows, e.g. "money" (<c>topCalcFormatter</c>). Like upstream,
    /// calc rows do not use <see cref="Formatter"/>: without a calc formatter the value is shown as plain text.
    /// </summary>
    public string? TopCalcFormatter { get; set; }

    /// <summary>Custom formatter for top calc rows; takes precedence over <see cref="TopCalcFormatter"/>.</summary>
    public FormatterFunc? TopCalcFormatterFunction { get; set; }

    /// <summary>Parameters for the top calc formatter (<c>topCalcFormatterParams</c>).</summary>
    public ParamBag? TopCalcFormatterParams { get; set; }

    /// <summary>
    /// Formatter name for this column's cell in bottom calc rows, e.g. "money" (<c>bottomCalcFormatter</c>). Like
    /// upstream, calc rows do not use <see cref="Formatter"/>: without a calc formatter the value is shown as plain text.
    /// </summary>
    public string? BottomCalcFormatter { get; set; }

    /// <summary>Custom formatter for bottom calc rows; takes precedence over <see cref="BottomCalcFormatter"/>.</summary>
    public FormatterFunc? BottomCalcFormatterFunction { get; set; }

    /// <summary>Parameters for the bottom calc formatter (<c>bottomCalcFormatterParams</c>).</summary>
    public ParamBag? BottomCalcFormatterParams { get; set; }

    // ---- mutate / access ----

    /// <summary>Transforms values as data enters the table (<c>mutator</c>).</summary>
    public MutatorFunc? Mutator { get; set; }

    /// <summary>Mutator parameters (<c>mutatorParams</c>).</summary>
    public ParamBag? MutatorParams { get; set; }

    /// <summary>Transforms values as data leaves the table (<c>accessor</c>).</summary>
    public MutatorFunc? Accessor { get; set; }

    /// <summary>Accessor parameters (<c>accessorParams</c>).</summary>
    public ParamBag? AccessorParams { get; set; }

    // ---- move ----

    /// <summary>Whether this column can be dragged to a new position when the table allows it.</summary>
    public bool Movable { get; set; } = true;

    // ---- menu ----

    /// <summary>Menu shown when the menu button drawn in the column header is clicked (<c>headerMenu</c>). The items' actions receive the column (<see cref="GridComponentKind.Column"/>).</summary>
    public IList<GridMenuItem>? HeaderMenu { get; set; }

    /// <summary>Builds the menu for the menu button drawn in the column header is clicked (<c>headerMenu: function(e, component)</c>); takes precedence over <see cref="HeaderMenu"/>. Return null or an empty list to show no menu.</summary>
    public Func<GridComponent, IList<GridMenuItem>?>? HeaderMenuFunction { get; set; }

    /// <summary>Menu shown when the column header is right-clicked (<c>headerContextMenu</c>). The items' actions receive the column (<see cref="GridComponentKind.Column"/>).</summary>
    public IList<GridMenuItem>? HeaderContextMenu { get; set; }

    /// <summary>Builds the menu for the column header is right-clicked (<c>headerContextMenu: function(e, component)</c>); takes precedence over <see cref="HeaderContextMenu"/>. Return null or an empty list to show no menu.</summary>
    public Func<GridComponent, IList<GridMenuItem>?>? HeaderContextMenuFunction { get; set; }

    /// <summary>Menu shown when the column header is clicked (<c>headerClickMenu</c>). The items' actions receive the column (<see cref="GridComponentKind.Column"/>).</summary>
    public IList<GridMenuItem>? HeaderClickMenu { get; set; }

    /// <summary>Builds the menu for the column header is clicked (<c>headerClickMenu: function(e, component)</c>); takes precedence over <see cref="HeaderClickMenu"/>. Return null or an empty list to show no menu.</summary>
    public Func<GridComponent, IList<GridMenuItem>?>? HeaderClickMenuFunction { get; set; }

    /// <summary>Menu shown when the column header is double-clicked (<c>headerDblClickMenu</c>). The items' actions receive the column (<see cref="GridComponentKind.Column"/>).</summary>
    public IList<GridMenuItem>? HeaderDblClickMenu { get; set; }

    /// <summary>Builds the menu for the column header is double-clicked (<c>headerDblClickMenu: function(e, component)</c>); takes precedence over <see cref="HeaderDblClickMenu"/>. Return null or an empty list to show no menu.</summary>
    public Func<GridComponent, IList<GridMenuItem>?>? HeaderDblClickMenuFunction { get; set; }

    /// <summary>Menu shown when a cell of the column is right-clicked (<c>contextMenu</c>). The items' actions receive the cell (<see cref="GridComponentKind.Cell"/>).</summary>
    public IList<GridMenuItem>? ContextMenu { get; set; }

    /// <summary>Builds the menu for a cell of the column is right-clicked (<c>contextMenu: function(e, component)</c>); takes precedence over <see cref="ContextMenu"/>. Return null or an empty list to show no menu.</summary>
    public Func<GridComponent, IList<GridMenuItem>?>? ContextMenuFunction { get; set; }

    /// <summary>Menu shown when a cell of the column is clicked (<c>clickMenu</c>). The items' actions receive the cell (<see cref="GridComponentKind.Cell"/>).</summary>
    public IList<GridMenuItem>? ClickMenu { get; set; }

    /// <summary>Builds the menu for a cell of the column is clicked (<c>clickMenu: function(e, component)</c>); takes precedence over <see cref="ClickMenu"/>. Return null or an empty list to show no menu.</summary>
    public Func<GridComponent, IList<GridMenuItem>?>? ClickMenuFunction { get; set; }

    /// <summary>Menu shown when a cell of the column is double-clicked (<c>dblClickMenu</c>). The items' actions receive the cell (<see cref="GridComponentKind.Cell"/>).</summary>
    public IList<GridMenuItem>? DblClickMenu { get; set; }

    /// <summary>Builds the menu for a cell of the column is double-clicked (<c>dblClickMenu: function(e, component)</c>); takes precedence over <see cref="DblClickMenu"/>. Return null or an empty list to show no menu.</summary>
    public Func<GridComponent, IList<GridMenuItem>?>? DblClickMenuFunction { get; set; }

    /// <summary>
    /// Text of the button drawn in the header when <see cref="HeaderMenu"/> or <see cref="HeaderPopup"/> is set
    /// (<c>headerMenuIcon</c>). Null draws a vertical ellipsis (upstream <c>&amp;vellip;</c>).
    /// </summary>
    public string? HeaderMenuIcon { get; set; }

    // ---- popup ----

    /// <summary>Text shown in a popup when the menu button drawn in the column header is clicked (<c>headerPopup</c>). Plain text: upstream accepts HTML here.</summary>
    public string? HeaderPopup { get; set; }

    /// <summary>
    /// Builds the popup content for the menu button drawn in the column header is clicked (<c>headerPopup: function(e, component, onRendered)</c>); takes precedence over
    /// <see cref="HeaderPopup"/>. Return a string for a text popup, or a control of the platform (a WinForms <c>Control</c>,
    /// a WPF <c>UIElement</c>, an Avalonia <c>Control</c>) to show it as the content; return null to show nothing.
    /// The function receives the column (<see cref="GridComponentKind.Column"/>).
    /// </summary>
    public Func<GridComponent, object?>? HeaderPopupFunction { get; set; }

    /// <summary>Text shown in a popup when the column header is right-clicked (<c>headerContextPopup</c>). Plain text: upstream accepts HTML here.</summary>
    public string? HeaderContextPopup { get; set; }

    /// <summary>
    /// Builds the popup content for the column header is right-clicked (<c>headerContextPopup: function(e, component, onRendered)</c>); takes precedence over
    /// <see cref="HeaderContextPopup"/>. Return a string for a text popup, or a control of the platform (a WinForms <c>Control</c>,
    /// a WPF <c>UIElement</c>, an Avalonia <c>Control</c>) to show it as the content; return null to show nothing.
    /// The function receives the column (<see cref="GridComponentKind.Column"/>).
    /// </summary>
    public Func<GridComponent, object?>? HeaderContextPopupFunction { get; set; }

    /// <summary>Text shown in a popup when the column header is clicked (<c>headerClickPopup</c>). Plain text: upstream accepts HTML here.</summary>
    public string? HeaderClickPopup { get; set; }

    /// <summary>
    /// Builds the popup content for the column header is clicked (<c>headerClickPopup: function(e, component, onRendered)</c>); takes precedence over
    /// <see cref="HeaderClickPopup"/>. Return a string for a text popup, or a control of the platform (a WinForms <c>Control</c>,
    /// a WPF <c>UIElement</c>, an Avalonia <c>Control</c>) to show it as the content; return null to show nothing.
    /// The function receives the column (<see cref="GridComponentKind.Column"/>).
    /// </summary>
    public Func<GridComponent, object?>? HeaderClickPopupFunction { get; set; }

    /// <summary>Text shown in a popup when the column header is double-clicked (<c>headerDblClickPopup</c>). Plain text: upstream accepts HTML here.</summary>
    public string? HeaderDblClickPopup { get; set; }

    /// <summary>
    /// Builds the popup content for the column header is double-clicked (<c>headerDblClickPopup: function(e, component, onRendered)</c>); takes precedence over
    /// <see cref="HeaderDblClickPopup"/>. Return a string for a text popup, or a control of the platform (a WinForms <c>Control</c>,
    /// a WPF <c>UIElement</c>, an Avalonia <c>Control</c>) to show it as the content; return null to show nothing.
    /// The function receives the column (<see cref="GridComponentKind.Column"/>).
    /// </summary>
    public Func<GridComponent, object?>? HeaderDblClickPopupFunction { get; set; }

    /// <summary>Text shown in a popup when a cell of the column is right-clicked (<c>contextPopup</c>). Plain text: upstream accepts HTML here.</summary>
    public string? ContextPopup { get; set; }

    /// <summary>
    /// Builds the popup content for a cell of the column is right-clicked (<c>contextPopup: function(e, component, onRendered)</c>); takes precedence over
    /// <see cref="ContextPopup"/>. Return a string for a text popup, or a control of the platform (a WinForms <c>Control</c>,
    /// a WPF <c>UIElement</c>, an Avalonia <c>Control</c>) to show it as the content; return null to show nothing.
    /// The function receives the cell (<see cref="GridComponentKind.Cell"/>).
    /// </summary>
    public Func<GridComponent, object?>? ContextPopupFunction { get; set; }

    /// <summary>Text shown in a popup when a cell of the column is clicked (<c>clickPopup</c>). Plain text: upstream accepts HTML here.</summary>
    public string? ClickPopup { get; set; }

    /// <summary>
    /// Builds the popup content for a cell of the column is clicked (<c>clickPopup: function(e, component, onRendered)</c>); takes precedence over
    /// <see cref="ClickPopup"/>. Return a string for a text popup, or a control of the platform (a WinForms <c>Control</c>,
    /// a WPF <c>UIElement</c>, an Avalonia <c>Control</c>) to show it as the content; return null to show nothing.
    /// The function receives the cell (<see cref="GridComponentKind.Cell"/>).
    /// </summary>
    public Func<GridComponent, object?>? ClickPopupFunction { get; set; }

    /// <summary>Text shown in a popup when a cell of the column is double-clicked (<c>dblClickPopup</c>). Plain text: upstream accepts HTML here.</summary>
    public string? DblClickPopup { get; set; }

    /// <summary>
    /// Builds the popup content for a cell of the column is double-clicked (<c>dblClickPopup: function(e, component, onRendered)</c>); takes precedence over
    /// <see cref="DblClickPopup"/>. Return a string for a text popup, or a control of the platform (a WinForms <c>Control</c>,
    /// a WPF <c>UIElement</c>, an Avalonia <c>Control</c>) to show it as the content; return null to show nothing.
    /// The function receives the cell (<see cref="GridComponentKind.Cell"/>).
    /// </summary>
    public Func<GridComponent, object?>? DblClickPopupFunction { get; set; }

    /// <summary>Text of the header button when only <see cref="HeaderPopup"/> is set (<c>headerPopupIcon</c>). Null draws a vertical ellipsis.</summary>
    public string? HeaderPopupIcon { get; set; }

    /// <summary>Creates a shallow copy.</summary>
    public ColumnDefinition Clone()
    {
        var c = (ColumnDefinition)MemberwiseClone();
        if (Columns is not null) c.Columns = Columns.Select(x => x.Clone()).ToList();
        return c;
    }
}
