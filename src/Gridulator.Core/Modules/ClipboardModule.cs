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

    /// <summary>
    /// Raised with the pasted text when it cannot be pasted and nothing changes (Tabulator <c>clipboardPasteError</c>):
    /// a single value with the "insert", "update" or "replace" action, or the "range" action without a focused cell
    /// that is displayed (in the body or in a frozen row).
    /// </summary>
    public event EventHandler<string>? PasteError;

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
        var columns = Table.Columns.VisibleLeaves.Where(c => c.Definition.Download != false && c.Field is not null).ToList();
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

    /// <summary>Builds the text for copying one cell and raises <see cref="Copied"/>, like <see cref="CopyText"/>.</summary>
    internal string CopyCellText(Cell cell)
    {
        var text = CellText(cell);
        Copied?.Invoke(this, text);
        return text;
    }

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
        if (Table.SelectRange.IsEnabled && Table.SelectRange.ActiveRange is { IsInitialized: true, IsRemoved: false } range)
        {
            var pasted = PasteIntoRange(text, range);
            if (pasted.Count > 0) Pasted?.Invoke(this, pasted);
            return pasted;
        }

        var action = Table.Options.ClipboardPasteAction;
        if (!CanParse(text, action, focusedCell))
        {
            // Upstream: the paste parser returned false.
            PasteError?.Invoke(this, text);
            return Array.Empty<Row>();
        }

        IReadOnlyList<Row> result = action == "range"
            ? PasteRange(text, focusedCell)
            : PasteRows(text, action);
        if (result.Count > 0) Pasted?.Invoke(this, result);
        return result;
    }

    // Mirrors the parsers' failure cases: upstream "table" returns false for a single value, "range" without a start cell.
    private bool CanParse(string text, string action, Cell? focusedCell) => action == "range"
        ? focusedCell is not null
            && (Table.RowManager.DisplayRows.Contains(focusedCell.Row) || Table.FrozenRows.IsRowFrozen(focusedCell.Row))
            && Table.Columns.VisibleLeaves.Contains(focusedCell.Column)
        : ParseTable(text) is not null;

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
                    // Upstream pasteActions.update: table.updateOrAddData(data). Rows not found by the index field
                    // are added (at AddRowPos). Fields whose text cannot be converted to the field's type are left
                    // unchanged in updated rows and at their default in added rows, as with "insert".
                    affected.AddRange(Table.UpdateOrAddDataInternal(rowsData, skipConversionErrors: true));
                    break;
                case "replace":
                    // Upstream pasteActions.replace: table.setData(data). While bound to a collection the grid can
                    // change, the pasted rows replace its items instead, so the binding keeps working.
                    Table.SetRows(rowsData.Select(Table.CreateDataObject).ToList());
                    affected.AddRange(Table.RowManager.Rows);
                    break;
                default: // insert: upstream pasteActions.insert is table.addData(data) -> position follows AddRowPos
                    affected.AddRange(Table.AddData(rowsData.Select(Table.CreateDataObject).ToList()));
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
        // Upstream pasteActions.range (SelectRange extension) starts at the active range's first cell and walks
        // rowManager.activeRows; a range can only cover display rows, so it never starts in a frozen row. Gridulator
        // starts at the focused cell and walks the rows in keyboard order: frozen rows first, then the display rows.
        var display = Table.FrozenRows.RowsInNavigationOrder();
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
                    Table.SetCellValue(cell, ValueConverter.ConvertForField(grid[i][j], cell.Value?.GetType() ?? typeof(string)), CellChangeSource.Paste);
                }
                catch (ValueConversionException)
                {
                    // The text cannot be stored in the cell's type (e.g. "abc" for an int): leave the cell unchanged
                    // and paste the rest. Exceptions from the item's own setter are not caught.
                }
            }

            affected.Add(row);
        }

        return affected;
    }

    /// <summary>
    /// Text for copying a cell range: its rows and columns, tab separated, without a header row (upstream
    /// clipboardCopyRowRange "range" with the column headers turned off). Raises <see cref="Copied"/>.
    /// </summary>
    internal string CopyRangeText(CellRange range)
    {
        var columns = range.GetColumns();
        var sb = new StringBuilder();
        foreach (var row in range.GetRows())
        {
            var data = Table.Mutator.GetAccessedData(row, "clipboard");
            sb.Append(string.Join("\t", columns.Select(c =>
                Escape(JsValue.ToDisplayString(c.Field is { } f && data.TryGetValue(f, out var v) ? v : null)))));
            sb.Append('\n');
        }

        var text = sb.ToString().TrimEnd('\n');
        Copied?.Invoke(this, text);
        return text;
    }

    /// <summary>
    /// Pastes into the active range (upstream pasteParsers.range and pasteActions.range). When the range is one cell
    /// the pasted block keeps its own size from there; otherwise it fills the range, repeating the pasted rows and
    /// values as often as needed. Columns without a field are skipped; text that cannot be converted to the cell's
    /// type leaves the cell unchanged. One undo restores the whole paste.
    /// </summary>
    private IReadOnlyList<Row> PasteIntoRange(string text, CellRange range)
    {
        var data = ParseTsv(text);
        var rows = Table.SelectRange.RangeRows();
        var columns = Table.SelectRange.RangeColumns();
        if (data.Count == 0 || range.Top >= rows.Count || range.Left >= columns.Count)
        {
            PasteError?.Invoke(this, text);
            return Array.Empty<Row>();
        }

        var single = range.Top == range.Bottom && range.Left == range.Right;
        var height = single ? data.Count : range.Bottom - range.Top + 1;
        var width = single ? data[0].Count : range.Right - range.Left + 1;
        var affected = new List<Row>();
        Table.BlockRedraw();
        try
        {
            using (Table.History.Group())
            {
                for (var i = 0; i < height && range.Top + i < rows.Count; i++)
                {
                    var row = rows[range.Top + i];
                    var item = data[i % data.Count];
                    for (var j = 0; j < width && range.Left + j < columns.Count; j++)
                    {
                        var column = columns[range.Left + j];
                        if (column.Field is null || item.Count == 0) continue;
                        var cell = row.GetCell(column);
                        try
                        {
                            Table.SetCellValue(cell, ValueConverter.ConvertForField(item[j % item.Count], cell.Value?.GetType() ?? typeof(string)), CellChangeSource.Paste);
                        }
                        catch (ValueConversionException)
                        {
                            // Left unchanged, as with the "range" paste action.
                        }
                    }

                    affected.Add(row);
                }
            }
        }
        finally
        {
            Table.RestoreRedraw();
        }

        return affected;
    }

    /// <summary>
    /// The "table" paste parser: maps columns by header title, then by field, otherwise by position.
    /// Returns null when the text is a single value (upstream returns false).
    /// </summary>
    /// <remarks>
    /// Upstream splits on newlines and tabs only. Gridulator's copy quotes values that contain tabs, newlines or
    /// quotes (see <see cref="ToText"/>), so the text is read with <see cref="ParseTsv"/> to get such values back.
    /// </remarks>
    internal List<Dictionary<string, object?>>? ParseTable(string text)
    {
        var data = ParseTsv(text);
        if (data.Count == 0 || (data.Count == 1 && data[0].Count < 2)) return null;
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

        // Differs from upstream: values pasted by position skip the row header column (upstream counts it).
        if (!headerFound) map = Table.Columns.VisibleLeaves.Where(c => !c.IsRowHeader).Cast<Column?>().ToList();
        if (headerFound) data.RemoveAt(0);

        return data.Select(item =>
        {
            var row = new Dictionary<string, object?>(StringComparer.Ordinal);
            for (var i = 0; i < item.Count && i < map.Count; i++)
            {
                if (map[i]?.Field is { } f) row[f] = item[i];
            }

            return row;
        }).ToList();
    }
}
