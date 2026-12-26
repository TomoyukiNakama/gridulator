namespace Gridulator;

/// <summary>Sort direction (Tabulator "asc" / "desc" / "none").</summary>
public enum SortDirection
{
    /// <summary>Not sorted.</summary>
    None,

    /// <summary>Ascending.</summary>
    Asc,

    /// <summary>Descending.</summary>
    Desc,
}

/// <summary>How columns that do not fit the table width are handled (Tabulator <c>responsiveLayout</c> option).</summary>
public enum ResponsiveLayoutMode
{
    /// <summary>Columns are not hidden (upstream <c>false</c>).</summary>
    None,

    /// <summary>Columns that do not fit are hidden (upstream <c>"hide"</c>).</summary>
    Hide,

    /// <summary>
    /// Columns that do not fit are hidden and their values are listed under each row (upstream <c>"collapse"</c>). A
    /// column with the <c>"responsiveCollapse"</c> formatter shows a button that opens and closes the list of a row.
    /// </summary>
    Collapse,
}

/// <summary>Column layout mode (Tabulator <c>layout</c> option).</summary>
public enum LayoutMode
{
    /// <summary>Columns sized to their data ("fitData").</summary>
    FitData,

    /// <summary>Sized to data; the last column fills remaining space ("fitDataFill").</summary>
    FitDataFill,

    /// <summary>Sized to data; the last column stretches to fill the table ("fitDataStretch").</summary>
    FitDataStretch,

    /// <summary>Sized to data; the table shrinks to fit its columns ("fitDataTable").</summary>
    FitDataTable,

    /// <summary>Columns share the table width ("fitColumns").</summary>
    FitColumns,
}

/// <summary>Horizontal alignment of cell content (Tabulator <c>hozAlign</c>).</summary>
public enum HorizontalAlign
{
    /// <summary>Left.</summary>
    Left,

    /// <summary>Center.</summary>
    Center,

    /// <summary>Right.</summary>
    Right,
}

/// <summary>Vertical alignment of cell content (Tabulator <c>vertAlign</c>).</summary>
public enum VerticalAlign
{
    /// <summary>Top.</summary>
    Top,

    /// <summary>Middle.</summary>
    Middle,

    /// <summary>Bottom.</summary>
    Bottom,
}

/// <summary>Which rows <see cref="GridTable.GetRows"/> returns (Tabulator <c>getRows</c> range).</summary>
public enum RowRange
{
    /// <summary>All data rows in load order.</summary>
    All,

    /// <summary>Rows that pass the filters, in sorted order.</summary>
    Active,

    /// <summary>Rows in display order: current page, expanded groups and tree children.</summary>
    Display,
}

/// <summary>Where new rows are inserted (Tabulator <c>addRowPos</c>).</summary>
public enum AddRowPosition
{
    /// <summary>Append at the end.</summary>
    Bottom,

    /// <summary>Insert at the start.</summary>
    Top,
}

/// <summary>What starts editing a cell (Tabulator <c>editTriggerEvent</c>).</summary>
public enum EditTrigger
{
    /// <summary>
    /// Editing starts when the cell gets focus: a click, Tab / Shift+Tab, or setting the control's <c>FocusedCell</c>
    /// (upstream <c>"focus"</c>, the default). The arrow keys, Page Up/Down and Home/End move the focus without editing.
    /// </summary>
    Focus,

    /// <summary>Editing starts on a click only (upstream <c>"click"</c>). Moving the focus by keys or code does not edit.</summary>
    Click,

    /// <summary>Editing starts on a double click (upstream <c>"dblclick"</c>).</summary>
    DoubleClick,
}

/// <summary>Kind of item in the display row list.</summary>
public enum DisplayRowKind
{
    /// <summary>A data row.</summary>
    Data,

    /// <summary>A group header.</summary>
    Group,

    /// <summary>A calculation row (group or table level).</summary>
    Calc,
}

/// <summary>Frozen side of a column.</summary>
public enum FrozenSide
{
    /// <summary>Not frozen.</summary>
    None,

    /// <summary>Frozen to the left edge.</summary>
    Left,

    /// <summary>Frozen to the right edge.</summary>
    Right,
}

/// <summary>Where column calculations are shown (Tabulator <c>columnCalcs</c>).</summary>
public enum ColumnCalcsMode
{
    /// <summary>Table and group level, also while grouped (<c>"both"</c>).</summary>
    Both,

    /// <summary>Only at table level (<c>"table"</c>).</summary>
    Table,

    /// <summary>
    /// The default. In groups while the table is grouped, at table level while it is not (upstream
    /// <c>columnCalcs: true</c>, the upstream default):
    /// turning grouping off with <see cref="Modules.GroupRowsModule.SetGroupBy()"/> brings the table-level rows back
    /// (upstream <c>reinitializeCalcs</c>).
    /// </summary>
    Group,

    /// <summary>Disabled.</summary>
    None,
}
