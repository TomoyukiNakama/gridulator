// Default values from Tabulator (MIT) src/scss/tabulator.scss
namespace Gridulator.Rendering;

/// <summary>
/// Colors, fonts and metrics shared by all platforms. Defaults follow Tabulator's base theme.
/// </summary>
public sealed class GridTheme
{
    /// <summary>Table background ($backgroundColor).</summary>
    public GridColor Background { get; set; } = GridColor.Parse("#888");

    /// <summary>Outer border ($borderColor).</summary>
    public GridColor Border { get; set; } = GridColor.Parse("#999");

    /// <summary>Header background ($headerBackgroundColor).</summary>
    public GridColor HeaderBackground { get; set; } = GridColor.Parse("#e6e6e6");

    /// <summary>Header text ($headerTextColor).</summary>
    public GridColor HeaderText { get; set; } = GridColor.Parse("#555");

    /// <summary>Header cell borders ($headerBorderColor).</summary>
    public GridColor HeaderBorder { get; set; } = GridColor.Parse("#aaa");

    /// <summary>Line under the header ($headerSeparatorColor).</summary>
    public GridColor HeaderSeparator { get; set; } = GridColor.Parse("#999");

    /// <summary>Active sort arrow ($sortArrowActive).</summary>
    public GridColor SortArrowActive { get; set; } = GridColor.Parse("#666");

    /// <summary>Inactive sort arrow ($sortArrowInactive).</summary>
    public GridColor SortArrowInactive { get; set; } = GridColor.Parse("#bbb");

    /// <summary>Tick color ($tickColor).</summary>
    public GridColor Tick { get; set; } = GridColor.Parse("#2DC214");

    /// <summary>Cross color ($crossColor).</summary>
    public GridColor Cross { get; set; } = GridColor.Parse("#CE1515");

    /// <summary>Row background ($rowBackgroundColor).</summary>
    public GridColor RowBackground { get; set; } = GridColor.Parse("#fff");

    /// <summary>Alternate (even) row background ($rowAltBackgroundColor).</summary>
    public GridColor RowAltBackground { get; set; } = GridColor.Parse("#EFEFEF");

    /// <summary>Row/cell borders ($rowBorderColor).</summary>
    public GridColor RowBorder { get; set; } = GridColor.Parse("#aaa");

    /// <summary>Row text ($rowTextColor).</summary>
    public GridColor RowText { get; set; } = GridColor.Parse("#333");

    /// <summary>Hovered row background ($rowHoverBackground).</summary>
    public GridColor RowHoverBackground { get; set; } = GridColor.Parse("#bbb");

    /// <summary>Selected row background ($rowSelectedBackground).</summary>
    public GridColor RowSelectedBackground { get; set; } = GridColor.Parse("#9ABCEA");

    /// <summary>Selected and hovered row ($rowSelectedBackgroundHover).</summary>
    public GridColor RowSelectedBackgroundHover { get; set; } = GridColor.Parse("#769BCC");

    /// <summary>Editing cell border ($editBoxColor).</summary>
    public GridColor EditBox { get; set; } = GridColor.Parse("#1D68CD");

    /// <summary>Validation error ($errorColor).</summary>
    public GridColor Error { get; set; } = GridColor.Parse("#dd0000");

    /// <summary>Footer background ($footerBackgroundColor).</summary>
    public GridColor FooterBackground { get; set; } = GridColor.Parse("#e6e6e6");

    /// <summary>Footer text ($footerTextColor).</summary>
    public GridColor FooterText { get; set; } = GridColor.Parse("#555");

    /// <summary>Footer border ($footerBorderColor).</summary>
    public GridColor FooterBorder { get; set; } = GridColor.Parse("#aaa");

    /// <summary>Active page button text ($footerActiveColor).</summary>
    public GridColor FooterActive { get; set; } = GridColor.Parse("#d00");

    /// <summary>Focused cell outline ($rangeBorderColor).</summary>
    public GridColor FocusBorder { get; set; } = GridColor.Parse("#2975DD");

    /// <summary>Border of a selected cell range and of its active cell ($rangeBorderColor).</summary>
    public GridColor RangeBorder { get; set; } = GridColor.Parse("#2975DD");

    /// <summary>Header background of the columns a cell range covers ($rangeHeaderHighlightBackground).</summary>
    public GridColor RangeHeaderHighlightBackground { get; set; } = GridColor.Parse("#D6D6D6");

    /// <summary>Header text of the columns a cell range covers ($rangeHeaderTextHighlightBackground).</summary>
    public GridColor RangeHeaderHighlightText { get; set; } = GridColor.Parse("#000");

