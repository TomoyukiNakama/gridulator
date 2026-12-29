// Visual rules follow Tabulator's base theme (MIT) src/scss/tabulator.scss.
using Gridulator.Data;
using Gridulator.Modules;

namespace Gridulator.Rendering;

/// <summary>Paints a <see cref="GridView"/> onto an <see cref="IGridCanvas"/>. Shared by all platforms.</summary>
internal static class GridPainter
{
    private static readonly GridColor HoverOverlay = new(26, 0, 0, 0);
    private static readonly GridColor GroupBorder = GridColor.Parse("#999");
    private static readonly GridColor White = GridColor.Parse("#fff");
    private static readonly GridColor CheckboxBorder = GridColor.Parse("#767676");
    private static readonly GridColor CheckboxChecked = GridColor.Parse("#0075ff");
    private static readonly GridColor StarStroke = GridColor.Parse("#C1AB60");
    private static readonly GridColor StarInactive = GridColor.Parse("#D2D2D2");
    private static readonly GridColor StarInactiveStroke = GridColor.Parse("#686868");
    private static readonly GridColor ResizeGuide = GridColor.Parse("#999");
    private static readonly GridColor ToggleBackground = GridColor.Parse("#666");

    /// <summary>Paints the whole grid.</summary>
    public static void Paint(IGridCanvas canvas, GridView view)
    {
        if (canvas is null) throw new ArgumentNullException(nameof(canvas));
        if (view is null) throw new ArgumentNullException(nameof(view));
        view.Update();
        var theme = view.Theme;
        // TableWidth is narrower than the view only with FitDataTable: the area right of the columns stays unpainted.
        var full = new GridRect(0, 0, view.TableWidth, view.ViewportHeight);
        if (full.IsEmpty) return;

        canvas.PushClip(full);
        canvas.FillRectangle(full, theme.Background);
        PaintBody(canvas, view);
        if (view.FrozenRowsHeight > 0) PaintFrozenRows(canvas, view);
        if (view.TopCalcHeight > 0 && view.Table.Calcs.TopRow is { } top) PaintCalcBand(canvas, view, top, view.TopCalcRect);
        if (view.BottomCalcHeight > 0 && view.Table.Calcs.BottomRow is { } bottom) PaintCalcBand(canvas, view, bottom, view.BottomCalcRect);
        if (view.HeaderHeight > 0) PaintHeader(canvas, view);
        if (view.FooterHeight > 0) PaintFooter(canvas, view);
        PaintColumnDrag(canvas, view);

        // Upstream .tabulator-row-resize-guide: a line where the bottom edge of the row will be.
        if (view.RowResizeGuideY is { } guideY) canvas.FillRectangle(new GridRect(0, guideY - 1, view.TableWidth, 2), ResizeGuide);
        canvas.DrawRectangle(full, theme.Border, 1);
        canvas.PopClip();
        PaintPageSizeMenu(canvas, view);
    }

    private static bool RowsFillWidth(GridView view) =>
        view.Table.Options.Layout is LayoutMode.FitDataFill or LayoutMode.FitDataStretch or LayoutMode.FitColumns or LayoutMode.FitDataTable;

    private static double RowWidth(GridView view) =>
        RowsFillWidth(view) ? view.TableWidth : Math.Min(view.ViewportWidth, view.RightFrozenStart + view.FrozenRightWidth);

    // ---------------- body ----------------

    private static void PaintBody(IGridCanvas canvas, GridView view)
    {
        var body = view.BodyRect;
        if (body.IsEmpty) return;
        var theme = view.Theme;
        canvas.PushClip(body);
        var (first, last) = view.VisibleRowRange();
        for (var i = first; i <= last; i++)
        {
            var row = view.Rows[i];
            var rect = new GridRect(0, view.GetRowViewTop(i), RowWidth(view), view.GetRowHeight(row));
            switch (row)
            {
                case Row data:
                    PaintDataRow(canvas, view, data, i, rect);
                    break;
                case GroupRow group:
                    PaintGroupRow(canvas, view, group, new GridRect(0, rect.Y, view.TableWidth, rect.Height));
                    break;
                case CalcRow calc:
                    PaintCalcRow(canvas, view, calc, rect);
                    break;
            }
        }

        if (view.Rows.Count == 0 && !string.IsNullOrEmpty(view.Table.Options.Placeholder))
        {
            canvas.DrawText(view.Table.Options.Placeholder!, theme.CellFont.With(bold: true), theme.PlaceholderText, body.Deflate(10, 10), HorizontalAlign.Center, VerticalAlign.Middle);
        }

        PaintFillHandle(canvas, view);
        PaintRowDrag(canvas, view);
        canvas.PopClip();
    }

    // Upstream MoveRows shows an empty placeholder row where the row will go and the row itself following the pointer
    // (.tabulator-moving: border top and bottom). Differs from Tabulator: the rows do not shift; the row's own place is
    // dimmed and a line marks where it will go.
    private static void PaintRowDrag(IGridCanvas canvas, GridView view)
    {
        if (view.RowDrag is not { } drag) return;
        var theme = view.Theme;
        var body = view.BodyRect;
        var index = view.IndexOf(drag.Row);
        var height = view.GetRowHeight(drag.Row);
        if (index >= 0) canvas.FillRectangle(new GridRect(0, view.GetRowViewTop(index), RowWidth(view), height), theme.Background.WithAlpha(170));

        var ghostY = Math.Max(body.Y, Math.Min(body.Bottom - height, drag.PointerY - drag.OffsetY));
        var ghost = new GridRect(0, ghostY, RowWidth(view), height);
        PaintDataRow(canvas, view, drag.Row, Math.Max(0, index), ghost);
        canvas.FillRectangle(new GridRect(0, ghost.Y, ghost.Width, 1), theme.Border);
        canvas.FillRectangle(new GridRect(0, ghost.Bottom - 1, ghost.Width, 1), theme.Border);

        // The drop line goes over the ghost: the ghost follows the pointer and would otherwise hide the line.
        if (drag.Target is { } target && view.IndexOf(target) is var t and >= 0)
        {
            var top = view.GetRowViewTop(t);
            var y = drag.After ? top + view.GetRowHeight(target) : top;
            canvas.FillRectangle(new GridRect(0, y - 1, RowWidth(view), 3), theme.FocusBorder);
        }
    }

