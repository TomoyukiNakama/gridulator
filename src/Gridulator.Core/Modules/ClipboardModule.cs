// Ported from Tabulator (MIT) src/js/modules/Clipboard/Clipboard.js and defaults/pasteParsers.js / pasteActions.js
using System.Text;
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>
/// Clipboard text conversion (Tabulator "clipboard" module). The platform reads/writes the system
/// clipboard and calls <see cref="CopyText"/> / <see cref="Paste"/>.
/// </summary>
public sealed class ClipboardModule : GridModule
{
    internal ClipboardModule(GridTable table)
        : base(table)
    {
    }

    /// <inheritdoc />
    public override string Name => "clipboard";

    /// <summary>Raised after a copy, with the text placed on the clipboard (Tabulator <c>clipboardCopied</c>).</summary>
    public event EventHandler<string>? Copied;

    /// <summary>Raised after a paste, with the rows affected (Tabulator <c>clipboardPasted</c>).</summary>
    public event EventHandler<IReadOnlyList<Row>>? Pasted;

    /// <summary>Rows for a copy range: "active", "visible", "selected" or "all".</summary>
    internal IReadOnlyList<Row> RowsForRange(string range) => range switch
    {
        "all" => Table.RowManager.Rows,
        "selected" => Table.Selection.SelectedRows,
        "visible" => Table.RowManager.DisplayRows.OfType<Row>().ToList(),
        _ => Table.RowManager.ActiveRows,
    };

    /// <summary>
    /// Builds tab-separated text for a copy (Tabulator <c>copyToClipboard</c>). When <paramref name="range"/> is null
    /// the table option is used, except that selected rows are copied when any are selected.
    /// </summary>
    public string CopyText(string? range = null)
    {
        range ??= Table.Selection.SelectedRows.Count > 0 ? "selected" : Table.Options.ClipboardCopyRowRange;
        var text = ToText(RowsForRange(range), Table.Options.ClipboardCopyHeader);
        Copied?.Invoke(this, text);
        return text;
    }

    /// <summary>Tab-separated text for rows over visible, clipboard-enabled columns.</summary>
    public string ToText(IEnumerable<Row> rows, bool includeHeader)
    {
        if (rows is null) throw new ArgumentNullException(nameof(rows));
        var columns = Table.Columns.VisibleLeaves.Where(c => c.Definition.Download && c.Field is not null).ToList();
        var sb = new StringBuilder();
        if (includeHeader) sb.Append(string.Join("\t", columns.Select(c => Escape(c.Title)))).Append('\n');
        foreach (var row in rows)
        {
            var data = Table.Mutator.GetAccessedData(row, "clipboard");
            sb.Append(string.Join("\t", columns.Select(c => Escape(JsValue.ToDisplayString(data.TryGetValue(c.Field!, out var v) ? v : null)))));
            sb.Append('\n');
        }

        return sb.ToString().TrimEnd('\n');
    }

    /// <summary>Text for a single cell (copying the focused cell).</summary>
    internal string CellText(Cell cell) => JsValue.ToDisplayString(cell?.Value);

    // Tabs/newlines inside a value would break the table layout when pasted into a spreadsheet,
    // so such values are quoted the way Excel does.
    private static string Escape(string value) =>
        value.IndexOfAny(new[] { '\t', '\n', '\r', '"' }) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;

