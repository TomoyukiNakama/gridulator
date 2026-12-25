using System.Globalization;
using System.IO;
using Gridulator.Data;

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
