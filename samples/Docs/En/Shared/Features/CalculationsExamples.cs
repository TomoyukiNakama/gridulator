using Gridulator.Data;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.Docs.Features;

/// <summary>Calculation rows: show calculations at the top and bottom.</summary>
public sealed class CalculationsBasic : DocExample
{
    public override string Name => "calculations-basic";

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // Show the number of product names in the bottom calculation row
                new ColumnDefinition("Name", "Name") { Width = 150, BottomCalc = "count" },
                new ColumnDefinition("Category", "Category"),

                // Show the average in the top row and the maximum in the bottom row
                new ColumnDefinition("Price", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    TopCalc = "avg",
                    BottomCalc = "max",
                },

                // Show the total in the bottom row
                new ColumnDefinition("Stock", "Stock") { HozAlign = HorizontalAlign.Right, BottomCalc = "sum" },
            },
        };
        // </basic>
        return options;
    }
}

/// <summary>Calculation rows: check the results of the built-in calculations (backs up the table in the docs).</summary>
public sealed class CalculationsBuiltIn : DocExample
{
    public override string Name => "calculations-builtin";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new()
    {
        Data = new List<Dictionary<string, object?>>
        {
            new() { ["Value"] = 100 },
            new() { ["Value"] = 250 },
            new() { ["Value"] = 250 },
            new() { ["Value"] = null },
        },
        Columns = { new ColumnDefinition("Value", "Value") },
    };

    public override string? Output(GridTable table)
    {
        var lines = new List<string> { "Values: 100, 250, 250, null" };
        foreach (var name in new[] { "avg", "max", "min", "sum", "concat", "count", "unique" })
        {
            table.SetColumns(new[] { new ColumnDefinition("Value", "Value") { BottomCalc = name } });
            table.Calcs.Recalculate();
            var value = table.Calcs.BottomRow!.GetValue(table.GetColumns()[0]);
            lines.Add($"{name}: {value}");
        }

        return string.Join("\n", lines) + "\n";
    }
}

/// <summary>Calculation rows: write your own calculation function.</summary>
public sealed class CalculationsFunction : DocExample
{
    public override string Name => "calculations-function";

    public override int Width => 540;

    public override TableOptions CreateOptions()
    {
        // <function>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),
        };

        // Price: the value of the stock (price x stock), calculated from the data of the rows
        options.Columns[3].BottomCalcFunction = (values, data, parameters) =>
            data.Cast<Product>().Sum(p => p.Price * p.Stock);

        // Show the result as a dollar amount (see "Formatting calculation results")
        options.Columns[3].BottomCalcFormatter = "money";
        options.Columns[3].BottomCalcFormatterParams = new ParamBag().With("symbol", "$").With("precision", 0);

        // Stock: count the products with 0 stock
        options.Columns[4].BottomCalcFunction = (values, data, parameters) =>
            $"Out of stock {values.Count(v => (int)v! == 0)}";
        // </function>
        return options;
    }
}

/// <summary>Calculation rows: format the calculation results.</summary>
public sealed class CalculationsFormatter : DocExample
{
    public override string Name => "calculations-formatter";

    public override int Width => 500;

    public override TableOptions CreateOptions()
    {
        // <formatter>
        var columns = ProductColumns();

        // Price: show the prices in dollars
        columns[3].Formatter = "money";
        columns[3].FormatterParams = new ParamBag().With("symbol", "$").With("precision", 0);

        // Show the total in dollars too. Calculation rows do not use Formatter, so set it for the bottom row
        columns[3].BottomCalc = "sum";
        columns[3].BottomCalcFormatter = "money";
        columns[3].BottomCalcFormatterParams = new ParamBag().With("symbol", "$").With("precision", 0);

        // Stock: write your own formatter as a function
        columns[4].BottomCalc = "sum";
        columns[4].BottomCalcFormatterFunction = (cell, parameters) => CellContent.FromText($"{cell.Value} items");

        var options = new TableOptions { Data = ProductCatalog.Create(), Columns = columns };
        // </formatter>
        return options;
    }
}

/// <summary>Calculation rows: calculations per group.</summary>
public sealed class CalculationsGroup : DocExample
{
    public override string Name => "calculations-group";

    public override int Width => 460;

    public override int Height => 400;

    public override TableOptions CreateOptions()
    {
        // <group>
        var columns = ProductColumns();
        columns[4].BottomCalc = "sum";

        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = columns,
            GroupBy = new List<string> { "Category" },

            // Show calculations only inside groups (not at the bottom of the table)
            ColumnCalcs = ColumnCalcsMode.Group,
        };
        // </group>
        return options;
    }
}

/// <summary>Calculation rows: read calculation values from code.</summary>
public sealed class CalculationsRead : DocExample
{
    public override string Name => "calculations-read";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions()
    {
        var columns = ProductColumns();
        columns[4].BottomCalc = "sum";
        return new TableOptions { Data = ProductCatalog.Create(), Columns = columns };
    }

    public override void AfterLoad(GridTable table)
    {
        // <read>
        var stock = table.GetColumn("Stock")!;

        // The calculation row at the bottom of the table (null if there is none)
        var bottom = table.Calcs.BottomRow;
        Log($"Total stock: {bottom?.GetValue(stock)}");

        // After filtering, it recalculates with only the remaining rows
        table.Filter.SetFilter("Category", "=", "Fruit");
        Log($"Total stock of fruit: {table.Calcs.BottomRow?.GetValue(stock)}");
        // </read>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Calculation rows: pass settings to a calculation. Register one by name.</summary>
public sealed class CalculationsParams : DocExample
{
    public override string Name => "calculations-params";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <register>
        // Register once when the app starts (usable in every table)
        ColumnCalcsModule.Calculations["outOfStock"] = (values, data, parameters) => values.Count(v => (int)v! == 0);
        // </register>

        // <params>
        var columns = ProductColumns();

        // Round the average to a whole number
        columns[3].BottomCalc = "avg";
        columns[3].BottomCalcParams = new ParamBag().With("precision", 0);

        // Use the registered name
        columns[4].BottomCalc = "outOfStock";
        // </params>
        return new TableOptions { Data = ProductCatalog.Create(), Columns = columns };
    }

    public override string? Output(GridTable table)
    {
        var bottom = table.Calcs.BottomRow!;
        return $"Average price: {bottom.GetValue(table.GetColumn("Price")!)}\nProducts with 0 stock: {bottom.GetValue(table.GetColumn("Stock")!)}\n";
    }
}