    /// <summary>
    /// Header background of the columns selected whole, and range row header cells of rows selected whole
    /// ($rangeHeaderSelectedBackground).
    /// </summary>
    public GridColor RangeHeaderSelectedBackground { get; set; } = GridColor.Parse("#3876ca");

    /// <summary>Header text of the columns and rows selected whole ($rangeHeaderSelectedTextColor).</summary>
    public GridColor RangeHeaderSelectedText { get; set; } = GridColor.Parse("#FFFFFF");

    /// <summary>Group header background.</summary>
    public GridColor GroupBackground { get; set; } = GridColor.Parse("#ccc");

    /// <summary>Group header text.</summary>
    public GridColor GroupText { get; set; } = GridColor.Parse("#333");

    /// <summary>Calc row background.</summary>
    public GridColor CalcBackground { get; set; } = GridColor.Parse("#e6e6e6");

    /// <summary>Placeholder text.</summary>
    public GridColor PlaceholderText { get; set; } = GridColor.Parse("#ccc");

    /// <summary>Link text.</summary>
    public GridColor Link { get; set; } = GridColor.Parse("#1D68CD");

    /// <summary>Star color.</summary>
    public GridColor Star { get; set; } = GridColor.Parse("#FFEA00");

    /// <summary>Empty star outline.</summary>
    public GridColor StarEmpty { get; set; } = GridColor.Parse("#999");

    /// <summary>Cell font ($textSize 14px).</summary>
    public GridFont CellFont { get; set; } = new("Segoe UI", 14);

    /// <summary>Header font (bold, as upstream).</summary>
    public GridFont HeaderFont { get; set; } = new("Segoe UI", 14, bold: true);

    /// <summary>Horizontal cell padding (upstream 4px).</summary>
    public double CellPaddingX { get; set; } = 4;

    /// <summary>Vertical cell padding (upstream 4px).</summary>
    public double CellPaddingY { get; set; } = 4;

    /// <summary>Header padding ($headerMargin 4px).</summary>
    public double HeaderPadding { get; set; } = 4;

    /// <summary>Space reserved for the sort arrow in sortable headers.</summary>
    public double SortArrowWidth { get; set; } = 18;

    /// <summary>Height of a header filter input row.</summary>
    public double HeaderFilterHeight { get; set; } = 26;

    /// <summary>Footer (pagination bar) height.</summary>
    public double FooterHeight { get; set; } = 34;

    /// <summary>Width of the column resize hit zone at header edges.</summary>
    public double ResizeHandleWidth { get; set; } = 6;

    /// <summary>Indentation per group level.</summary>
    public double GroupIndent { get; set; } = 20;

    /// <summary>Stripe even rows with <see cref="RowAltBackground"/>.</summary>
    public bool StripedRows { get; set; } = true;

    /// <summary>Highlight the row under the mouse.</summary>
    public bool HoverHighlight { get; set; } = true;

    /// <summary>A copy of the default theme.</summary>
    public static GridTheme Default => new();

    /// <summary>A dark theme (based on Tabulator "midnight").</summary>
    public static GridTheme Midnight => new()
    {
        Background = GridColor.Parse("#222"),
        Border = GridColor.Parse("#333"),
        HeaderBackground = GridColor.Parse("#333"),
        HeaderText = GridColor.Parse("#fff"),
        HeaderBorder = GridColor.Parse("#aaa"),
        HeaderSeparator = GridColor.Parse("#999"),
        RowBackground = GridColor.Parse("#666"),
        RowAltBackground = GridColor.Parse("#444"),
        RowBorder = GridColor.Parse("#888"),
        RowText = GridColor.Parse("#fff"),
        RowHoverBackground = GridColor.Parse("#999"),
        RowSelectedBackground = GridColor.Parse("#000"),
        RowSelectedBackgroundHover = GridColor.Parse("#888"),
        FooterBackground = GridColor.Parse("#222"),
        FooterText = GridColor.Parse("#ccc"),
        FooterBorder = GridColor.Parse("#aaa"),
        GroupBackground = GridColor.Parse("#555"),
        GroupText = GridColor.Parse("#fff"),
        CalcBackground = GridColor.Parse("#373737"),
        SortArrowActive = GridColor.Parse("#ddd"),
        SortArrowInactive = GridColor.Parse("#777"),
        PlaceholderText = GridColor.Parse("#888"),
        Link = GridColor.Parse("#8cc4ff"),
        RangeBorder = GridColor.Parse("#ccc"),
        RangeHeaderHighlightBackground = GridColor.Parse("#999"),
        RangeHeaderHighlightText = GridColor.Parse("#000"),
        RangeHeaderSelectedBackground = GridColor.Parse("#ccc"),
        RangeHeaderSelectedText = GridColor.Parse("#333"),
    };
}