    // Upstream .tabulator-range-fill-handle: a 6px dot in $rangeHandleColor centred on the bottom right corner of the
    // active range. Drawn over the rows (it reaches 3px into the neighbouring cells), clipped like the corner cell.
    private static void PaintFillHandle(IGridCanvas canvas, GridView view)
    {
        if (view.Table.SelectRange.FillHandleCell is not { } cell) return;
        var rect = view.GetCellRect(cell);
        if (rect.IsEmpty) return;
        var handle = FillHandleRect(rect);
        var scrolls = cell.Column.Frozen == FrozenSide.None;
        if (scrolls) canvas.PushClip(view.ScrollingClip(handle.Y, handle.Height));
        canvas.FillEllipse(handle, view.Theme.RangeBorder);
        if (scrolls) canvas.PopClip();
    }

    /// <summary>Bounds of the fill handle for the bottom right cell of the active range.</summary>
    internal static GridRect FillHandleRect(GridRect cellRect) => new(cellRect.Right - 4, cellRect.Bottom - 3, 6, 6);

    // Upstream draws the frozen rows in a holder inside the header, below the top calc row; they are styled by their
    // index among the frozen rows (rowManager.styleRow(row, i)).
    private static void PaintFrozenRows(IGridCanvas canvas, GridView view)
    {
        var theme = view.Theme;
        var band = view.FrozenRowsRect;
        var limit = view.ViewportHeight - view.FooterHeight - view.BottomCalcHeight;
        var clip = new GridRect(band.X, band.Y, band.Width, Math.Max(0, Math.Min(band.Bottom, limit) - band.Y));
        if (clip.IsEmpty) return;
        canvas.PushClip(clip);
        canvas.FillRectangle(band, theme.Background);
        for (var i = 0; i < view.FrozenRows.Count; i++)
        {
            var row = view.FrozenRows[i];
            var rect = new GridRect(0, view.GetFrozenRowViewTop(i), RowWidth(view), view.GetRowHeight(row));
            if (rect.Y >= clip.Bottom) break;
            PaintDataRow(canvas, view, row, i, rect);
        }

        canvas.FillRectangle(new GridRect(0, band.Bottom - 1, view.TableWidth, 1), theme.HeaderSeparator);
        PaintFillHandle(canvas, view);
        canvas.PopClip();
    }

    private static GridColor RowBackground(GridView view, Row row, int index)
    {
        var theme = view.Theme;
        var hover = view.HoverRow == row && theme.HoverHighlight && view.Table.Selection.IsSelectable(row);
        if (row.IsSelected) return hover ? theme.RowSelectedBackgroundHover : theme.RowSelectedBackground;
        if (hover) return theme.RowHoverBackground;
        return theme.StripedRows && index % 2 == 1 ? theme.RowAltBackground : theme.RowBackground;
    }

    private static void PaintDataRow(IGridCanvas canvas, GridView view, Row row, int index, GridRect rect)
    {
        var background = RowBackground(view, row, index);
        canvas.FillRectangle(rect, background);
        var cells = new GridRect(rect.X, rect.Y, rect.Width, Math.Min(rect.Height, view.GetCellHeight(row)));
        ForEachColumn(view, cells, (column, cellRect, clip) =>
        {
            if (column.Frozen != FrozenSide.None) canvas.FillRectangle(cellRect, background);
            PaintCell(canvas, view, row.GetCell(column), cellRect, clip);
        });

        if (rect.Height > cells.Height) PaintCollapsed(canvas, view, row, new GridRect(rect.X, cells.Bottom, rect.Width, rect.Height - cells.Height));
    }

    // Upstream ResponsiveLayout formatCollapsedData: a table of the hidden columns, the title in bold and the value (as
    // the column's formatter shows it, with ResponsiveLayoutCollapseUseFormatters), under the row's cells. It does not
    // scroll sideways with the columns.
    private static void PaintCollapsed(IGridCanvas canvas, GridView view, Row row, GridRect area)
    {
        var theme = view.Theme;
        var columns = view.CollapsedColumns;
        if (columns.Count == 0) return;
        canvas.FillRectangle(new GridRect(area.X, area.Y, area.Width, 1), theme.RowBorder);
        var bold = theme.CellFont.With(bold: true);
        var titleWidth = columns.Max(c => view.Measurer.MeasureWidth(c.Title, bold)) + 10;
        var visible = Math.Min(area.Width, view.ViewportWidth);
        var y = area.Y + 1 + GridView.CollapsePadding;
        foreach (var column in columns)
        {
            var line = new GridRect(area.X + GridView.CollapsePadding, y, Math.Max(0, visible - (2 * GridView.CollapsePadding)), view.RowHeight);
            canvas.PushClip(line);
            canvas.DrawText(column.Title, bold, theme.RowText, new GridRect(line.X, line.Y, titleWidth, line.Height), HorizontalAlign.Left, VerticalAlign.Middle);
            var valueRect = new GridRect(line.X + titleWidth, line.Y, Math.Max(0, line.Width - titleWidth), line.Height);
            var cell = row.GetCell(column);
            if (view.Table.Options.ResponsiveLayoutCollapseUseFormatters)
                PaintContent(canvas, view, view.Table.Format.Format(cell), valueRect, column, theme.RowText, theme.CellFont, VerticalAlign.Middle, HorizontalAlign.Left);
            else
                canvas.DrawText(JsValue.ToDisplayString(cell.Value), theme.CellFont, theme.RowText, valueRect, HorizontalAlign.Left, VerticalAlign.Middle);
            canvas.PopClip();
            y += view.RowHeight;
        }
    }

