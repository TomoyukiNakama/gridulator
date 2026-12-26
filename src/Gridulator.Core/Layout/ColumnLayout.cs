// Ported from Tabulator (MIT) src/js/modules/Layout/Layout.js and defaults/modes/*.js
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.Layout;

/// <summary>Computes column widths for the table's <see cref="LayoutMode"/>.</summary>
internal static class ColumnLayout
{
    /// <summary>Rows sampled when sizing columns to their data (upstream measures the rendered rows).</summary>
    public const int SampleRows = 200;

    /// <summary>Applies the layout mode. <paramref name="tableWidth"/> is the width available to columns.</summary>
    /// <param name="table">The table.</param>
    /// <param name="tableWidth">Available width in DIPs (the view, excluding a vertical scroll bar).</param>
    /// <param name="measurer">Text measurer.</param>
    /// <param name="force">Recompute widths of columns sized from data even if already sized.</param>
    /// <param name="percentBase">
    /// Width that percentage widths ("20%") are taken of, outside <see cref="LayoutMode.FitColumns"/>. Upstream
    /// <c>Column.setWidthActual</c> uses the table element's <c>clientWidth</c>, which includes the vertical scroll bar;
    /// <c>fitColumns.js</c> uses the row holder's width without it. Null uses <paramref name="tableWidth"/>.
    /// </param>
    public static void Apply(GridTable table, double tableWidth, ITextMeasurer measurer, bool force, double? percentBase = null)
    {
        if (table is null) throw new ArgumentNullException(nameof(table));
        if (measurer is null) throw new ArgumentNullException(nameof(measurer));
        var columns = table.Columns.VisibleLeaves;
        var mode = table.Options.Layout;

        if (mode == LayoutMode.FitColumns)
        {
            // Upstream fitColumns calls responsiveLayout.update(), which compares getFlexBaseWidth() with the table width.
            if (table.Responsive.Update(tableWidth, () => FlexBaseWidth(table.Columns.VisibleLeaves, tableWidth))) columns = table.Columns.VisibleLeaves;
            FitColumns(table, columns, tableWidth, measurer);
            return;
        }

        var basis = percentBase ?? tableWidth;

        // fitDataFill / fitDataTable (fitDataGeneral.js) call reinitializeWidth() on every layout, so a percentage width
        // follows the table width. fitData only does so when forced, and fitDataStretch skips columns whose width was set
        // (setWidth marks them widthFixed), so there a percentage width is taken once.
        // Differs from Tabulator: a column the user resized keeps its width here (upstream fitDataFill/fitDataTable reset it
        // to its data width on every table resize).
        var followPercent = mode is LayoutMode.FitDataFill or LayoutMode.FitDataTable;
        foreach (var c in columns)
        {
            if (c.WidthFixed) continue;
            if (force || c.Width <= 0 || (followPercent && c.Definition.Width is { IsPercent: true }))
                c.Width = InitialWidth(table, c, basis, measurer);
        }

        // Upstream fitData / fitDataGeneral / fitDataStretch call responsiveLayout.update() after sizing the columns
        // (fitDataStretch with the last column at its data width).
        if (table.Options.ResponsiveLayout != ResponsiveLayoutMode.None || table.Responsive.HiddenColumns.Count > 0)
        {
            if (mode == LayoutMode.FitDataStretch && columns.Count > 0 && !columns[columns.Count - 1].WidthFixed)
                columns[columns.Count - 1].Width = InitialWidth(table, columns[columns.Count - 1], basis, measurer);
            if (table.Responsive.Update(tableWidth, () => table.Columns.VisibleLeaves.Sum(c => c.Width)))
            {
                columns = table.Columns.VisibleLeaves;
                foreach (var c in columns)
                {
                    if (!c.WidthFixed && c.Width <= 0) c.Width = InitialWidth(table, c, basis, measurer);
                }
            }
        }

        if (mode == LayoutMode.FitDataStretch && columns.Count > 0)
        {
            // fitDataStretch.js: gap = tableWidth - colsWidth + lastCol.getWidth(); stretch when positive, otherwise
            // reinitializeWidth() (back to the data width, even after a user resize).
            var last = columns[columns.Count - 1];
            if (!last.WidthFixed) last.Width = InitialWidth(table, last, basis, measurer);
            var colsWidth = columns.Sum(c => c.Width);
            var gap = tableWidth - colsWidth + last.Width;
            if (gap > 0)
            {
                last.Width = ColumnManager.Clamp(last, Math.Max(gap, last.MinWidth));
            }
            else if (last.WidthFixed)
            {
                last.WidthFixed = false;
                last.Width = InitialWidth(table, last, basis, measurer);
            }
        }
    }

