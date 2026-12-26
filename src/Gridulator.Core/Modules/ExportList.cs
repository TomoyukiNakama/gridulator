// Ported from Tabulator (MIT) src/js/modules/Export/ExportRow.js, ExportColumn.js and defaults/rowLookups.js
namespace Gridulator.Modules;

/// <summary>Which rows <see cref="ExportModule.GetExportList"/> and the HTML and xlsx exports use.</summary>
public enum ExportRowRange
{
    /// <summary>
    /// Rows that pass the filters, in sorted order, on every page, with group header rows, group calculation rows and
    /// expanded tree children as they are shown. Rows in collapsed groups are left out.
    /// </summary>
    Active,

    /// <summary>The rows of the current page, as they are shown (with group header rows and calculation rows).</summary>
    Display,

    /// <summary>The selected rows, in the order they were selected. No group rows.</summary>
    Selected,

    /// <summary>All data rows in load order, also filtered out ones. No group rows.</summary>
    All,

    /// <summary>
    /// The active cell range (<see cref="SelectRangeModule.ActiveRange"/>): its rows, and only its columns (plus the row
    /// header column, see <see cref="ExportOptions.RowHeaders"/>). Column group titles are not written. Nothing is
    /// exported when range selection is off or there is no range.
    /// </summary>
    Range,
}

/// <summary>The kind of an <see cref="ExportRow"/>.</summary>
public enum ExportRowKind
{
    /// <summary>A row of column titles. Column groups make more than one header row.</summary>
    Header,

    /// <summary>A group header row: one cell that spans every column.</summary>
    Group,

    /// <summary>A row of column calculation results.</summary>
    Calc,

    /// <summary>A data row.</summary>
    Row,
}

/// <summary>What <see cref="ExportModule.GetExportList"/>, <see cref="ExportModule.ToHtml"/> and the xlsx export include.</summary>
/// <remarks>Tabulator <c>downloadConfig</c> / <c>htmlOutputConfig</c>.</remarks>
public sealed class ExportOptions
{
    /// <summary>Which rows to export. Default <see cref="ExportRowRange.Active"/>.</summary>
    public ExportRowRange Range { get; set; } = ExportRowRange.Active;

    /// <summary>Include the column title rows. Default true.</summary>
    public bool ColumnHeaders { get; set; } = true;

    /// <summary>
    /// Include the row header column (<see cref="TableOptions.RowHeader"/>), when it is exported at all: like other
    /// columns it needs a field, or <see cref="ColumnDefinition.Download"/> = true. Default true.
    /// </summary>
    public bool RowHeaders { get; set; } = true;

    /// <summary>Include column group titles as extra header rows. When false, only the columns' own titles are used. Default true.</summary>
    public bool ColumnGroups { get; set; } = true;

    /// <summary>Include group header rows (when the table groups rows). Default true.</summary>
    public bool RowGroups { get; set; } = true;

    /// <summary>Include calculation rows (table and group calculations). Default true.</summary>
    public bool ColumnCalcs { get; set; } = true;

    /// <summary>Include tree children (when the table shows a tree). When false, only top-level rows are exported. Default true.</summary>
    public bool DataTree { get; set; } = true;

    /// <summary>
    /// <see cref="ExportModule.ToHtml"/> writes the formatted text of each cell (<see cref="ExportCell.Text"/>). When
    /// false it writes the value. Default true. The xlsx export always writes values.
    /// </summary>
    public bool FormatCells { get; set; } = true;
}

/// <summary>One row of an export (Tabulator <c>ExportRow</c>).</summary>
public sealed class ExportRow
{
    internal ExportRow(ExportRowKind kind, IReadOnlyList<ExportCell?> cells, DisplayRow? source, int indent)
    {
        Kind = kind;
        Cells = cells;
        Source = source;
        Indent = indent;
    }

    /// <summary>The kind of row.</summary>
    public ExportRowKind Kind { get; }

    /// <summary>
    /// The cells, one slot per exported column. A slot is null where a cell to the left or above spans over it
    /// (<see cref="ExportCell.ColumnSpan"/>, <see cref="ExportCell.RowSpan"/>), so slot <c>i</c> is always column <c>i</c>.
    /// </summary>
    public IReadOnlyList<ExportCell?> Cells { get; }

    /// <summary>The table row this row comes from: a <see cref="Gridulator.Row"/>, <see cref="GroupRow"/> or <see cref="CalcRow"/>. Null for header rows.</summary>
    public DisplayRow? Source { get; }

    /// <summary>Nesting depth: the group level for group rows, the tree level for data rows, otherwise 0.</summary>
    public int Indent { get; }
}

/// <summary>One cell of an <see cref="ExportRow"/> (Tabulator <c>ExportColumn</c>).</summary>
public sealed class ExportCell
{
    internal ExportCell(object? value, string text, Column? column, int columnSpan, int rowSpan, int depth)
    {
        Value = value;
        Text = text;
        Column = column;
        ColumnSpan = columnSpan;
        RowSpan = rowSpan;
        Depth = depth;
    }

    /// <summary>
    /// The value: the title for header cells, the group key for group cells, the calculation result for calculation
    /// cells, and for data cells the field value after the column's <see cref="ColumnDefinition.Accessor"/> (called
    /// with type "download").
    /// </summary>
    public object? Value { get; }

    /// <summary>
    /// The value as text, as the table shows it: the title, the group header text, or the output of the column's
    /// formatter (calculation cells use the calculation formatter).
    /// </summary>
    public string Text { get; }

    /// <summary>The column. Null for the cell of a group row.</summary>
    public Column? Column { get; }

    /// <summary>How many columns the cell covers (column group titles and group rows cover more than one).</summary>
    public int ColumnSpan { get; }

    /// <summary>How many header rows the cell covers (a column title next to a column group covers more than one).</summary>
    public int RowSpan { get; }

    /// <summary>For header cells, the depth of the column: 1 for a column, more for a column group. Otherwise 1.</summary>
    public int Depth { get; }
}