    /// <summary>Calls <paramref name="paint"/> for each visible leaf column: scrolling columns first, frozen ones on top.</summary>
    private static void ForEachColumn(GridView view, GridRect band, Action<Column, GridRect, GridRect> paint)
    {
        var scrollClip = view.ScrollingClip(band.Y, band.Height);
        foreach (var pass in new[] { false, true })
        {
            foreach (var column in view.Table.Columns.VisibleLeaves)
            {
                if ((column.Frozen != FrozenSide.None) != pass) continue;
                var x = view.GetColumnViewX(column);
                var cellRect = new GridRect(x, band.Y, column.Width, band.Height);
                var clip = pass ? cellRect : cellRect.Intersect(scrollClip);
                if (clip.IsEmpty) continue;
                paint(column, cellRect, clip);
            }
        }
    }

    private static void PaintCell(IGridCanvas canvas, GridView view, Cell cell, GridRect rect, GridRect clip)
    {
        var theme = view.Theme;
        canvas.PushClip(clip);
        var content = view.Table.Format.Format(cell);
        var select = view.Table.SelectRange;
        var ranges = select.IsEnabled ? select.Ranges : null;
        var textColor = theme.RowText;

        // Upstream .tabulator-cell.tabulator-row-header: the row header column has the header background.
        if (cell.Column.IsRowHeader) canvas.FillRectangle(rect, theme.HeaderBackground);

        if (ranges is not null && cell.Column == select.RangeRowHeader)
        {
            // Upstream .tabulator-row.tabulator-range-highlight / .tabulator-range-selected .tabulator-range-row-header:
            // the range row header of a row a range covers, and of a row selected whole (or of every row, after the
            // row header's column header selected all).
            var selected = select.Selecting == RangeSelecting.All
                || (select.Selecting == RangeSelecting.Row && ranges.Any(r => r.OccupiesRow(cell.Row)));
            if (selected)
            {
                canvas.FillRectangle(rect, theme.RangeHeaderSelectedBackground);
                textColor = theme.RangeHeaderSelectedText;
            }
            else if (ranges.Any(r => r.OccupiesRow(cell.Row)))
            {
                canvas.FillRectangle(rect, theme.RangeHeaderHighlightBackground);
                textColor = theme.RangeHeaderHighlightText;
            }

            ranges = null;
        }

        // Upstream .tabulator-cell.tabulator-range-selected (except when the only range is this one cell) has the
        // selected-row background.
        if (ranges is not null && InRangeBackground(ranges, cell)) canvas.FillRectangle(new GridRect(rect.X, rect.Y, rect.Width - 1, rect.Height), theme.RowSelectedBackground);
        if (content.Background is { } bg) canvas.FillRectangle(new GridRect(rect.X, rect.Y, rect.Width - 1, rect.Height), bg);
        var contentRect = rect;
        var tree = view.Table.DataTree;
        if (tree.IsEnabled && cell.Column == tree.ElementColumn)
        {
            PaintTreeElements(canvas, view, cell.Row, rect);
            var offset = tree.ContentOffset(cell.Row);
            contentRect = new GridRect(rect.X + offset, rect.Y, Math.Max(0, rect.Width - offset), rect.Height);
        }

        if (view.Table.Edit.Current?.InCell is { } inCell && inCell.Request.Cell == cell) PaintInCellEditor(canvas, view, inCell, contentRect);
        else PaintContent(canvas, view, content, contentRect, cell.Column, textColor);

        // right border (upstream draws the row header's in $borderColor)
        canvas.FillRectangle(new GridRect(rect.Right - 1, rect.Y, 1, rect.Height), cell.Column.IsRowHeader ? theme.Border : theme.RowBorder);

        if (!cell.IsValid) canvas.DrawRectangle(new GridRect(rect.X, rect.Y, rect.Width - 1, rect.Height), theme.Error, 1);
        if (ranges is not null) PaintRangeEdges(canvas, view, ranges, cell, rect);
        if (view.Table.Edit.EditingCell == cell)
        {
            canvas.DrawRectangle(new GridRect(rect.X, rect.Y, rect.Width - 1, rect.Height), theme.EditBox, 2);
        }
        else if (ranges is not null && select.ActiveCell == cell)
        {
            // Upstream .tabulator-range-cell-active: shown whether or not the table has the keyboard focus.
            canvas.DrawRectangle(new GridRect(rect.X, rect.Y, rect.Width - 1, rect.Height), theme.RangeBorder, 2);
        }
        else if (view.HasFocus && view.FocusedCell == cell)
        {
            canvas.DrawRectangle(new GridRect(rect.X, rect.Y, rect.Width - 1, rect.Height), theme.FocusBorder, 2);
        }

        canvas.PopClip();
    }

    private static bool InRangeBackground(IReadOnlyList<CellRange> ranges, Cell cell)
    {
        if (ranges.Count == 1)
        {
            var only = ranges[0];
            if (only.Top == only.Bottom && only.Left == only.Right) return false;
        }

        foreach (var range in ranges)
        {
            if (range.Occupies(cell)) return true;
        }

        return false;
    }

