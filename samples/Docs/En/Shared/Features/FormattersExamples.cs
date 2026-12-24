using System.Globalization;
using Gridulator.Data;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.Docs.Features;

/// <summary>Formatters: using built-in formatters (minimal code).</summary>
public sealed class FormattersBasic : DocExample
{
    public override string Name => "formatters-basic";

    public override int Width => 520;

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("Name", "Name") { Width = 150 },

                // Money: add "$" at the start, separate every 3 digits, and show no decimals
                new ColumnDefinition("Price", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    Formatter = "money",
                    FormatterParams = new ParamBag().With("symbol", "$").With("precision", 0),
                },

                // Date: show as year/month/day
                new ColumnDefinition("Release date", "ReleaseDate")
                {
                    Formatter = "datetime",
                    FormatterParams = new ParamBag().With("outputFormat", "yyyy/MM/dd"),
                },

                // true / false: show a check mark or a cross
                new ColumnDefinition("Discontinued", "Discontinued")
                {
                    HozAlign = HorizontalAlign.Center,
                    Formatter = "tickCross",
                },
            },
        };
        // </basic>
        return options;
    }
}

/// <summary>Formatters: formatters that draw shapes.</summary>
public sealed class FormattersShapes : DocExample
{
    public override string Name => "formatters-shapes";

    public override int Width => 520;

    public override int Height => 170;

    public override TableOptions CreateOptions()
    {
        // <shapes>
        var options = new TableOptions
        {
            Data = new List<Dictionary<string, object?>>
            {
                new() { ["Task"] = "Design", ["Progress"] = 100, ["Rating"] = 5, ["Risk"] = 10, ["Active"] = false, ["Color"] = "#4caf50" },
                new() { ["Task"] = "Build", ["Progress"] = 60, ["Rating"] = 3, ["Risk"] = 50, ["Active"] = true, ["Color"] = "#ff9800" },
                new() { ["Task"] = "Test", ["Progress"] = 20, ["Rating"] = 1, ["Risk"] = 90, ["Active"] = true, ["Color"] = "red" },
            },
            Columns =
            {
                new ColumnDefinition("Task", "Task"),

                // Show a value from 0 to 100 as a bar. Also write the value on the bar
                new ColumnDefinition("Progress", "Progress")
                {
                    Width = 110,
                    Formatter = "progress",
                    FormatterParams = new ParamBag().With("legend", true),
                },

                // Show a value from 0 to 5 as a number of stars
                new ColumnDefinition("Rating", "Rating") { Formatter = "star" },

                // Show a value from 0 to 100 as a colored circle: green, orange, red from small to large values
                new ColumnDefinition("Risk", "Risk")
                {
                    HozAlign = HorizontalAlign.Center,
                    Formatter = "traffic",
                    FormatterParams = new ParamBag().With("color", new[] { "green", "orange", "red" }),
                },

                // Show true / false as a switch
                new ColumnDefinition("Active", "Active") { Formatter = "toggle" },

                // Fill the cell with a color name or "#rrggbb"
                new ColumnDefinition("Color", "Color") { Formatter = "color", Width = 70 },
            },
        };
        // </shapes>
        return options;
    }
}

/// <summary>Formatters: text formatters (link / lookup / rownum / textarea).</summary>
public sealed class FormattersText : DocExample
{
    public override string Name => "formatters-text";

    public override int Width => 520;

    public override int Height => 170;

    public override TableOptions CreateOptions()
    {
        // <text>
        var options = new TableOptions
        {
            Data = new List<Dictionary<string, object?>>
            {
                new() { ["Site"] = "example.com", ["Status"] = 1, ["Tags"] = new[] { "New", "Urgent" } },
                new() { ["Site"] = "example.org", ["Status"] = 2, ["Tags"] = new[] { "On hold" } },
                new() { ["Site"] = "example.net", ["Status"] = 3, ["Tags"] = Array.Empty<string>() },
            },
            Columns =
            {
                // Row number (1, 2, 3, ... in display order)
                new ColumnDefinition("No.", "RowNum") { Formatter = "rownum", HozAlign = HorizontalAlign.Right, HeaderSort = false },

                // Link. The URL for a click is urlPrefix followed by the value
                new ColumnDefinition("Site", "Site")
                {
                    Formatter = "link",
                    FormatterParams = new ParamBag().With("urlPrefix", "https://"),
                },

                // Replace the value with text from a fixed table
                new ColumnDefinition("Status", "Status")
                {
                    Formatter = "lookup",
                    FormatterParams = new ParamBag().With("1", "Received").With("2", "In progress").With("3", "Done"),
                },

                // Join the array elements with a delimiter
                new ColumnDefinition("Tags", "Tags")
                {
                    Formatter = "array",
                    FormatterParams = new ParamBag().With("delimiter", " / "),
                },
            },
        };
        // </text>
        return options;
    }
}

/// <summary>Formatters: making your own display with a function.</summary>
public sealed class FormattersFunction : DocExample
{
    public override string Name => "formatters-function";

    public override int Width => 520;

    public override TableOptions CreateOptions()
    {
        // <function>
        var stock = new ColumnDefinition("Stock", "Stock")
        {
            HozAlign = HorizontalAlign.Right,

            // For rows with 0 stock, show "Sold out" in red bold text
            FormatterFunction = (cell, parameters) =>
            {
                var value = (int)cell.Value!;
                if (value == 0)
                {
                    return new TextContent("Sold out") { Foreground = GridColor.Parse("#d32f2f"), Bold = true };
                }

                return CellContent.FromText(value.ToString("N0", CultureInfo.CurrentCulture));
            },
        };
        // </function>
        var columns = ProductColumns();
        columns[4] = stock;
        return new TableOptions { Data = ProductCatalog.Create(), Columns = columns };
    }
}

/// <summary>Formatters: registering a formatter by name.</summary>
public sealed class FormattersRegister : DocExample
{
    public override string Name => "formatters-register";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <register>
        // Register once when the app starts. The registered name can be used in all tables
        FormatModule.Formatters["percent"] = (cell, parameters) =>
        {
            var digits = parameters.GetIntOrNull("digits") ?? 0;
            return cell.Value is null
                ? CellContent.Empty
                : CellContent.FromText((Convert.ToDouble(cell.Value, CultureInfo.InvariantCulture) * 100).ToString("F" + digits, CultureInfo.CurrentCulture) + "%");
        };

        // Where it is used, write the name and the settings
        var column = new ColumnDefinition("Rate", "Rate")
        {
            Formatter = "percent",
            FormatterParams = new ParamBag().With("digits", 1),
        };
        // </register>
        return new TableOptions
        {
            Data = new List<Dictionary<string, object?>> { new() { ["Rate"] = 0.1234 }, new() { ["Rate"] = null } },
            Columns = { column },
        };
    }

    public override string? Output(GridTable table) =>
        string.Join("\n", table.GetRows().Select(r => "[" + table.Format.FormatText(r.GetCell("Rate")!) + "]")) + "\n";
}
