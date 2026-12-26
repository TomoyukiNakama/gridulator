using Gridulator.Modules;

namespace Gridulator.Docs.Features;

/// <summary>Range selection: let the user select ranges of cells.</summary>
public sealed class RangeBasic : DocExample
{
    public override string Name => "range-basic";

    public override int Width => 500;

    public override int Height => 230;

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // How many ranges can be selected at once. int.MaxValue means no limit; 0 (the default) turns ranges off
            SelectableRange = int.MaxValue,
        };
        // </basic>
        return options;
    }

    // For the image: drag from the name in row 2 to the price in row 4, then Ctrl+drag over the stock of rows 6-7
    public override void Prepare(GridTable table)
    {
        var rows = table.GetRows(RowRange.Display);
        var columns = table.GetColumns();
        table.SelectRange.ResetRanges().SetBounds(rows[1].GetCell(columns[1]), rows[3].GetCell(columns[3]));
        table.SelectRange.AddRange(rows[5].GetCell(columns[4]), rows[6].GetCell(columns[4]));
    }
}

/// <summary>Range selection: make a range from code and read its values.</summary>
public sealed class RangeApi : DocExample
{
    public override string Name => "range-api";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns(), SelectableRange = int.MaxValue };

    public override string? Output(GridTable table)
    {
        var log = new System.Text.StringBuilder();
        table.SelectRange.RangeChanged += (sender, e) => log.AppendLine("RangeChanged: row positions " + e.Range.Top + "-" + e.Range.Bottom + ", column positions " + e.Range.Left + "-" + e.Range.Right);

        // <api>
        var rows = table.GetRows(RowRange.Display);
        var name = table.GetColumn("Name")!;
        var price = table.GetColumn("Price")!;

        // Select from the name in row 1 to the price in row 3 (added to the current ranges)
        CellRange range = table.SelectRange.AddRange(rows[0].GetCell(name), rows[2].GetCell(price));

        // Read the values: one dictionary of field and value per row
        foreach (var data in range.GetData())
        {
            log.AppendLine(data["Name"] + ": " + data["Category"] + ", " + data["Price"]);
        }

        // Move the end of the range to row 4
        range.SetEndBound(rows[3].GetCell(price));
        // </api>

        log.AppendLine("Ranges: " + table.SelectRange.Ranges.Count + ", cells in this range: " + range.GetCells().Count);
        return log.ToString();
    }
}

/// <summary>Range selection: paste and clear.</summary>
public sealed class RangePaste : DocExample
{
    public override string Name => "range-paste";

    public override int Width => 500;

    public override int Height => 200;

    public override TableOptions CreateOptions()
    {
        // <paste>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),
            SelectableRange = int.MaxValue,
            History = true,

            // Delete and Backspace clear the values of the active range
            SelectableRangeClearCells = true,
            // The value written into cleared cells (null by default)
            SelectableRangeClearCellsValue = 0,
        };
        // </paste>
        return options;
    }

    // For the image: select the stock of rows 2-5 and paste "10"
    public override void Prepare(GridTable table)
    {
        var rows = table.GetRows(RowRange.Display);
        var stock = table.GetColumn("Stock")!;
        table.SelectRange.ResetRanges().SetBounds(rows[1].GetCell(stock), rows[4].GetCell(stock));
        table.Clipboard.Paste("10");
    }

    public override string? Output(GridTable table)
    {
        var rows = table.GetRows(RowRange.Display);
        return string.Join("\n", rows.Take(6).Select(r => $"{r.GetValue("Name")}: stock {r.GetValue("Stock")}")) + "\n";
    }
}

/// <summary>Range selection: select columns and rows with the headers.</summary>
public sealed class RangeHeaders : DocExample
{
    public override string Name => "range-headers";

    public override int Width => 500;

    public override int Height => 230;

    public override TableOptions CreateOptions()
    {
        // <headers>
        var columns = ProductColumns();
        foreach (var column in columns)
        {
            // A header click should not sort (it selects the column)
            column.HeaderSort = false;
        }

        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = columns,
            SelectableRange = int.MaxValue,

            // Add a column of row numbers (the row header) in front
            RowHeader = new ColumnDefinition
            {
                Formatter = "rownum",
                HozAlign = HorizontalAlign.Center,
                HeaderSort = false,
                Resizable = false,
                Frozen = true,
                Width = 40,
            },

            // A press on a column header selects the whole column
            SelectableRangeColumns = true,
            // A press on a row header cell selects the whole row
            SelectableRangeRows = true,
        };
        // </headers>
        return options;
    }

    // For the image: drag down the row header from row 2 to row 4
    public override void Prepare(GridTable table)
    {
        var rows = table.GetRows(RowRange.Display);
        table.SelectRange.SelectRows(rows[1], rows[3]);
    }
}

/// <summary>Range selection: export only the range.</summary>
public sealed class RangeExport : DocExample
{
    public override string Name => "range-export";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns(), SelectableRange = int.MaxValue };

    public override string? Output(GridTable table)
    {
        var rows = table.GetRows(RowRange.Display);
        table.SelectRange.AddRange(rows[1].GetCell(table.GetColumn("Name")!), rows[2].GetCell(table.GetColumn("Price")!));

        // <export>
        // Export only the rows and columns of the active range
        var options = new ExportOptions { Range = ExportRowRange.Range };
        string html = table.Export.ToHtml(options);
        byte[] xlsx = table.Export.ToXlsx(options);
        IReadOnlyList<ExportRow> list = table.Export.GetExportList(options);
        // </export>

        var text = new System.Text.StringBuilder();
        foreach (var row in list)
        {
            text.AppendLine(row.Kind + ": " + string.Join(" | ", row.Cells.Select(c => c?.Text)));
        }

        return text.ToString();
    }
}

/// <summary>Range selection: fill cells with the fill handle.</summary>
public sealed class RangeFill : DocExample
{
    public override string Name => "range-fill";

    public override int Width => 500;

    public override int Height => 200;

    public override TableOptions CreateOptions()
    {
        // <fill>
        var columns = ProductColumns();
        columns[2].Editor = "input"; // Make the category column editable (cells that cannot be edited are not filled)

        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = columns,
            SelectableRange = int.MaxValue,
            History = true,

            // Show a dot at the bottom right of the range (the fill handle); drag it to fill cells
            SelectableRangeFill = true,
        };
        // </fill>
        return options;
    }

    // For the image: select the category of rows 2-3
    public override void Prepare(GridTable table)
    {
        var rows = table.GetRows(RowRange.Display);
        var category = table.GetColumn("Category")!;
        table.SelectRange.ResetRanges().SetBounds(rows[1].GetCell(category), rows[2].GetCell(category));
    }
}
