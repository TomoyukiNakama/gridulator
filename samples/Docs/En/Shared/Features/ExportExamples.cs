using System.Globalization;
using System.IO;
using Gridulator.Data;
using Gridulator.Modules;

namespace Gridulator.Docs.Features;

/// <summary>Export: CSV.</summary>
public sealed class ExportCsv : DocExample
{
    public override string Name => "export-csv";

    // The English column titles are wider, so the image is wider than the default 440 to show the Stock column.
    public override int Width => 480;

    public override int Height => 200;

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns = ProductColumns(),
        InitialSort = new List<SortSpec> { new("Price", SortDirection.Desc) },
    };

    public override void AfterLoad(GridTable table) => table.Filter.SetFilter("Category", "=", "Snacks");

    public override string? Output(GridTable table)
    {
        // <csv>
        // Turn the rows after filtering and sorting into CSV text
        string csv = table.Export.ToCsv();
        // </csv>
        return csv + "\n";
    }
}

/// <summary>Export: save CSV to a file.</summary>
public sealed class ExportFile : DocExample
{
    public override string Name => "export-file";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override string? Output(GridTable table)
    {
        var path = Path.Combine(Path.GetTempPath(), "gridulator-docs-export.csv");
        Save(table, path);
        var bytes = File.ReadAllBytes(path);
        File.Delete(path);
        return $"First 4 bytes of the file: {bytes[0]:X2} {bytes[1]:X2} {bytes[2]:X2} {bytes[3]:X2}\n";
    }

    private static void Save(GridTable table, string path)
    {
        // <file>
        // For CSV opened in Excel, add a BOM at the start so non-ASCII text is not garbled.
        // File.WriteAllText saves as UTF-8 when you do not give an encoding
        string csv = table.Export.ToCsv(bom: true);
        File.WriteAllText(path, csv);
        // </file>
    }
}

/// <summary>Export: JSON.</summary>
public sealed class ExportJson : DocExample
{
    public override string Name => "export-json";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override string? Output(GridTable table)
    {
        // <json>
        // Turn only the first 2 rows into JSON text
        string json = table.Export.ToJson(table.GetRows(RowRange.Active).Take(2));
        // </json>
        return json + "\n";
    }
}

/// <summary>Export: per-column settings (columns not exported, shape of exported values).</summary>
public sealed class ExportColumns : DocExample
{
    public override string Name => "export-columns";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <columns>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("Code", "Code"),
                new ColumnDefinition("Name", "Name"),

                // Not exported (not copied to the clipboard either)
                new ColumnDefinition("Stock", "Stock") { Download = false },

                // Change the shape of the value only when exporting
                new ColumnDefinition("Release date", "ReleaseDate")
                {
                    Formatter = "datetime",
                    FormatterParams = new ParamBag().With("outputFormat", "yyyy/MM/dd"),
                    Accessor = (value, data, type, parameters, cell) =>
                        type == "download" && value is DateTime d ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : value,
                },
            },
        };
        // </columns>
        return options;
    }

    public override string? Output(GridTable table) => table.Export.ToCsv(table.GetRows().Take(2)) + "\n";
}

/// <summary>Export: JSON leaves out Download = false and hidden columns, like CSV.</summary>
public sealed class ExportJsonColumns : DocExample
{
    public override string Name => "export-json-columns";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns =
        {
            new ColumnDefinition("Code", "Code"),
            new ColumnDefinition("Stock", "Stock") { Download = false },
            new ColumnDefinition("Price", "Price") { Visible = false },
        },
    };

    public override string? Output(GridTable table) =>
        "ToCsv:\n" + table.Export.ToCsv(table.GetRows().Take(1)) + "\nToJson:\n" + table.Export.ToJson(table.GetRows().Take(1), indent: false) + "\n";
}

/// <summary>Export: an Excel (xlsx) file.</summary>
public sealed class ExportXlsx : DocExample
{
    public override string Name => "export-xlsx";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override string? Output(GridTable table)
    {
        var path = Path.Combine(Path.GetTempPath(), "gridulator-docs-export.xlsx");
        Save(table, path);
        var bytes = File.ReadAllBytes(path);
        File.Delete(path);
        return $"First 2 bytes of the file: {bytes[0]:X2} {bytes[1]:X2} (an xlsx file is a zip file)\n";
    }

    private static void Save(GridTable table, string path)
    {
        // <xlsx>
        // Name the sheet and make an Excel file
        byte[] xlsx = table.Export.ToXlsx(sheetName: "Products");
        File.WriteAllBytes(path, xlsx);
        // </xlsx>
    }
}

/// <summary>Export: an HTML table.</summary>
public sealed class ExportHtml : DocExample
{
    public override string Name => "export-html";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table) => table.Filter.SetFilter("Code", "in", new[] { "P-001", "P-002" });

    public override string? Output(GridTable table)
    {
        // <html>
        // Turn the rows after filtering (2 rows here) into an HTML <table>
        string html = table.Export.ToHtml();
        // </html>
        return html.Replace("<tr", "\n<tr").Replace("</tbody>", "\n</tbody>") + "\n";
    }
}

/// <summary>Export: JSON Lines.</summary>
public sealed class ExportJsonLines : DocExample
{
    public override string Name => "export-jsonl";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override string? Output(GridTable table)
    {
        // <jsonl>
        // Write one JSON object per line
        string lines = table.Export.ToJsonLines(table.GetRows(RowRange.Active).Take(2));
        // </jsonl>
        return lines + "\n";
    }
}

/// <summary>Export: get the rows to export and write them in any format.</summary>
public sealed class ExportList : DocExample
{
    public override string Name => "export-list";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns = ProductColumns(),
        GroupBy = new List<string> { "Category" },
    };

    public override void AfterLoad(GridTable table) => table.Filter.SetFilter("Code", "in", new[] { "P-001", "P-002", "P-009" });

    public override string? Output(GridTable table)
    {
        // <list>
        var text = new System.Text.StringBuilder();
        foreach (ExportRow row in table.Export.GetExportList())
        {
            // Text is the text as the table shows it. Join the cells with "|".
            // A slot covered by a cell that spans over it is null
            var cells = row.Cells.Select(cell => cell?.Text ?? "");
            text.AppendLine(row.Kind + ": " + string.Join(" | ", cells));
        }
        // </list>
        return text.ToString();
    }
}
