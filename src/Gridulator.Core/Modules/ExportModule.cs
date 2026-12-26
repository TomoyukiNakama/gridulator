// Ported from Tabulator (MIT) src/js/modules/Download/Download.js, defaults/downloaders/csv.js, json.js, jsonLines.js,
// html.js, xlsx.js and src/js/modules/Export/Export.js
using System.Globalization;
using System.Net;
using System.Text;
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>Builds download content (Tabulator "download" module). The platform saves the text to a file.</summary>
public sealed class ExportModule : GridModule
{
    internal ExportModule(GridTable table)
        : base(table)
    {
    }

    /// <inheritdoc />
    public override string Name => "download";

    // Upstream Export.columnVisCheck(column) with colVisProp "download": download === true or false decides;
    // otherwise the column must be visible and have a field. Columns keep their order (columnsByIndex).
    private List<Column> ExportColumns() =>
        Table.Columns.Leaves.Where(ColumnVisCheck).ToList();

    private static bool ColumnVisCheck(Column c) => c.Definition.Download ?? (c.Visible && c.Field is not null);

    // Upstream generateExportList: the "range" column lookup (SelectRange selectedColumns, with the row header first)
    // replaces the table's columns; config.rowHeaders false leaves out the row header everywhere.
    private List<Column> ExportColumns(ExportOptions options)
    {
        IEnumerable<Column> columns = ExportColumns();
        if (options.Range == ExportRowRange.Range)
        {
            var range = Table.SelectRange.IsEnabled ? Table.SelectRange.ActiveRange : null;
            var selected = range is { IsRemoved: false } ? range.GetColumns().ToList() : new List<Column>();
            if (Table.Columns.RowHeader is { } rowHeader && !selected.Contains(rowHeader)) selected.Insert(0, rowHeader);
            // In the order of the other exports (the header rows are laid out in that order).
            columns = Table.Columns.Leaves.Where(c => selected.Contains(c) && ColumnVisCheck(c));
        }

        if (!options.RowHeaders) columns = columns.Where(c => !c.IsRowHeader);
        return columns.ToList();
    }

    // Upstream Export.processColumnGroup: title = definition.titleDownload || definition.title.
    private static string ExportTitle(Column c) =>
        string.IsNullOrEmpty(c.Definition.TitleDownload) ? c.Title : c.Definition.TitleDownload!;

    /// <summary>
    /// CSV text (Tabulator csv downloader): every value quoted, header row of titles
    /// (<see cref="ColumnDefinition.TitleDownload"/> when set). Columns: visible columns with a field, plus columns with
    /// <see cref="ColumnDefinition.Download"/> = true (even hidden), minus columns with <see cref="ColumnDefinition.Download"/> = false.
    /// </summary>
    public string ToCsv(IEnumerable<Row>? rows = null, string delimiter = ",", bool bom = false)
    {
        var columns = ExportColumns();
        var sb = new StringBuilder();
        if (bom) sb.Append('\ufeff');
        sb.Append(string.Join(delimiter, columns.Select(c => Quote(ExportTitle(c)))));
        foreach (var row in rows ?? Table.RowManager.ActiveRows)
        {
            var data = Table.Mutator.GetAccessedData(row, "download");
            sb.Append('\n');
            sb.Append(string.Join(delimiter, columns.Select(c =>
            {
                var v = c.Field is not null && data.TryGetValue(c.Field, out var x) ? x : null;
                if (v is null) return Quote(string.Empty);
                if (!(v is string) && !JsValue.IsNumber(v) && v is not bool && v is not DateTime && v is not DateTimeOffset)
                {
                    var json = new StringBuilder();
                    FormatModule.WriteJson(json, v, null, 0);
                    return Quote(json.ToString());
                }

                return Quote(JsValue.ToDisplayString(v));
            })));
        }

        return sb.ToString();
    }

    private static string Quote(string s) => "\"" + s.Replace("\"", "\"\"") + "\"";

