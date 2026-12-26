using System.IO;

namespace Gridulator.Docs.Features;

/// <summary>Import: make CSV text the table's data.</summary>
public sealed class ImportCsv : DocExample
{
    public override string Name => "import-csv";

    public override int Width => 480;

    public override int Height => 104;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <csv>
        // The first line holds headers. Each header names the column its values go to
        string csv =
            "Code,Name,Price\n" +
            "N-001,Roasted tea,150\n" +
            "N-002,\"Pancake, red bean\",220\n";
        bool ok = table.Import.Import(csv);
        // </csv>
    }

    public override string? Output(GridTable table) =>
        string.Join("\n", table.GetData().Cast<Product>().Select(p => $"{p.Code} {p.Name} {p.Price} (type of Price: {p.Price.GetType().Name})")) + "\n";
}

/// <summary>Import: read a file and report when it cannot be read.</summary>
public sealed class ImportFile : DocExample
{
    public override string Name => "import-file";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override string? Output(GridTable table)
    {
        var path = Path.Combine(Path.GetTempPath(), "gridulator-docs-import.json");
        File.WriteAllText(path, "[{\"Code\":\"N-001\",\"Name\":\"Roasted tea\"");
        var log = new System.Text.StringBuilder();
        table.Import.ImportError += (sender, message) => log.AppendLine("ImportError: " + message);
        var ok = Load(table, path);
        File.Delete(path);
        return log + $"Returned: {ok}, row count: {table.GetDataCount()} (unchanged)\n";
    }

    private static bool Load(GridTable table, string path)
    {
        // <file>
        // Reading the file is the application's job. Pass the text to Import
        string text = File.ReadAllText(path);
        return table.Import.Import(text, "json");
        // </file>
    }
}

/// <summary>Import: fix values and check the rows before importing.</summary>
public sealed class ImportOptions : DocExample
{
    public override string Name => "import-options";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <options>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // Remove spaces around each value
            ImportValueTransform = (value, row) => value is string s ? s.Trim() : value,

            // Refuse more than 100 rows. Return null to accept the rows
            ImportDataValidator = rows => rows.Count > 100 ? "Import at most 100 rows" : null,
        };
        // </options>
        return options;
    }

    public override string? Output(GridTable table)
    {
        table.Import.Import("Code,Name\n N-001 , Roasted tea \n");
        var p = (Product)table.GetData()[0];
        return $"[{p.Code}] [{p.Name}]\n";
    }
}
