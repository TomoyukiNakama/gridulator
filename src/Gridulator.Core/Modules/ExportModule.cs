// Ported from Tabulator (MIT) src/js/modules/Download/Download.js and defaults/downloaders/csv.js, json.js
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
        Table.Columns.Leaves.Where(c => c.Definition.Download ?? (c.Visible && c.Field is not null)).ToList();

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
}
