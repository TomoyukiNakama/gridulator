// Ported from Tabulator (MIT) src/js/modules/Import/Import.js and defaults/importers/csv.js, json.js, array.js
using System.Collections;
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>
/// Reads CSV or JSON text and makes it the table's data (Tabulator "import" module). The application reads the file
/// (for example after an open-file dialog) and passes its text to <see cref="Import(string, string)"/>.
/// </summary>
public sealed class ImportModule : GridModule
{
    internal ImportModule(GridTable table)
        : base(table)
    {
    }

    /// <inheritdoc />
    public override string Name => "import";

    /// <summary>
    /// Importers by format name (Tabulator <c>Import.importers</c>): "csv" and "json". An importer turns text into a
    /// list of rows, each a list of values (the first row may be headers) or a field-to-value dictionary. Add an entry
    /// to import another format; return null, or throw, when the text cannot be read.
    /// </summary>
    public static Dictionary<string, Func<string, IEnumerable?>> Importers { get; } = new(StringComparer.Ordinal)
    {
        ["csv"] = ParseCsv,
        ["json"] = ParseJson,
    };

    /// <summary>Raised after an import replaced the table's data, with the new data objects (<c>importImported</c>).</summary>
    public event EventHandler<IReadOnlyList<object>>? Imported;

    /// <summary>Raised when an import fails, with the reason; the table's data is not changed (<c>importError</c>).</summary>
    public event EventHandler<string>? ImportError;

    /// <summary>
    /// Reads <paramref name="content"/> with the importer for <paramref name="format"/> and replaces the table's data
    /// with the rows, as <see cref="GridTable.SetData"/> does (Tabulator <c>import</c> after the file is read).
    /// </summary>
    /// <param name="content">The text of the file.</param>
    /// <param name="format">"csv" (default), "json", or a name added to <see cref="Importers"/>.</param>
    /// <returns>True when the data was replaced; false when the text could not be read or
    /// <see cref="TableOptions.ImportDataValidator"/> rejected it (then <see cref="ImportError"/> is raised).</returns>
    /// <remarks>
    /// CSV and list rows: when <see cref="TableOptions.AutoColumns"/> is on, the first row gives the field names.
    /// Otherwise, when every value of the first row is the title (or else the field) of a column, the first row is
    /// headers and each value goes to the column its header names. If not, values go to the table's columns by
    /// position (hidden columns included), and the first row is skipped when its first value is the first column's title. JSON must be an array of objects (or of arrays, read like CSV rows). The rows are made
    /// with <see cref="GridTable.CreateDataObject"/>, so a table of objects gets objects of the same class, with the
    /// text converted to the property types.
    /// </remarks>
    public bool Import(string content, string format = "csv")
    {
        if (content is null) throw new ArgumentNullException(nameof(content));
        if (format is null) throw new ArgumentNullException(nameof(format));
        if (!Importers.TryGetValue(format, out var importer)) throw new ArgumentException("No importer named \"" + format + "\".", nameof(format));
        IEnumerable? parsed;
        try
        {
            parsed = importer(content);
        }
        catch (Exception e) when (e is FormatException or ArgumentException or InvalidOperationException)
        {
            return Fail(e.Message);
        }

        return parsed is null ? Fail("Unable to import data") : Load(parsed);
    }

    /// <summary>
    /// Replaces the table's data with rows given as lists of values (Tabulator "array" importer). The rows are read as
    /// CSV rows are by <see cref="Import(string, string)"/>.
    /// </summary>
    /// <returns>True when the data was replaced; false when <see cref="TableOptions.ImportDataValidator"/> rejected it.</returns>
    public bool ImportArray(IEnumerable<IEnumerable<object?>> rows)
    {
        if (rows is null) throw new ArgumentNullException(nameof(rows));
        return Load(rows);
    }

    private bool Fail(string message)
    {
        ImportError?.Invoke(this, message);
        return false;
    }

    private bool Load(IEnumerable parsed)
    {
        var items = parsed.Cast<object?>().Where(x => x is not null).Cast<object>().ToList();
        List<IDictionary<string, object?>> data;
        if (items.Count > 0 && items[0] is IEnumerable and not string and not IDictionary<string, object?>)
        {
            var arrays = items.Select(i => i is IEnumerable e and not string ? e.Cast<object?>().ToList() : new List<object?> { i }).ToList();
            data = Table.Options.AutoColumns ? ArrayToObjects(arrays) : ArrayToColumns(arrays);
        }
        else
        {
            data = new List<IDictionary<string, object?>>();
            foreach (var item in items)
            {
                if (item is not IDictionary<string, object?> d) return Fail("Each row must be an object or a list of values");
                data.Add(d);
            }
        }

        if (Table.Options.ImportDataValidator?.Invoke(data) is { } error) return Fail(error);
        var objects = data.Select(Table.CreateDataObject).ToList();
        Table.SetData(objects);
        Imported?.Invoke(this, objects);
        return true;
    }

    private List<object?> TransformHeader(List<object?> headers) =>
        Table.Options.ImportHeaderTransform is { } t ? headers.Select(h => t(h, headers)).ToList() : headers;

    private List<object?> TransformData(List<object?> row) =>
        Table.Options.ImportValueTransform is { } t ? row.Select(v => t(v, row)).ToList() : row;

