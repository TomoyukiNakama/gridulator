namespace Gridulator.Docs.Features;

/// <summary>Clipboard: options.</summary>
public sealed class ClipboardOptions : DocExample
{
    public override string Name => "clipboard-options";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <options>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),
            Index = "Code",

            // Use Ctrl+C and Ctrl+V (default true)
            Clipboard = true,

            // When copying rows, put the headers on the first line (default true)
            ClipboardCopyHeader = true,

            // Pasted rows overwrite the rows with the same Index (Code) (default "insert")
            ClipboardPasteAction = "update",
        };
        // </options>
        return options;
    }

    public override string? Output(GridTable table)
    {
        table.Clipboard.Paste("Code\tStock\nP-001\t77");
        return $"Stock of P-001: {table.GetRow("P-001")!.GetValue("Stock")}\n";
    }
}

/// <summary>Clipboard: make the copy text from code.</summary>
public sealed class ClipboardCopy : DocExample
{
    public override string Name => "clipboard-copy";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <copy>
        table.Clipboard.Copied += (_, text) => Log($"Copied: {text.Length} characters");

        // Filter to fruit only, then make the text to copy
        table.Filter.SetFilter("Category", "=", "Fruit");
        string text = table.Clipboard.CopyText();

        // Turn any rows into text without headers (Copied is not raised)
        string twoRows = table.Clipboard.ToText(table.GetRows().Take(2), includeHeader: false);
        // </copy>

        Log("--- First 3 lines of CopyText()");
        foreach (var line in text.Split('\n').Take(3)) Log(line);
        Log("--- ToText()");
        Log(twoRows);
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Clipboard: paste from code.</summary>
public sealed class ClipboardPaste : DocExample
{
    public override string Name => "clipboard-paste";

    // The English column titles are wider, so the image is wider than the default 440 to show the Stock column.
    public override int Width => 480;

    public override int Height => 230;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <paste>
        table.Clipboard.Pasted += (_, rows) => Log($"Pasted: {rows.Count} rows");

        // Tab-separated text. The headers on the first line decide the columns
        var text = "Code\tName\tCategory\tPrice\n" +
                   "N-001\tNew product A\tFruit\t120\n" +
                   "N-002\tNew product B\tVegetables\t80";

        // ClipboardPasteAction defaults to "insert". It adds rows where AddRowPos says.
        // AddRowPos defaults to Bottom (the end of the table). Here the rows go to the top
        table.Options.AddRowPos = AddRowPosition.Top;
        IReadOnlyList<Row> rows = table.Clipboard.Paste(text);
        // </paste>

        var first = table.GetRows(RowRange.Display)[0];
        Log($"First row of the table: {first.GetValue("Name")} (data type {first.Data.GetType().Name})");
    }

    private readonly List<string> _log = new();

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Clipboard: with range, paste from the chosen cell.</summary>
public sealed class ClipboardRange : DocExample
{
    public override string Name => "clipboard-range";

    // The English column titles are wider, so the image is wider than the default 440 to show the Stock column.
    public override int Width => 480;

    public override int Height => 230;

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns = ProductColumns(),
        Index = "Code",
        ClipboardPasteAction = "range",
    };

    public override void AfterLoad(GridTable table)
    {
        // <range>
        // Write to the right and down, starting from the price cell of Apple
        Cell start = table.GetRow("P-001")!.GetCell("Price")!;
        table.Clipboard.Paste("1000\t1\n2000\t2", start);
        // </range>
    }
}

/// <summary>Clipboard: knowing when text cannot be pasted.</summary>
public sealed class ClipboardPasteError : DocExample
{
    public override string Name => "clipboard-paste-error";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <pasteerror>
        table.Clipboard.PasteError += (_, text) => Log($"Could not paste: {text}");

        // With the default "insert", a single value (no tabs or line breaks) cannot be pasted
        table.Clipboard.Paste("Apple");
        // </pasteerror>
    }

    private readonly List<string> _log = new();

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