    // Upstream .tabulator-range: a 1px box around each range. Each cell draws the sides that lie on a range's edge,
    // so the box is clipped like the cells (frozen columns, frozen rows, scrolling).
    private static void PaintRangeEdges(IGridCanvas canvas, GridView view, IReadOnlyList<CellRange> ranges, Cell cell, GridRect rect)
    {
        var select = view.Table.SelectRange;
        var row = select.RowPosition(cell.Row);
        var column = select.ColumnPosition(cell.Column);
        if (row < 0 || column < 0) return;
        var color = view.Theme.RangeBorder;
        foreach (var range in ranges)
        {
            if (row < range.Top || row > range.Bottom || column < range.Left || column > range.Right) continue;
            if (row == range.Top) canvas.FillRectangle(new GridRect(rect.X, rect.Y, rect.Width, 1), color);
            if (row == range.Bottom) canvas.FillRectangle(new GridRect(rect.X, rect.Bottom - 1, rect.Width, 1), color);
            if (column == range.Left) canvas.FillRectangle(new GridRect(rect.X, rect.Y, 1, rect.Height), color);
            if (column == range.Right) canvas.FillRectangle(new GridRect(rect.Right - 1, rect.Y, 1, rect.Height), color);
        }

        // Upstream .tabulator-range-fill-preview: the cells a fill drag covers, with a dashed border.
        if (select.FillPreview is { } p && p.Contains(row, column))
        {
            if (row == p.Top) DashedLine(canvas, rect.X, rect.Y, rect.Width, horizontal: true, color);
            if (row == p.Bottom) DashedLine(canvas, rect.X, rect.Bottom - 1, rect.Width, horizontal: true, color);
            if (column == p.Left) DashedLine(canvas, rect.X, rect.Y, rect.Height, horizontal: false, color);
            if (column == p.Right) DashedLine(canvas, rect.Right - 1, rect.Y, rect.Height, horizontal: false, color);
        }
    }

    // A 1px dashed line (3px on, 3px off), dashes aligned to the view so that they continue from cell to cell.
    private static void DashedLine(IGridCanvas canvas, double x, double y, double length, bool horizontal, GridColor color)
    {
        var start = horizontal ? x : y;
        var end = start + length;
        for (var p = Math.Floor(start / 6) * 6; p < end; p += 6)
        {
            var a = Math.Max(p, start);
            var b = Math.Min(p + 3, end);
            if (b <= a) continue;
            canvas.FillRectangle(horizontal ? new GridRect(a, y, b - a, 1) : new GridRect(x, a, 1, b - a), color);
        }
    }

    // Upstream .tabulator-data-tree-branch (└ in the row border colour) and .tabulator-data-tree-control (boxed +/−).
    private static void PaintTreeElements(IGridCanvas canvas, GridView view, Row row, GridRect cellRect)
    {
        var theme = view.Theme;
        var tree = view.Table.DataTree;
        var area = view.GetContentRect(cellRect);
        var branch = tree.BranchRect(row, area);
        if (!branch.IsEmpty)
        {
            canvas.FillRectangle(new GridRect(branch.X, branch.Y, 2, branch.Height), theme.RowBorder);
            canvas.FillRectangle(new GridRect(branch.X, branch.Bottom - 2, branch.Width, 2), theme.RowBorder);
        }

        var control = tree.ControlRect(row, area);
        if (control.IsEmpty) return;
        if ((row.IsTreeExpanded ? view.Table.Options.DataTreeCollapseElement : view.Table.Options.DataTreeExpandElement) is { } text)
        {
            // Upstream dataTreeExpandElement / dataTreeCollapseElement: the given element replaces the default control.
            canvas.DrawText(text, theme.CellFont, theme.RowText, new GridRect(control.X - 3, area.Y, control.Width + 6, area.Height), HorizontalAlign.Center, VerticalAlign.Middle);
            return;
        }

        canvas.FillRoundedRectangle(control, 2, new GridColor(26, 0, 0, 0));
        canvas.DrawRectangle(control, theme.RowText, 1);
        var cx = control.X + Math.Floor(control.Width / 2);
        var cy = control.Y + Math.Floor(control.Height / 2);
        canvas.FillRectangle(new GridRect(cx - 3, cy, 7, 1), theme.RowText);
        if (!row.IsTreeExpanded) canvas.FillRectangle(new GridRect(cx, cy - 3, 1, 7), theme.RowText);
    }

    private static void PaintGroupRow(IGridCanvas canvas, GridView view, GroupRow group, GridRect rect)
    {
        var theme = view.Theme;
        canvas.FillRectangle(rect, theme.GroupBackground);
        if (view.HoverRow == group) canvas.FillRectangle(rect, HoverOverlay);
        canvas.FillRectangle(new GridRect(rect.X, rect.Y, rect.Width, 1), GroupBorder);
        canvas.FillRectangle(new GridRect(rect.X, rect.Bottom - 1, rect.Width, 1), GroupBorder);

        var x = rect.X + 10 + (group.Level * theme.GroupIndent);
        var cy = rect.Y + (rect.Height / 2);
        if (group.IsVisible)
        {
            canvas.FillPolygon(new[] { new GridPoint(x, cy - 3), new GridPoint(x + 12, cy - 3), new GridPoint(x + 6, cy + 3) }, theme.SortArrowActive);
        }
        else
        {
            canvas.FillPolygon(new[] { new GridPoint(x + 3, cy - 6), new GridPoint(x + 9, cy), new GridPoint(x + 3, cy + 6) }, theme.SortArrowActive);
        }

        var textRect = new GridRect(x + 22, rect.Y, rect.Width - x - 22, rect.Height);
        canvas.DrawText(group.HeaderText, theme.CellFont.With(bold: true), theme.GroupText, textRect, HorizontalAlign.Left, VerticalAlign.Middle);
    }