    /// <summary>Width from the definition, or measured from header and data (Tabulator <c>reinitializeWidth</c>).</summary>
    /// <param name="table">The table.</param>
    /// <param name="column">The column.</param>
    /// <param name="tableWidth">The width percentage widths are taken of.</param>
    /// <param name="measurer">Measures header and cell text.</param>
    /// <param name="force">
    /// Tabulator <c>reinitializeWidth(true)</c> (double-click on a resize handle): ignore the definition's width
    /// (pixel or percentage) and <see cref="ColumnDefinition.MaxInitialWidth"/>, and fit the column to its header and data.
    /// </param>
    public static double InitialWidth(GridTable table, Column column, double tableWidth, ITextMeasurer measurer, bool force = false)
    {
        if (table is null) throw new ArgumentNullException(nameof(table));
        if (column is null) throw new ArgumentNullException(nameof(column));
        double width;
        if (column.Definition.Width is { } w && !force)
        {
            width = w.Resolve(tableWidth);
        }
        else
        {
            width = Math.Max(HeaderWidth(table, column, measurer), DataWidth(table, column, measurer));
            // Upstream fitToData applies maxInitialWidth only when not forced.
            if (!force && column.Definition.MaxInitialWidth is { } mi && width > mi) width = mi;
        }

        return ColumnManager.Clamp(column, Math.Ceiling(width));
    }

    /// <summary>Width needed by the header title (and sort arrow / header filter).</summary>
    public static double HeaderWidth(GridTable table, Column column, ITextMeasurer measurer)
    {
        var theme = table.Theme;
        var width = measurer.MeasureWidth(column.Title, theme.HeaderFont) + (2 * theme.HeaderPadding) + 1;
        if (column.IsSortable) width += theme.SortArrowWidth;
        width += MenuModule.HeaderButtonWidth(column, theme, measurer);
        if (FilterModule.HasHeaderFilter(column)) width = Math.Max(width, 60);
        return width;
    }

    /// <summary>Width needed by the widest formatted value among sampled rows.</summary>
    public static double DataWidth(GridTable table, Column column, ITextMeasurer measurer)
    {
        var theme = table.Theme;
        double max = 0;
        // Upstream Column.fitToData measures column.cells: the rendered rows, including the frozen rows.
        var rows = table.FrozenRows.Rows.Concat(table.RowManager.DisplayRows.OfType<Row>()).Take(SampleRows);
        foreach (var row in rows)
        {
            var content = table.Format.Format(row.GetCell(column));
            max = Math.Max(max, ContentWidth(content, theme, measurer));
        }

        // Upstream ColumnCalcs.generateRow pushes the calc cells into column.cells too, so fitToData measures them.
        // They are bold (.tabulator-calcs { font-weight: bold }) and use the calc formatter, as GridPainter draws them.
        var calcFont = theme.CellFont.With(bold: true);
        foreach (var calc in new[] { table.Calcs.TopRow, table.Calcs.BottomRow })
        {
            if (calc is not null) max = Math.Max(max, ContentWidth(table.Format.FormatCalc(calc, column), theme, measurer, calcFont));
        }

        return max + (2 * theme.CellPaddingX) + 1;
    }

    /// <summary>Natural width of formatted content.</summary>
    public static double ContentWidth(CellContent content, GridTheme theme, ITextMeasurer measurer)
    {
        if (theme is null) throw new ArgumentNullException(nameof(theme));
        return ContentWidth(content, theme, measurer, theme.CellFont);
    }

    // baseFont: the cell font (bold for calc rows); text content may add bold or italic to it.
    private static double ContentWidth(CellContent content, GridTheme theme, ITextMeasurer measurer, GridFont baseFont) => content switch
    {
        TextContent t when !t.Wrap => measurer.MeasureWidth(t.Text, baseFont.With(bold: t.Bold ? true : null, italic: t.Italic ? true : null)),
        TextContent => 100,
        StarContent s => s.Stars * 16,
        ProgressContent => 60,
        ToggleContent => 32,
        TrafficLightContent or TickCrossContent or GlyphContent or CheckboxContent => 16,
        ImageContent i => i.Width ?? 50,
        _ => 0,
    };

    // Upstream ColumnManager.getFlexBaseWidth: the width the visible columns need at least (their set width or their
    // minimum width, whichever is larger).
    private static double FlexBaseWidth(IReadOnlyList<Column> columns, double totalWidth) =>
        columns.Sum(c => Math.Max(c.Definition.Width is { } w ? w.Resolve(totalWidth) : 0, c.MinWidth));