    /// <summary>
    /// JSON array of row objects (Tabulator json downloader). Uses the same columns as the CSV (upstream builds both
    /// from the same export list): visible columns with a field, plus columns with <see cref="ColumnDefinition.Download"/>
    /// = true, minus columns with <see cref="ColumnDefinition.Download"/> = false. Keys are field names.
    /// </summary>
    public string ToJson(IEnumerable<Row>? rows = null, bool indent = true)
    {
        var columns = ExportColumns();
        var list = (rows ?? Table.RowManager.ActiveRows).Select(r =>
        {
            var data = Table.Mutator.GetAccessedData(r, "download");
            var item = new Dictionary<string, object?>(StringComparer.Ordinal);
            // Upstream json downloader keys by getTitleDownload() || getField(); Column.titleDownload is never
            // assigned from the definition, so the key is always the field. A forced column without a field has no key.
            foreach (var c in columns)
            {
                if (c.Field is null) continue;
                item[c.Field] = data.TryGetValue(c.Field, out var v) ? v : null;
            }

            return (object?)item;
        }).ToList();
        var sb = new StringBuilder();
        FormatModule.WriteJson(sb, list, indent ? "\t" : null, 0);
        return sb.ToString();
    }

    /// <summary>
    /// One JSON object per line (Tabulator jsonLines downloader), with the same columns and keys as <see cref="ToJson"/>.
    /// Lines are separated by "\n"; there is no newline after the last line.
    /// </summary>
    public string ToJsonLines(IEnumerable<Row>? rows = null)
    {
        var columns = ExportColumns();
        var sb = new StringBuilder();
        var first = true;
        foreach (var row in rows ?? Table.RowManager.ActiveRows)
        {
            var data = Table.Mutator.GetAccessedData(row, "download");
            var item = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var c in columns)
            {
                if (c.Field is null) continue;
                item[c.Field] = data.TryGetValue(c.Field, out var v) ? v : null;
            }

            if (!first) sb.Append('\n');
            first = false;
            FormatModule.WriteJson(sb, item, null, 0);
        }