    private static void PaintCalcRow(IGridCanvas canvas, GridView view, CalcRow calc, GridRect rect)
    {
        var theme = view.Theme;
        canvas.FillRectangle(rect, theme.CalcBackground);
        ForEachColumn(view, rect, (column, cellRect, clip) =>
        {
            canvas.PushClip(clip);
            if (column.Frozen != FrozenSide.None) canvas.FillRectangle(cellRect, theme.CalcBackground);

            // Upstream calc cells go through the formatter (topCalcFormatter/bottomCalcFormatter, else "plaintext")
            // and are bold (.tabulator-calcs { font-weight: bold }).
            var content = view.Table.Format.FormatCalc(calc, column);
            if (content.Background is { } bg) canvas.FillRectangle(new GridRect(cellRect.X, cellRect.Y, cellRect.Width - 1, cellRect.Height), bg);
            PaintContent(canvas, view, content, cellRect, column, theme.RowText, theme.CellFont.With(bold: true), VerticalAlign.Middle);

            canvas.FillRectangle(new GridRect(cellRect.Right - 1, cellRect.Y, 1, cellRect.Height), theme.RowBorder);
            canvas.PopClip();
        });
    }

    private static void PaintCalcBand(IGridCanvas canvas, GridView view, CalcRow calc, GridRect rect)
    {
        var theme = view.Theme;
        canvas.PushClip(rect);
        canvas.FillRectangle(rect, theme.Background);
        PaintCalcRow(canvas, view, calc, new GridRect(0, rect.Y, RowWidth(view), rect.Height));
        var lineY = calc.IsTop ? rect.Bottom - 1 : rect.Y;
        canvas.FillRectangle(new GridRect(0, lineY, view.TableWidth, 1), theme.HeaderSeparator);
        canvas.PopClip();
    }

    private static GridRect Inner(GridView view, GridRect cell) => view.GetContentRect(cell);

    // ---------------- content ----------------

    /// <summary>Draws formatted content inside a cell rectangle (padding applied here).</summary>
    public static void PaintContent(IGridCanvas canvas, GridView view, CellContent content, GridRect cellRect, Column column, GridColor textColor)
    {
        if (canvas is null) throw new ArgumentNullException(nameof(canvas));
        if (view is null) throw new ArgumentNullException(nameof(view));
        if (column is null) throw new ArgumentNullException(nameof(column));
        PaintContent(canvas, view, content, cellRect, column, textColor, view.Theme.CellFont, column.Definition.VertAlign);
    }

    // baseFont: the cell font (bold for calc rows); text content may add bold or italic to it.
    private static void PaintContent(IGridCanvas canvas, GridView view, CellContent content, GridRect cellRect, Column column, GridColor textColor,
        GridFont baseFont, VerticalAlign vAlign, HorizontalAlign? hAlign = null)
    {
        var theme = view.Theme;
        var inner = Inner(view, cellRect);
        var align = hAlign ?? column.HozAlign;
        switch (content)
        {
            case TextContent t:
                if (t.Text.Length == 0) return;
                var font = baseFont.With(bold: t.Bold ? true : null, italic: t.Italic ? true : null);
                canvas.DrawText(t.Text, font, t.Foreground ?? textColor, inner, align, vAlign, t.Wrap, t.Underline);
                break;
            case TickCrossContent tc:
                if (tc.Value is null || (tc.Value == false && !tc.ShowCross)) return;
                var box = Place(inner, 14, 14, align);
                if (tc.Value == true) DrawTick(canvas, box, theme.Tick);
                else DrawCross(canvas, box, theme.Cross);
                break;
            case ProgressContent p:
                var bar = new GridRect(inner.X, inner.Y, inner.Width * Math.Max(0, Math.Min(1, p.Fraction)), inner.Height);
                canvas.FillRectangle(bar, p.Color);
                if (!string.IsNullOrEmpty(p.Legend))
                    canvas.DrawText(p.Legend!, baseFont, p.LegendColor ?? textColor, inner, p.LegendAlign, VerticalAlign.Middle);
                break;
            case StarContent s:
                var total = s.Stars * 16;
                var start = Place(inner, total, 14, align);
                for (var i = 0; i < s.Stars; i++)
                {
                    var star = StarPoints(new GridRect(start.X + (i * 16), start.Y, 14, 14));
                    var on = i < s.Value;
                    canvas.FillPolygon(star, on ? theme.Star : StarInactive);
                    canvas.DrawPolygon(star, on ? StarStroke : StarInactiveStroke, 1);
                }

                break;
            case TrafficLightContent tl:
                canvas.FillEllipse(Place(inner, 14, 14, align), tl.Color);
                break;
            case ToggleContent tg:
                var pill = Place(inner, 30, 15, align);
                canvas.FillRoundedRectangle(pill, 7.5, tg.On ? tg.OnColor : tg.OffColor);
                var knob = new GridRect(tg.On ? pill.Right - 14 : pill.X + 1, pill.Y + 1, 13, 13);
                canvas.FillEllipse(knob, White);
                break;
            case GlyphContent g:
                var gbox = Place(inner, 14, 14, align == HorizontalAlign.Left ? HorizontalAlign.Center : align);
                switch (g.Kind)
                {
                    case GlyphKind.Tick:
                        DrawTick(canvas, gbox, theme.Tick);
                        break;
                    case GlyphKind.Cross:
                        DrawCross(canvas, gbox, theme.Cross);
                        break;
                    case GlyphKind.Handle:
                        for (var i = 0; i < 3; i++) canvas.FillRectangle(new GridRect(gbox.X + 1, gbox.Y + 3 + (i * 4), 12, 2), theme.RowText);
                        break;
                    case GlyphKind.Expand:
                    case GlyphKind.Collapse:
                        // Upstream .tabulator-responsive-collapse-toggle: a 15px #666 circle with a plus (closed) or minus (open).
                        var circle = new GridRect(gbox.X, gbox.Y, 15, 15);
                        canvas.FillEllipse(circle, ToggleBackground);
                        canvas.FillRectangle(new GridRect(circle.X + 4, circle.Y + 6.5, 7, 2), theme.RowBackground);
                        if (g.Kind == GlyphKind.Expand) canvas.FillRectangle(new GridRect(circle.X + 6.5, circle.Y + 4, 2, 7), theme.RowBackground);
                        break;
                }

                break;
            case CheckboxContent cb:
                DrawCheckbox(canvas, Place(inner, 13, 13, HorizontalAlign.Center), cb.IsChecked);
                break;
            case ImageContent img:
                // Nothing while downloading, as a browser shows an img before it loads; the table repaints after.
                var state = view.Table.Images.Get(img.Source, out var bytes);
                if (state == ImageLoadState.Loading) break;
                if (bytes is null || !canvas.TryGetImageSize(img.Source, bytes, out var naturalWidth, out var naturalHeight))
                {
                    canvas.DrawText(img.Source, theme.CellFont, theme.PlaceholderText, inner, align, vAlign);
                    break;
                }

                var (w, h) = ImageCache.Fit(img.Width, img.Height, naturalWidth, naturalHeight, inner.Width, inner.Height);
                if (w > 0 && h > 0) canvas.DrawImage(img.Source, bytes, Place(inner, w, h, align));
                break;
        }
    }

