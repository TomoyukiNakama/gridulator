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

    private List<Column> ExportColumns() =>
        Table.Columns.VisibleLeaves.Where(c => c.Definition.Download && c.Field is not null).ToList();

    /// <summary>CSV text (Tabulator csv downloader): every value quoted, header row of titles.</summary>
    public string ToCsv(IEnumerable<Row>? rows = null, string delimiter = ",", bool bom = false)
    {
        var columns = ExportColumns();
        var sb = new StringBuilder();
        if (bom) sb.Append('\ufeff');
        sb.Append(string.Join(delimiter, columns.Select(c => Quote(c.Title))));
        foreach (var row in rows ?? Table.RowManager.ActiveRows)
        {
            var data = Table.Mutator.GetAccessedData(row, "download");
            sb.Append('\n');
            sb.Append(string.Join(delimiter, columns.Select(c =>
            {
                var v = data.TryGetValue(c.Field!, out var x) ? x : null;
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
    /// JSON array of row objects (Tabulator json downloader). Like the CSV, only visible columns with a field
    /// and <see cref="ColumnDefinition.Download"/> = true are written (upstream builds both from the same export list).
    /// </summary>
    public string ToJson(IEnumerable<Row>? rows = null, bool indent = true)
    {
        var columns = ExportColumns();
        var list = (rows ?? Table.RowManager.ActiveRows).Select(r =>
        {
            var data = Table.Mutator.GetAccessedData(r, "download");
            var item = new Dictionary<string, object?>(StringComparer.Ordinal);
            foreach (var c in columns) item[c.Field!] = data.TryGetValue(c.Field!, out var v) ? v : null;
            return (object?)item;
        }).ToList();
        var sb = new StringBuilder();
        FormatModule.WriteJson(sb, list, indent ? "\t" : null, 0);
        return sb.ToString();
    }
}
