using Gridulator.Data;

namespace Gridulator.Docs.Features;

/// <summary>Editing: set editors on columns.</summary>
public sealed class EditingBasic : DocExample
{
    public override string Name => "editing-basic";

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("Code", "Code") { Width = 80 },

                // Type text
                new ColumnDefinition("Name", "Name") { Width = 150, Editor = "input" },

                // Choose from a list
                new ColumnDefinition("Category", "Category")
                {
                    Editor = "list",
                    EditorParams = new ParamBag().With("values", new[] { "Fruit", "Vegetables", "Drinks", "Snacks" }),
                },

                // Type a number
                new ColumnDefinition("Price", "Price") { HozAlign = HorizontalAlign.Right, Editor = "number" },

                // A click switches between true and false
                new ColumnDefinition("Discontinued", "Discontinued")
                {
                    HozAlign = HorizontalAlign.Center,
                    Formatter = "tickCross",
                    Editor = "tickCross",
                },
            },
        };
        // </basic>
        return options;
    }

    public override void Prepare(GridTable table) =>
        table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("Name")!);
}

/// <summary>Editing: settings passed to the editor (EditorParams).</summary>
public sealed class EditingParams : DocExample
{
    public override string Name => "editing-params";

    public override TableOptions CreateOptions()
    {
        // <params>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("Code", "Code") { Width = 80 },
                new ColumnDefinition("Name", "Name") { Width = 150 },

                // Make the choices from the values in the column
                new ColumnDefinition("Category", "Category")
                {
                    Editor = "list",
                    EditorParams = new ParamBag().With("valuesLookup", true),
                },

                // Separate the value from the text shown in the list. The value is "S", the list shows "Small"
                new ColumnDefinition("Size", "Size")
                {
                    Width = 100,
                    Editor = "list",
                    EditorParams = new ParamBag().With("values", new Dictionary<string, object?>
                    {
                        ["S"] = "Small",
                        ["M"] = "Medium",
                        ["L"] = "Large",
                    }),
                },
            },
        };
        // </params>
        options.Data = ProductCatalog.Create().Select(p => new Dictionary<string, object?>
        {
            ["Code"] = p.Code,
            ["Name"] = p.Name,
            ["Category"] = p.Category,
            ["Size"] = "M",
        }).ToList();
        return options;
    }

    public override void Prepare(GridTable table) =>
        table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("Size")!);
}

/// <summary>Editing: decide whether a cell can be edited.</summary>
public sealed class EditingEditable : DocExample
{
    public override string Name => "editing-editable";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <editable>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // The column has an editor, but editing is not allowed now
                new ColumnDefinition("Code", "Code") { Editor = "input", Editable = false },
                new ColumnDefinition("Name", "Name") { Editor = "input" },

                // The price of a discontinued product cannot be changed
                new ColumnDefinition("Price", "Price")
                {
                    Editor = "number",
                    EditableFunction = cell => !((Product)cell.Row.Data).Discontinued,
                },
                new ColumnDefinition("Discontinued", "Discontinued") { Formatter = "tickCross" },
            },
        };
        // </editable>
        return options;
    }

    public override string? Output(GridTable table)
    {
        var lines = new List<string>();
        foreach (var row in table.GetRows().Skip(7).Take(2))
        {
            var p = (Product)row.Data;
            var cells = table.GetColumns().Select(c => $"{c.Title}={(table.Edit.IsEditable(row.GetCell(c)) ? "yes" : "no")}");
            lines.Add($"{p.Name} (Discontinued={p.Discontinued}): {string.Join(" ", cells)}");
        }

        return string.Join("\n", lines) + "\n";
    }
}

/// <summary>Editing: change the action that starts editing.</summary>
public sealed class EditingTrigger : DocExample
{
    public override string Name => "editing-trigger";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <trigger>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // Start editing with a double-click
            EditTriggerEvent = EditTrigger.DoubleClick,
        };
        // </trigger>
        foreach (var c in options.Columns) c.Editor = "input";
        return options;
    }
}

/// <summary>Editing: editing events, and editing from code.</summary>
public sealed class EditingEvents : DocExample
{
    public override string Name => "editing-events";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns =
        {
            new ColumnDefinition("Name", "Name") { Editor = "input" },
            new ColumnDefinition("Price", "Price") { Editor = "number" },
        },
    };

    public override void AfterLoad(GridTable table)
    {
        // <events>
        // The editor opened
        table.Edit.CellEditing += (_, e) => Log($"CellEditing: {e.Cell.Column.Title}");

        // The edit was cancelled
        table.Edit.CellEditCancelled += (_, e) => Log($"CellEditCancelled: {e.Cell.Column.Title}");

        // The value changed (by editing or from code)
        table.CellValueChanged += (_, e) =>
            Log($"CellValueChanged: {e.Cell.Column.Title} {e.OldValue} -> {e.NewValue} ({e.Source})");

        // The value changed by editing
        table.CellEdited += (_, e) => Log($"CellEdited: {e.Cell.Column.Title} {e.OldValue} -> {e.NewValue}");
        // </events>

        // <code>
        var row = table.GetRows()[0];
        var price = row.GetCell("Price")!;

        // Start editing and commit the value (same as typing 150 in the editor and pressing Enter)
        Log("-- Commit 150");
        table.Edit.BeginEdit(price);
        table.Edit.Commit("150");

        // Start editing and cancel (same as the Esc key)
        Log("-- Cancel");
        table.Edit.BeginEdit(price);
        table.Edit.Cancel();

        // Commit without changing the value
        Log("-- Commit the same value");
        table.Edit.BeginEdit(price);
        table.Edit.Commit("150");

        // Change the value without the editor
        Log("-- SetValue");
        row.GetCell("Name")!.SetValue("Fuji apple");
        // </code>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