    // ---------------- star and progress editors ----------------

    // Upstream star editor colours (active #488CE9 / #014AAE); progress editor bar #488CE9 with a 5px handle.
    private static readonly GridColor EditorBlue = GridColor.Parse("#488CE9");
    private static readonly GridColor EditorBlueStroke = GridColor.Parse("#014AAE");
    private static readonly GridColor ProgressHandle = GridColor.Parse("#222222");

    /// <summary>Width of one star and the gap after it, as the star formatter draws them.</summary>
    internal const double StarPitch = 16;

    /// <summary>
    /// Where the star editor's stars are: the first star's box (each next star is <see cref="StarPitch"/> to the
    /// right). Same place as the star formatter.
    /// </summary>
    internal static GridRect StarBox(GridView view, Column column, GridRect contentRect, int stars) =>
        Place(view.GetContentRect(contentRect), stars * StarPitch, 14, column.HozAlign);

    /// <summary>The cell's area for content: the cell, right of the data tree's indent in the tree column.</summary>
    internal static GridRect ContentArea(GridView view, Cell cell)
    {
        var rect = view.GetCellRect(cell);
        var tree = view.Table.DataTree;
        if (!tree.IsEnabled || cell.Column != tree.ElementColumn) return rect;
        var offset = tree.ContentOffset(cell.Row);
        return new GridRect(rect.X + offset, rect.Y, Math.Max(0, rect.Width - offset), rect.Height);
    }

    /// <summary>The progress editor's track: the cell inside its padding.</summary>
    internal static GridRect ProgressTrack(GridView view, GridRect contentRect) => view.GetContentRect(contentRect);

    private static void PaintInCellEditor(IGridCanvas canvas, GridView view, Modules.InCellEditor editor, GridRect contentRect)
    {
        if (editor.IsStar)
        {
            var start = StarBox(view, editor.Request.Cell.Column, contentRect, editor.StarCount);
            for (var i = 0; i < editor.StarCount; i++)
            {
                var star = StarPoints(new GridRect(start.X + (i * StarPitch), start.Y, 14, 14));
                var on = i < editor.Shown;
                canvas.FillPolygon(star, on ? EditorBlue : StarInactive);
                canvas.DrawPolygon(star, on ? EditorBlueStroke : StarInactiveStroke, 1);
            }

            return;
        }

        var track = ProgressTrack(view, contentRect);
        var width = track.Width * Math.Max(0, Math.Min(100, editor.Value)) / 100;
        canvas.FillRectangle(new GridRect(track.X, track.Y, width, track.Height), EditorBlue);
        var handleX = Math.Max(track.X, track.X + width - 5);
        canvas.FillRectangle(new GridRect(handleX, track.Y, Math.Min(5, track.Width), track.Height), ProgressHandle);
    }

    private static GridRect Place(GridRect inner, double w, double h, HorizontalAlign align)
    {
        var x = align switch
        {
            HorizontalAlign.Center => inner.X + ((inner.Width - w) / 2),
            HorizontalAlign.Right => inner.Right - w,
            _ => inner.X,
        };
        return new GridRect(Math.Round(x), Math.Round(inner.Y + ((inner.Height - h) / 2)), w, h);
    }

    private static void DrawTick(IGridCanvas c, GridRect r, GridColor color)
    {
        var a = new GridPoint(r.X + (r.Width * 0.1), r.Y + (r.Height * 0.55));
        var b = new GridPoint(r.X + (r.Width * 0.4), r.Y + (r.Height * 0.85));
        var d = new GridPoint(r.X + (r.Width * 0.95), r.Y + (r.Height * 0.15));
        c.DrawLine(a, b, color, 2.5);
        c.DrawLine(b, d, color, 2.5);
    }

    private static void DrawCross(IGridCanvas c, GridRect r, GridColor color)
    {
        c.DrawLine(new GridPoint(r.X + 2, r.Y + 2), new GridPoint(r.Right - 2, r.Bottom - 2), color, 2.5);
        c.DrawLine(new GridPoint(r.Right - 2, r.Y + 2), new GridPoint(r.X + 2, r.Bottom - 2), color, 2.5);
    }

    private static void DrawCheckbox(IGridCanvas c, GridRect r, bool? isChecked)
    {
        if (isChecked == false)
        {
            c.FillRectangle(r, White);
            c.DrawRectangle(r, CheckboxBorder, 1);
            return;
        }

        c.FillRoundedRectangle(r, 2, CheckboxChecked);
        if (isChecked == true) DrawTick(c, r.Deflate(2, 2), White);
        else c.FillRectangle(new GridRect(r.X + 3, r.Y + 5.5, r.Width - 6, 2), White);
    }