    /// <summary>Parses tab-separated text (with Excel-style quoting) into rows of strings.</summary>
    internal static List<List<string>> ParseTsv(string text)
    {
        var rows = new List<List<string>>();
        if (string.IsNullOrEmpty(text)) return rows;
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else inQuotes = false;
                }
                else field.Append(c);
                continue;
            }

            switch (c)
            {
                case '"' when field.Length == 0:
                    inQuotes = true;
                    break;
                case '\t':
                    row.Add(field.ToString());
                    field.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    row.Add(field.ToString());
                    field.Clear();
                    rows.Add(row);
                    row = new List<string>();
                    break;
                default:
                    field.Append(c);
                    break;
            }
        }

        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add(row);
        }

        return rows;
    }

    /// <summary>
    /// Pastes text using <see cref="TableOptions.ClipboardPasteAction"/> (Tabulator <c>paste</c> with the "table" parser).
    /// <paramref name="focusedCell"/> is the start cell for the "range" action. Returns the affected rows.
    /// </summary>
    public IReadOnlyList<Row> Paste(string text, Cell? focusedCell = null)
    {
        if (!Table.Options.ClipboardPaste || string.IsNullOrEmpty(text)) return Array.Empty<Row>();
        var action = Table.Options.ClipboardPasteAction;
        IReadOnlyList<Row> result = action == "range"
            ? PasteRange(text, focusedCell)
            : PasteRows(text, action);
        if (result.Count > 0) Pasted?.Invoke(this, result);
        return result;
    }

    private IReadOnlyList<Row> PasteRows(string text, string action)
    {
        var rowsData = ParseTable(text);
        if (rowsData is null) return Array.Empty<Row>();
        var affected = new List<Row>();
        Table.BlockRedraw();
        try
        {
            switch (action)
            {
                case "update":
                    foreach (var data in rowsData)
                    {
                        if (!data.TryGetValue(Table.Options.Index, out var key)) continue;
                        var row = Table.GetRow(key);
                        if (row is null) continue;
                        Table.UpdateRow(row, data);
                        affected.Add(row);
                    }

                    break;
                case "replace":
                    Table.SetData(rowsData.Select(Table.CreateDataObject).ToList());
                    affected.AddRange(Table.RowManager.Rows);
                    break;
                default: // insert: upstream addData(rows, true) -> at the top
                    affected.AddRange(Table.AddData(rowsData.Select(Table.CreateDataObject).ToList(), top: true));
                    break;
            }
        }
        finally
        {
            Table.RestoreRedraw();
        }

        return affected;
    }

    private IReadOnlyList<Row> PasteRange(string text, Cell? start)
    {
        if (start is null) return Array.Empty<Row>();
        var grid = ParseTsv(text);
        var display = Table.RowManager.DisplayRows.OfType<Row>().ToList();
        var columns = Table.Columns.VisibleLeaves.ToList();
        var r0 = display.IndexOf(start.Row);
        var c0 = columns.IndexOf(start.Column);
        if (r0 < 0 || c0 < 0) return Array.Empty<Row>();
        var affected = new List<Row>();
        for (var i = 0; i < grid.Count && r0 + i < display.Count; i++)
        {
            var row = display[r0 + i];
            for (var j = 0; j < grid[i].Count && c0 + j < columns.Count; j++)
            {
                var column = columns[c0 + j];
                if (column.Field is null) continue;
                var cell = row.GetCell(column);
                try
                {
                    Table.SetCellValue(cell, ValueConverter.ConvertTo(grid[i][j], cell.Value?.GetType() ?? typeof(string)), CellChangeSource.Paste);
                }
                catch (FormatException)
                {
                    // Skip values that do not fit the cell type.
                }
            }

            affected.Add(row);
        }

        return affected;
    }

    /// <summary>
    /// The "table" paste parser: maps columns by header title, then by field, otherwise by position.
    /// Returns null when the text is a single value (upstream returns false).
    /// </summary>
    internal List<Dictionary<string, object?>>? ParseTable(string text)
    {
        var data = text.Replace("\r\n", "\n").Split('\n').Select(r => r.Split('\t')).ToList();
        if (data.Count > 0 && data[data.Count - 1].Length == 1 && data[data.Count - 1][0].Length == 0) data.RemoveAt(data.Count - 1);
        if (data.Count == 0 || (data.Count == 1 && data[0].Length < 2)) return null;
        var columns = Table.Columns.Leaves;

        List<Column?> Map(Func<Column, string?> key)
        {
            return data[0].Select(v => (Column?)columns.FirstOrDefault(c =>
                !string.IsNullOrWhiteSpace(v) && key(c) is { } k && k.Trim() == v.Trim())).ToList();
        }

        var map = Map(c => c.Definition.Title);
        var headerFound = map.All(c => c is not null);
        if (!headerFound)
        {
            map = Map(c => c.Field);
            headerFound = map.All(c => c is not null);
        }

        if (!headerFound) map = Table.Columns.VisibleLeaves.Cast<Column?>().ToList();
        if (headerFound) data.RemoveAt(0);

        return data.Select(item =>
        {
            var row = new Dictionary<string, object?>(StringComparer.Ordinal);
            for (var i = 0; i < item.Length && i < map.Count; i++)
            {
                if (map[i]?.Field is { } f) row[f] = item[i];
            }

            return row;
        }).ToList();
    }
}