    // Upstream structureArrayToObject: the first row gives the keys.
    private List<IDictionary<string, object?>> ArrayToObjects(List<List<object?>> rows)
    {
        var keys = TransformHeader(rows[0]).Select(k => JsValue.ToDisplayString(k)).ToList();
        return rows.Skip(1).Select(values =>
        {
            values = TransformData(values);
            var row = new Dictionary<string, object?>(StringComparer.Ordinal);
            for (var i = 0; i < keys.Count; i++) row[keys[i]] = i < values.Count ? values[i] : null;
            return (IDictionary<string, object?>)row;
        }).ToList();
    }

    // Upstream structureArrayToColumns: drop the first row when its first value is the first column's title, then map
    // values to the columns (getColumns(): all leaf columns, hidden ones too) by position.
    private List<IDictionary<string, object?>> ArrayToColumns(List<List<object?>> rows)
    {
        // Differs from upstream: the row header column is not counted (upstream getColumns() includes it, so values
        // shift by one column).
        var columns = Table.Columns.Leaves.Where(c => !c.IsRowHeader).ToList();
        var firstRow = TransformHeader(rows[0]);

        // Differs from upstream: when every header names a column (by title, else by field), values go to the named
        // columns, as the clipboard's "table" paste does. Upstream always maps by position, so a file exported without
        // some columns (hidden columns, columns without a field) puts values in the wrong columns.
        var byName = HeaderColumns(firstRow, c => c.Definition.Title) ?? HeaderColumns(firstRow, c => c.Field);
        if (byName is not null)
        {
            return rows.Skip(1).Select(values =>
            {
                values = TransformData(values);
                var row = new Dictionary<string, object?>(StringComparer.Ordinal);
                for (var i = 0; i < values.Count && i < byName.Count; i++) row[byName[i].Field!] = values[i];
                return (IDictionary<string, object?>)row;
            }).ToList();
        }

        if (columns.Count > 0 && firstRow.Count > 0 && JsValue.IsTruthy(firstRow[0])
            && columns[0].Definition.Title is { } title && Equals(title, firstRow[0]))
        {
            rows = rows.Skip(1).ToList();
        }

        return rows.Select(values =>
        {
            values = TransformData(values);
            var row = new Dictionary<string, object?>(StringComparer.Ordinal);
            for (var i = 0; i < values.Count && i < columns.Count; i++)
            {
                if (columns[i].Field is { } field) row[field] = values[i];
            }

            return (IDictionary<string, object?>)row;
        }).ToList();
    }

    // The column with a field named by each header, or null when a header is empty or names no such column.
    private List<Column>? HeaderColumns(List<object?> headers, Func<Column, string?> key)
    {
        var result = new List<Column>();
        foreach (var h in headers)
        {
            var text = h as string;
            if (string.IsNullOrWhiteSpace(text)) return null;
            var column = Table.Columns.Leaves.FirstOrDefault(c => c.Field is not null && key(c) is { } k && k.Trim() == text!.Trim());
            if (column is null) return null;
            result.Add(column);
        }

        return result.Count == 0 ? null : result;
    }

    /// <summary>
    /// The "csv" importer: commas separate values, double quotes enclose values that hold commas, quotes ("") or line
    /// breaks; CR, LF and CRLF end a row. Every value is a string. Empty lines are skipped.
    /// </summary>
    internal static List<List<object?>> ParseCsv(string input)
    {
        // Upstream csv importer, character by character. Empty lines leave holes in the upstream array, which the
        // structuring step skips; here they are not added.
        var data = new List<List<object?>>();
        List<object?>? row = null;
        var value = new System.Text.StringBuilder();
        var inQuote = false;
        var start = input.Length > 0 && input[0] == '\ufeff' ? 1 : 0; // Differs from upstream: a leading BOM is ignored.

        void EndValue()
        {
            row ??= new List<object?>();
            row.Add(value.ToString());
            value.Clear();
        }

        void EndRow()
        {
            if (row is not null || value.Length > 0)
            {
                EndValue();
                data.Add(row!);
            }

            row = null;
        }

        for (var i = start; i < input.Length; i++)
        {
            var c = input[i];
            var next = i + 1 < input.Length ? input[i + 1] : '\0';
            if (c == '"' && inQuote && next == '"')
            {
                value.Append('"');
                i++;
                continue;
            }

            if (c == '"')
            {
                inQuote = !inQuote;
                row ??= new List<object?>();
                continue;
            }

            if (c == ',' && !inQuote)
            {
                EndValue();
                continue;
            }

            if ((c == '\r' || c == '\n') && !inQuote)
            {
                if (c == '\r' && next == '\n') i++;
                EndRow();
                continue;
            }

            row ??= new List<object?>();
            value.Append(c);
        }

        EndRow();
        return data;
    }

    /// <summary>The "json" importer: the text must be a JSON array.</summary>
    internal static IEnumerable? ParseJson(string input)
    {
        object? value;
        try
        {
            value = Json.Parse(input.TrimStart('\ufeff'));
        }
        catch (FormatException e)
        {
            throw new FormatException("JSON Import Error - File contents is invalid JSON: " + e.Message, e);
        }

        return value is List<object?> list ? list : throw new FormatException("JSON Import Error - The JSON must be an array of rows");
    }
}