    private static GridPoint[] StarPoints(GridRect r)
    {
        var cx = r.X + (r.Width / 2);
        var cy = r.Y + (r.Height / 2) + 0.5;
        var outer = r.Width / 2;
        var inner = outer * 0.45;
        var pts = new GridPoint[10];
        for (var i = 0; i < 10; i++)
        {
            var angle = (-Math.PI / 2) + (i * Math.PI / 5);
            var radius = i % 2 == 0 ? outer : inner;
            pts[i] = new GridPoint(cx + (radius * Math.Cos(angle)), cy + (radius * Math.Sin(angle)));
        }

        return pts;
    }

    // ---------------- header ----------------

    private static IEnumerable<Column> HeaderColumns(Column c)
    {
        if (!c.Visible) yield break;
        yield return c;
        foreach (var child in c.Children)
        {
            foreach (var x in HeaderColumns(child)) yield return x;
        }
    }

    private static void PaintHeader(IGridCanvas canvas, GridView view)
    {
        var theme = view.Theme;
        var header = view.HeaderRect;
        canvas.PushClip(header);
        canvas.FillRectangle(header, theme.HeaderBackground);
        var all = view.Table.Columns.Roots.SelectMany(HeaderColumns).ToList();
        var scrollClip = view.ScrollingClip(0, view.HeaderHeight);
        foreach (var pass in new[] { false, true })
        {
            foreach (var column in all)
            {
                if ((column.Frozen != FrozenSide.None) != pass) continue;
                var rect = view.GetHeaderRect(column);
                var clip = pass ? rect : rect.Intersect(scrollClip);
                if (clip.IsEmpty) continue;
                canvas.PushClip(clip);
                PaintHeaderCell(canvas, view, column, rect);
                canvas.PopClip();
            }
        }

        canvas.FillRectangle(new GridRect(0, header.Bottom - 1, Math.Min(header.Width, view.RightFrozenStart + view.FrozenRightWidth), 1), theme.HeaderSeparator);
        canvas.PopClip();
    }

    // Upstream headerMenu / headerPopup button: "&vellip;" (or headerMenuIcon) before the title. The default is drawn
    // as three dots rather than the U+22EE character so that it looks the same with every platform font.
    private static void PaintHeaderMenuButton(IGridCanvas canvas, GridTheme theme, Column column, GridRect button)
    {
        if (MenuModule.HeaderButtonIcon(column) is { } icon)
        {
            canvas.DrawText(icon, theme.HeaderFont, theme.HeaderText, button, HorizontalAlign.Center, VerticalAlign.Middle);
            return;
        }

        var cx = button.X + (button.Width / 2);
        var cy = button.Y + (button.Height / 2);
        for (var i = -1; i <= 1; i++) canvas.FillEllipse(new GridRect(cx - 1.5, cy + (i * 4.5) - 1.5, 3, 3), theme.HeaderText);
    }

    private static void PaintHeaderCell(IGridCanvas canvas, GridView view, Column column, GridRect rect)
    {
        var theme = view.Theme;
        // Upstream .tabulator-col.tabulator-range-highlight: the header of a column a range covers;
        // .tabulator-range-selected: of a column selected whole (every column after selecting all).
        var select = view.Table.SelectRange;
        var highlighted = !column.IsGroup && select.IsEnabled && select.Ranges.Any(r => r.OccupiesColumn(column));
        var selected = !column.IsGroup && select.IsEnabled
            && (select.Selecting == RangeSelecting.All || (select.Selecting == RangeSelecting.Column && highlighted));
        canvas.FillRectangle(rect, selected ? theme.RangeHeaderSelectedBackground : highlighted ? theme.RangeHeaderHighlightBackground : theme.HeaderBackground);
        if (view.HoverHeader == column && column.IsSortable) canvas.FillRectangle(rect, HoverOverlay);
        var headerText = selected ? theme.RangeHeaderSelectedText : highlighted ? theme.RangeHeaderHighlightText : theme.HeaderText;
        var titleRect = new GridRect(rect.X, rect.Y, rect.Width, column.IsGroup ? rect.Height : view.HeaderRowHeight);
        var pad = theme.HeaderPadding;

        if (column.Definition.Formatter == "rowSelection")
        {
            DrawCheckbox(canvas, Place(titleRect.Deflate(pad, pad), 13, 13, HorizontalAlign.Center), view.Table.Selection.HeaderCheckState());
        }
        else
        {
            var button = view.GetHeaderMenuButtonRect(column);
            var buttonWidth = button.IsEmpty ? 0 : button.Width;
            if (!button.IsEmpty) PaintHeaderMenuButton(canvas, theme, column, button);
            var textWidth = titleRect.Width - (2 * pad) - buttonWidth - (column.IsSortable ? theme.SortArrowWidth : 0) - 1;
            // Column groups use headerHozAlign too (upstream Column._buildGroupHeader sets titleElement textAlign; CSS default left).
            canvas.DrawText(column.Title, theme.HeaderFont, headerText, new GridRect(titleRect.X + pad + buttonWidth, titleRect.Y, textWidth, titleRect.Height), column.Definition.HeaderHozAlign, VerticalAlign.Middle);
        }

        if (column.IsSortable)
        {
            var ax = titleRect.Right - pad - 12;
            var cy = titleRect.Y + (titleRect.Height / 2);
            switch (column.SortDirection)
            {
                case SortDirection.Desc:
                    canvas.FillPolygon(new[] { new GridPoint(ax, cy - 3), new GridPoint(ax + 12, cy - 3), new GridPoint(ax + 6, cy + 3) }, theme.SortArrowActive);
                    break;
                default:
                    canvas.FillPolygon(new[] { new GridPoint(ax + 6, cy - 3), new GridPoint(ax + 12, cy + 3), new GridPoint(ax, cy + 3) },
                        column.SortDirection == SortDirection.Asc ? theme.SortArrowActive : theme.SortArrowInactive);
                    break;
            }
        }

        if (!column.IsGroup && FilterModule.HasHeaderFilter(column))
        {
            var box = view.GetHeaderFilterRect(column);
            canvas.FillRectangle(box, White);
            canvas.DrawRectangle(box, theme.HeaderBorder, 1);
            var text = FilterModule.HeaderFilterDisplayText(column);
            if (text.Length > 0)
            {
                canvas.DrawText(text, theme.CellFont, theme.RowText, box.Deflate(4, 0), HorizontalAlign.Left, VerticalAlign.Middle);
            }
            else
            {
                var placeholder = column.Definition.HeaderFilterPlaceholder ?? view.Table.Localize.Text("headerFilters|default");
                canvas.DrawText(placeholder, theme.CellFont, theme.PlaceholderText, box.Deflate(4, 0), HorizontalAlign.Left, VerticalAlign.Middle);
            }
        }

        canvas.FillRectangle(new GridRect(rect.Right - 1, rect.Y, 1, rect.Height), theme.HeaderBorder);
        if (column.IsGroup) canvas.FillRectangle(new GridRect(rect.X, rect.Bottom - 1, rect.Width, 1), theme.HeaderBorder);
    }

