using System.Globalization;
using Gridulator.Modules;

namespace Gridulator.Docs.Features;

/// <summary>Validation: write rules on columns. The editor does not close with a value that breaks a rule.</summary>
public sealed class ValidationBasic : DocExample
{
    public override string Name => "validation-basic";

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("Code", "Code") { Width = 80 },

                // Cannot be empty. Up to 10 characters
                new ColumnDefinition("Name", "Name")
                {
                    Width = 150,
                    Editor = "input",
                    Validators = new List<string> { "required", "maxLength:10" },
                },
                new ColumnDefinition("Category", "Category"),

                // Cannot be empty. A number, 0 or more
                new ColumnDefinition("Price", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    Editor = "number",
                    Validators = new List<string> { "required", "numeric", "min:0" },
                },
            },
        };
        // </basic>
        return options;
    }

    public override void AfterLoad(GridTable table)
    {
        // <event>
        table.ValidationFailed += (_, e) =>
        {
            // e.Value is the entered value, e.Errors is the rules it broke
            Log($"Cannot enter \"{e.Value}\" in {e.Cell.Column.Title}: {string.Join(", ", e.Errors)}");
        };
        // </event>
    }

    // For the image, make the state after typing -5 in Price and pressing Enter
    public override void Prepare(GridTable table)
    {
        var cell = table.GetRows(RowRange.Display)[1].GetCell("Price")!;
        table.Edit.BeginEdit(cell, "-5");
        table.Edit.Commit("-5");
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Validation: commit invalid values too, and mark them (highlight).</summary>
public sealed class ValidationHighlight : DocExample
{
    public override string Name => "validation-highlight";

    public override TableOptions CreateOptions()
    {
        // <highlight>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // Commit values that break a rule too, and draw a red border on the cell
            ValidationMode = "highlight",
        };
        // </highlight>
        options.Columns[1].Editor = "input";
        options.Columns[1].Validators = new List<string> { "required" };
        options.Columns[3].Editor = "number";
        options.Columns[3].Validators = new List<string> { "min:0" };
        return options;
    }

    // For the image, make the state with an empty Name and -20 in Price
    public override void Prepare(GridTable table)
    {
        var rows = table.GetRows(RowRange.Display);
        table.Edit.BeginEdit(rows[1].GetCell("Name")!);
        table.Edit.Commit(string.Empty);
        table.Edit.BeginEdit(rows[3].GetCell("Price")!);
        table.Edit.Commit("-20");
    }
}

/// <summary>Validation: check from code.</summary>
public sealed class ValidationCode : DocExample
{
    public override string Name => "validation-code";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns =
        {
            new ColumnDefinition("Name", "Name") { Validators = new List<string> { "maxLength:12" } },
            new ColumnDefinition("Stock", "Stock") { Validators = new List<string> { "min:1" } },
        },
    };

    public override void AfterLoad(GridTable table)
    {
        // <code>
        // Check all cells and mark the invalid ones
        var invalid = table.Validate.ValidateTable();
        Log($"Invalid cells: {invalid.Count}");
        foreach (var cell in invalid.Take(3))
        {
            var product = (Product)cell.Row.Data;
            Log($"  {cell.Column.Title} of {product.Name}: {string.Join(", ", cell.ValidationErrors)}");
        }

        // Before setting a value, check whether it follows the rules (no mark)
        var stock = table.GetRows()[0].GetCell("Stock")!;
        Log($"Stock 0: [{string.Join(", ", table.Validate.Validate(stock, 0))}]");
        Log($"Stock 3: [{string.Join(", ", table.Validate.Validate(stock, 3))}]");

        // Remove all marks
        table.Validate.ClearValidation();
        Log($"After clearing: {table.Validate.InvalidCells.Count}");
        // </code>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Validation: write your own rules.</summary>
public sealed class ValidationCustom : DocExample
{
    public override string Name => "validation-custom";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions()
    {
        // <custom>
        // Register it with a name, and you can write it in Validators like "multipleOf:10".
        // The registration is shared by the whole app, so do it once at startup.
        // parameter gets the text after ":" ("10")
        ValidateModule.Validators["multipleOf"] = (cell, value, parameter) =>
            value is not int n || n % int.Parse((string)parameter!, CultureInfo.InvariantCulture) == 0;

        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("Name", "Name")
                {
                    Editor = "input",

                    // Write a rule used only by this column as a function
                    ValidatorFunctions = new List<ValidatorFunc>
                    {
                        (cell, value, parameter) => !(value as string ?? string.Empty).Contains("test"),
                    },
                },
                new ColumnDefinition("Stock", "Stock")
                {
                    Editor = "number",
                    Validators = new List<string> { "multipleOf:10" },
                },
            },
        };
        // </custom>
        return options;
    }

    public override void AfterLoad(GridTable table)
    {
        var row = table.GetRows()[0];
        string Check(string field, object? value) =>
            $"{field} = \"{value}\": [{string.Join(", ", table.Validate.Validate(row.GetCell(field)!, value))}]";
        _log.Add(Check("Name", "for test"));
        _log.Add(Check("Name", "Apple"));
        _log.Add(Check("Stock", 25));
        _log.Add(Check("Stock", 30));
    }

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