        return sb.ToString();
    }

    /// <summary>
    /// The rows and cells to export, with header rows, group rows and calculation rows (Tabulator
    /// <c>Export.generateExportList</c>). Use it to write the table in a format Gridulator does not write itself, such as PDF.
    /// </summary>
    /// <param name="options">What to include; null uses the defaults of <see cref="ExportOptions"/>.</param>
    /// <remarks>
    /// The columns are the same as for <see cref="ToCsv"/>. Every row has one slot per column in
    /// <see cref="ExportRow.Cells"/>; slots covered by a spanning cell are null.
    /// </remarks>
    public IReadOnlyList<ExportRow> GetExportList(ExportOptions? options = null)
    {
        options ??= new ExportOptions();
        Table.ReactiveData.Flush();
        var columns = ExportColumns(options);
        var list = new List<ExportRow>();

        // Upstream: the "range" lookup gives leaf columns, so no column group titles are written.
        if (options.ColumnHeaders) list.AddRange(HeaderRows(columns, options.ColumnGroups && options.Range != ExportRowRange.Range));
        list.AddRange(BodyRows(columns, options));
        return list.AsReadOnly();
    }

    // Upstream processColumnGroup: a column group is kept when at least one of its columns is exported; its width is
    // the number of exported columns under it and its depth is 1 + the deepest child.
    private sealed class HeaderNode
    {
        public HeaderNode(Column column) => Column = column;

        public Column Column { get; }
        public List<HeaderNode>? SubGroups { get; set; }
        public int Width { get; set; }
        public int Depth { get; set; } = 1;
        public int Height { get; set; }
    }

    private HeaderNode? ProcessColumnGroup(Column column, HashSet<Column> exported)
    {
        var node = new HeaderNode(column);
        if (column.IsGroup)
        {
            node.SubGroups = new List<HeaderNode>();
            var maxDepth = 0;
            foreach (var child in column.Children)
            {
                if (ProcessColumnGroup(child, exported) is not { } sub) continue;
                node.Width += sub.Width;
                node.SubGroups.Add(sub);
                maxDepth = Math.Max(maxDepth, sub.Depth);
            }

            node.Depth += maxDepth;
            return node.Width == 0 ? null : node;
        }

        if (!exported.Contains(column)) return null;
        node.Width = 1;
        return node;
    }

    // Upstream headersToExportRows: a column title next to a deeper column group spans the remaining header rows.
    private List<ExportRow> HeaderRows(List<Column> columns, bool columnGroups)
    {
        var exported = new HashSet<Column>(columns);
        var roots = (columnGroups ? Table.Columns.Roots : Table.Columns.Leaves)
            .Select(c => ProcessColumnGroup(c, exported)).Where(n => n is not null).Cast<HeaderNode>().ToList();
        var headerDepth = roots.Count == 0 ? 0 : roots.Max(n => n.Depth);
        var levels = new List<List<HeaderNode?>>();

        List<HeaderNode?> Level(int i)
        {
            while (levels.Count <= i) levels.Add(new List<HeaderNode?>());
            return levels[i];
        }

        void Parse(HeaderNode node, int level)
        {
            var depth = headerDepth - level;
            node.Height = node.SubGroups is not null ? 1 : depth - node.Depth + 1;
            Level(level).Add(node);
            for (var i = 1; i < node.Height; i++) Level(level + i).Add(null);
            for (var i = 1; i < node.Width; i++) Level(level).Add(null);
            if (node.SubGroups is not null)
            {
                foreach (var sub in node.SubGroups) Parse(sub, level + 1);
            }
        }

        foreach (var root in roots) Parse(root, 0);

        // Upstream pushes the placeholders of a spanning title onto the lower rows before the cells to its right
        // reach them, so the lower rows of a nested header are not aligned by column. Place each cell in its column.
        var rows = new List<ExportRow>();
        var grid = new ExportCell?[levels.Count, columns.Count];
        var col = 0;

        void Place(HeaderNode node, int level)
        {
            var start = col;
            var title = ExportTitle(node.Column);
            grid[level, start] = new ExportCell(title, title, node.Column, node.Width, node.Height, node.Depth);
            if (node.SubGroups is null)
            {
                col++;
                return;
            }

            foreach (var sub in node.SubGroups) Place(sub, level + 1);
        }

        foreach (var root in roots) Place(root, 0);
        for (var r = 0; r < levels.Count; r++)
        {
            var cells = new ExportCell?[columns.Count];
            for (var c = 0; c < columns.Count; c++) cells[c] = grid[r, c];
            rows.Add(new ExportRow(ExportRowKind.Header, cells, null, 0));
        }

        return rows;
    }

    // Upstream Export.rowLookups: "active" uses the display rows before the page stage (all pages, with group and
    // group calc rows); "visible" the rendered rows; "selected" and "all" plain data rows.
    private List<DisplayRow> RowsFor(ExportRowRange range)
    {
        var frozen = Table.FrozenRows.Rows;
        switch (range)
        {
            case ExportRowRange.All:
                return Table.RowManager.Rows.Cast<DisplayRow>().ToList();
            case ExportRowRange.Selected:
                return Table.Selection.SelectedRows.Cast<DisplayRow>().ToList();
            case ExportRowRange.Range:
                // Upstream rowLookups.range: the rows of the active range.
                return Table.SelectRange.IsEnabled && Table.SelectRange.ActiveRange is { IsRemoved: false } active
                    ? active.GetRows().Cast<DisplayRow>().ToList()
                    : new List<DisplayRow>();
            case ExportRowRange.Display:
                // Differs from upstream: "visible" is the rows rendered in the viewport. Here it is the current page,
                // with the frozen rows first.
                return frozen.Cast<DisplayRow>().Concat(Table.RowManager.DisplayRows).ToList();
            default:
                // Differs from upstream: the FrozenRows display handler takes frozen rows out of the display rows, so
                // upstream exports leave them out. They are exported first here, as the table shows them.
                return frozen.Where(r => Table.RowManager.ActiveRows.Contains(r)).Cast<DisplayRow>()
                    .Concat(Table.RowManager.DisplayRowsBefore(50)).ToList();
        }
    }

    // Upstream bodyToExportRows.
    private List<ExportRow> BodyRows(List<Column> columns, ExportOptions options)
    {
        var rows = RowsFor(options.Range);
        if (options.ColumnCalcs)
        {
            if (Table.Calcs.HasTopCalcs && Table.Calcs.TopRow is { } top) rows.Insert(0, top);
            if (Table.Calcs.HasBottomCalcs && Table.Calcs.BottomRow is { } bottom) rows.Add(bottom);
        }

        var result = new List<ExportRow>();
        foreach (var dr in rows)
        {
            switch (dr)
            {
                case GroupRow g when options.RowGroups:
                {
                    var cells = new ExportCell?[Math.Max(1, columns.Count)];
                    cells[0] = new ExportCell(g.Key, g.HeaderText, null, columns.Count, 1, 1);
                    result.Add(new ExportRow(ExportRowKind.Group, cells, g, g.Level));
                    break;
                }

                case CalcRow calc when options.ColumnCalcs:
                    result.Add(new ExportRow(ExportRowKind.Calc,
                        columns.Select(c => (ExportCell?)new ExportCell(calc.GetValue(c), Table.Format.FormatCalc(calc, c).PlainText, c, 1, 1, 1)).ToList(),
                        calc, 0));
                    break;
                case Row row when options.DataTree || row.TreeLevel == 0:
                {
                    var data = Table.Mutator.GetAccessedData(row, "download");
                    var cells = columns.Select(c =>
                    {
                        var v = c.Field is not null && data.TryGetValue(c.Field, out var x) ? x : null;
                        return (ExportCell?)new ExportCell(v, Table.Format.FormatText(row.GetCell(c)), c, 1, 1, 1);
                    }).ToList();
                    result.Add(new ExportRow(ExportRowKind.Row, cells, row, options.DataTree ? row.TreeLevel : 0));
                    break;
                }
            }
        }

        return result;
    }

    /// <summary>
    /// An HTML <c>&lt;table&gt;</c> of the table (Tabulator <c>getHtml</c> and the html downloader): a
    /// <c>&lt;thead&gt;</c> of column titles (column groups use <c>colspan</c> and <c>rowspan</c>) and a
    /// <c>&lt;tbody&gt;</c> of group, calculation and data rows. Text is HTML-encoded.
    /// </summary>
    /// <param name="options">What to include; null uses the defaults of <see cref="ExportOptions"/>.</param>
    /// <remarks>
    /// No styles are written. Rows carry the class names upstream uses (<c>tabulator-print-table-row</c>,
    /// <c>tabulator-print-table-group</c>, <c>tabulator-group-level-N</c>, <c>tabulator-print-table-calcs</c>), so a
    /// style sheet can be added.
    /// </remarks>
    public string ToHtml(ExportOptions? options = null)
    {
        options ??= new ExportOptions();
        var list = GetExportList(options);
        var sb = new StringBuilder();
        sb.Append("<table class=\"tabulator-print-table\">");
        var headers = list.Where(r => r.Kind == ExportRowKind.Header).ToList();
        if (headers.Count > 0)
        {
            sb.Append("<thead>");
            foreach (var row in headers)
            {
                sb.Append("<tr>");
                foreach (var cell in row.Cells)
                {
                    if (cell is null) continue;
                    sb.Append("<th");
                    if (cell.ColumnSpan > 1) sb.Append(" colspan=\"").Append(cell.ColumnSpan.ToString(CultureInfo.InvariantCulture)).Append('"');
                    if (cell.RowSpan > 1) sb.Append(" rowspan=\"").Append(cell.RowSpan.ToString(CultureInfo.InvariantCulture)).Append('"');
                    sb.Append('>').Append(WebUtility.HtmlEncode(cell.Text)).Append("</th>");
                }

                sb.Append("</tr>");
            }

            sb.Append("</thead>");
        }

        sb.Append("<tbody>");
        foreach (var row in list)
        {
            switch (row.Kind)
            {
                case ExportRowKind.Group:
                {
                    var cell = row.Cells[0]!;
                    var g = (GroupRow)row.Source!;
                    sb.Append("<tr class=\"tabulator-print-table-row tabulator-print-table-group tabulator-group-level-")
                        .Append(row.Indent.ToString(CultureInfo.InvariantCulture));
                    if (g.IsVisible) sb.Append(" tabulator-group-visible");
                    sb.Append("\"><td colspan=\"").Append(cell.ColumnSpan.ToString(CultureInfo.InvariantCulture)).Append("\">")
                        .Append(WebUtility.HtmlEncode(cell.Text)).Append("</td></tr>");
                    break;
                }

                case ExportRowKind.Calc:
                case ExportRowKind.Row:
                    sb.Append(row.Kind == ExportRowKind.Calc
                        ? "<tr class=\"tabulator-print-table-row tabulator-print-table-calcs\">"
                        : "<tr class=\"tabulator-print-table-row\">");
                    foreach (var cell in row.Cells)
                    {
                        if (cell is null) continue;
                        sb.Append("<td");
                            sb.Append('>');
                        // Differs from upstream: upstream inserts the formatter output as HTML. Gridulator formatters
                        // return CellContent, so the text is written HTML-encoded.
                        var text = options.FormatCells ? cell.Text : ValueText(cell.Value);
                        sb.Append(WebUtility.HtmlEncode(text)).Append("</td>");
                    }

                    sb.Append("</tr>");
                    break;
            }
        }

        sb.Append("</tbody></table>");
        return sb.ToString();
    }

    // Upstream: objects are written with JSON.stringify, undefined/null as "".
    internal static string ValueText(object? v)
    {
        if (v is null) return string.Empty;
        if (!(v is string) && !JsValue.IsNumber(v) && v is not bool && v is not DateTime && v is not DateTimeOffset)
        {
            var json = new StringBuilder();
            FormatModule.WriteJson(json, v, null, 0);
            return json.ToString();
        }

        return JsValue.ToDisplayString(v);
    }

    /// <summary>
    /// An Excel workbook (.xlsx) with one sheet (Tabulator xlsx downloader). Header rows, group rows and calculation
    /// rows are written as on <see cref="GetExportList"/>; column group titles are merged cells.
    /// </summary>
    /// <param name="options">What to include; null uses the defaults of <see cref="ExportOptions"/>.</param>
    /// <param name="sheetName">The sheet name: 1 to 31 characters, none of <c>: \ / ? * [ ]</c>.</param>
    /// <returns>The bytes of the file.</returns>
    /// <remarks>
    /// Values are written with their type: numbers as numbers, <see cref="bool"/> as TRUE/FALSE, dates and times as
    /// Excel dates, and other values as text (lists and objects as JSON). Formatters are not used. No styles are
    /// written except the date format. Gridulator writes the file itself, without another library.
    /// </remarks>
    public byte[] ToXlsx(ExportOptions? options = null, string sheetName = "Sheet1")
    {
        using var stream = new MemoryStream();
        WriteXlsx(stream, options, sheetName);
        return stream.ToArray();
    }

    /// <summary>Writes the workbook of <see cref="ToXlsx"/> to <paramref name="output"/>, which is left open.</summary>
    /// <param name="output">A writable stream.</param>
    /// <param name="options">What to include; null uses the defaults of <see cref="ExportOptions"/>.</param>
    /// <param name="sheetName">The sheet name: 1 to 31 characters, none of <c>: \ / ? * [ ]</c>.</param>
    public void WriteXlsx(Stream output, ExportOptions? options = null, string sheetName = "Sheet1")
    {
        if (output is null) throw new ArgumentNullException(nameof(output));
        XlsxWriter.CheckSheetName(sheetName);
        XlsxWriter.Write(output, GetExportList(options), sheetName);
    }
}