    private static void PaintColumnDrag(IGridCanvas canvas, GridView view)
    {
        if (view.ColumnDrag is not { } drag) return;
        var height = view.ViewportHeight - view.FooterHeight;
        if (drag.IsResize)
        {
            canvas.FillRectangle(new GridRect(drag.IndicatorX - 1, 0, 2, height), ResizeGuide);
            return;
        }

        var rect = view.GetHeaderRect(drag.Column);
        var ghost = new GridRect(drag.PointerX - (rect.Width / 2), rect.Y, rect.Width, rect.Height);
        canvas.FillRectangle(ghost, view.Theme.HeaderBackground.WithAlpha(200));
        canvas.DrawRectangle(ghost, GridColor.Parse("#000"), 1);
        canvas.DrawText(drag.Column.Title, view.Theme.HeaderFont, view.Theme.HeaderText, ghost.Deflate(view.Theme.HeaderPadding, 0), HorizontalAlign.Left, VerticalAlign.Middle);
        canvas.FillRectangle(new GridRect(drag.IndicatorX - 1, 0, 3, height), view.Theme.FocusBorder);
    }

    // ---------------- footer ----------------

    private static void PaintFooter(IGridCanvas canvas, GridView view)
    {
        var theme = view.Theme;
        var rect = view.FooterRect;
        canvas.FillRectangle(rect, theme.FooterBackground);
        canvas.FillRectangle(new GridRect(rect.X, rect.Y, rect.Width, 1), theme.HeaderSeparator);
        var bold = theme.CellFont.With(bold: true);
        if (view.FooterCounterText is { } counter)
            canvas.DrawText(counter, bold, theme.FooterText, new GridRect(rect.X + 10, rect.Y, rect.Width / 2, rect.Height), HorizontalAlign.Left, VerticalAlign.Middle);

        foreach (var b in view.FooterButtons)
        {
            var hover = view.HoverButton == b && b.Enabled;
            canvas.FillRoundedRectangle(b.Bounds, 3, hover ? new GridColor(51, 0, 0, 0) : new GridColor(51, 255, 255, 255));
            canvas.DrawRectangle(b.Bounds, theme.FooterBorder, 1);
            var color = hover ? White : b.Active ? theme.FooterActive : theme.FooterText;
            if (!b.Enabled) color = color.WithAlpha(128);
            canvas.DrawText(b.Text, bold, color, b.Bounds, HorizontalAlign.Center, VerticalAlign.Middle);
        }

        if (!view.PageSizeSelectorRect.IsEmpty)
        {
            canvas.DrawText(view.PageSizeLabel ?? string.Empty, bold, theme.FooterText, view.PageSizeLabelRect, HorizontalAlign.Left, VerticalAlign.Middle);
            var box = view.PageSizeSelectorRect;
            canvas.FillRoundedRectangle(box, 3, theme.RowBackground);
            canvas.DrawRectangle(box, view.PageSizeMenuOpen ? theme.FocusBorder : theme.FooterBorder, 1);
            var text = new GridRect(box.X + 6, box.Y, box.Width - 6 - GridView.PageSizeArrowWidth, box.Height);
            canvas.DrawText(view.PageSizeText(view.Table.Pages.Size), bold, theme.RowText, text, HorizontalAlign.Left, VerticalAlign.Middle);
            var cx = box.Right - (GridView.PageSizeArrowWidth / 2) - 2;
            var cy = box.Y + (box.Height / 2);
            canvas.FillPolygon(new[] { new GridPoint(cx - 4, cy - 2), new GridPoint(cx + 4, cy - 2), new GridPoint(cx, cy + 3) }, theme.FooterText);
        }
    }

    // The open page size list is drawn last, over the rows (a drop-down list).
    private static void PaintPageSizeMenu(IGridCanvas canvas, GridView view)
    {
        if (!view.PageSizeMenuOpen) return;
        var menu = view.GetPageSizeMenuRect();
        if (menu.IsEmpty) return;
        var theme = view.Theme;
        var bold = theme.CellFont.With(bold: true);
        canvas.PushClip(menu);
        canvas.FillRectangle(menu, theme.RowBackground);
        for (var i = 0; i < view.PageSizes.Count; i++)
        {
            var item = view.GetPageSizeMenuItemRect(i);
            var size = view.PageSizes[i];
            var highlighted = i == view.PageSizeMenuHighlight;
            if (highlighted) canvas.FillRectangle(item, theme.FocusBorder);
            var color = highlighted ? White : size == view.Table.Pages.Size ? theme.FooterActive : theme.RowText;
            canvas.DrawText(view.PageSizeText(size), bold, color, new GridRect(item.X + 5, item.Y, item.Width - 5, item.Height), HorizontalAlign.Left, VerticalAlign.Middle);
        }

        canvas.DrawRectangle(menu, theme.FooterBorder, 1);
        canvas.PopClip();
    }
}