    private static void FitColumns(GridTable table, IReadOnlyList<Column> columns, double totalWidth, ITextMeasurer measurer)
    {
        double fixedWidth = 0;
        double flexGrowUnits = 0;
        double flexShrinkUnits = 0;
        var flex = new List<Item>();
        var fixedShrink = new List<Item>();

        foreach (var column in columns)
        {
            var minWidth = column.MinWidth;
            if (column.WidthFixed || column.Definition.Width is not null)
            {
                var colWidth = column.WidthFixed ? column.Width : column.Definition.Width!.Value.Resolve(totalWidth);
                fixedWidth += Math.Max(colWidth, minWidth);
                if (column.Definition.WidthShrink > 0)
                {
                    fixedShrink.Add(new Item(column, Math.Max(colWidth, minWidth)));
                    flexShrinkUnits += column.Definition.WidthShrink;
                }
                else
                {
                    column.Width = ColumnManager.Clamp(column, colWidth);
                }
            }
            else
            {
                flex.Add(new Item(column, 0));
                flexGrowUnits += Grow(column);
            }
        }

        var flexWidth = totalWidth - fixedWidth;
        var flexColWidth = flexGrowUnits > 0 ? Math.Floor(flexWidth / flexGrowUnits) : 0;
        var gapFill = ScaleColumns(flex, flexWidth, flexColWidth, false, flexGrowUnits);
        if (flex.Count > 0 && gapFill > 0) flex[flex.Count - 1].Width += gapFill;
        foreach (var c in flex) flexWidth -= c.Width;

        var overflowWidth = Math.Abs(gapFill) + flexWidth;
        if (overflowWidth > 0 && flexShrinkUnits > 0)
        {
            gapFill = ScaleColumns(fixedShrink, overflowWidth, Math.Floor(overflowWidth / flexShrinkUnits), true, flexShrinkUnits);
        }

        if (gapFill != 0 && fixedShrink.Count > 0) fixedShrink[fixedShrink.Count - 1].Width -= gapFill;

        foreach (var c in flex) c.Column.Width = ColumnManager.Clamp(c.Column, c.Width);
        foreach (var c in fixedShrink) c.Column.Width = ColumnManager.Clamp(c.Column, c.Width);
    }

    private static double Grow(Column c) => c.Definition.WidthGrow > 0 ? c.Definition.WidthGrow : 1;

    private static double ShrinkUnits(Column c) => c.Definition.WidthShrink > 0 ? c.Definition.WidthShrink : 1;

    // Port of the recursive scaleColumns helper in fitColumns.js.
    private static double ScaleColumns(List<Item> columns, double freeSpace, double colWidth, bool shrink, double units)
    {
        var oversize = new List<Item>();
        var undersize = new List<Item>();
        double oversizeSpace = 0;
        double changeUnits = 0;
        var remainingUnits = units;

        double CalcGrow(Item c) => colWidth * Grow(c.Column);
        double CalcShrink(Item c) => c.Width - (colWidth * c.Column.Definition.WidthShrink);

        foreach (var col in columns)
        {
            var width = shrink ? CalcShrink(col) : CalcGrow(col);
            if (col.Column.MinWidth >= width)
            {
                oversize.Add(col);
            }
            else if (col.Column.MaxWidth is { } max && max < width)
            {
                col.Width = max;
                freeSpace -= max;
                remainingUnits -= shrink ? ShrinkUnits(col.Column) : Grow(col.Column);
                if (remainingUnits > 0) colWidth = Math.Floor(freeSpace / remainingUnits);
            }
            else
            {
                undersize.Add(col);
                changeUnits += shrink ? ShrinkUnits(col.Column) : Grow(col.Column);
            }
        }

        double gap;
        if (oversize.Count > 0)
        {
            foreach (var col in oversize)
            {
                oversizeSpace += shrink ? col.Width - col.Column.MinWidth : col.Column.MinWidth;
                col.Width = col.Column.MinWidth;
            }

            var remainingSpace = freeSpace - oversizeSpace;
            var nextColWidth = changeUnits > 0 ? Math.Floor(remainingSpace / changeUnits) : remainingSpace;
            gap = ScaleColumns(undersize, remainingSpace, nextColWidth, shrink, changeUnits);
        }
        else
        {
            gap = changeUnits > 0 ? freeSpace - (Math.Floor(freeSpace / changeUnits) * changeUnits) : freeSpace;
            foreach (var col in undersize) col.Width = shrink ? CalcShrink(col) : CalcGrow(col);
        }

        return gap;
    }

    private sealed class Item
    {
        public Item(Column column, double width)
        {
            Column = column;
            Width = width;
        }

        public Column Column { get; }

        public double Width { get; set; }
    }
}
