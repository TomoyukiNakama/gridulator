namespace Gridulator.Docs.Features;

/// <summary>Undo and redo: turn on history and undo from code.</summary>
public sealed class HistoryBasic : DocExample
{
    public override string Name => "history-basic";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions()
    {
        // <options>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // Keep a history of actions. Ctrl+Z undoes and Ctrl+Y redoes
            History = true,
        };
        // </options>
        options.Columns[3].Editor = "number";
        return options;
    }

    /// <summary>Whether the "Undo" button can be pressed (stands in for a button on the screen in this example).</summary>
    public bool UndoEnabled { get; private set; }

    /// <summary>Whether the "Redo" button can be pressed.</summary>
    public bool RedoEnabled { get; private set; }

    public override void AfterLoad(GridTable table)
    {
        // <state>
        // Update whether the buttons can be pressed
        void UpdateButtons()
        {
            UndoEnabled = table.History.CanUndo;
            RedoEnabled = table.History.CanRedo;
        }

        table.DataChanged += (_, _) => UpdateButtons();     // after editing, adding or deleting rows
        table.History.Changed += (_, _) => UpdateButtons(); // after undo or redo
        // </state>

        // <code>
        var apple = table.GetRows()[0];

        // Set the price to 500
        apple.GetCell("Price")!.SetValue(500m);

        // Delete the second row
        table.DeleteRow(table.GetRows()[1]);
        Log("After changes", table);

        // Undo (the deleted row comes back)
        table.History.Undo();

        // Undo again (the price goes back)
        table.History.Undo();
        Log("After 2 undos", table);

        // Redo (the price becomes 500 again)
        table.History.Redo();
        Log("After redo", table);
        // </code>
    }

    private void Log(string title, GridTable table)
    {
        var apple = (Product)table.GetRows()[0].Data;
        _log.Add($"{title}: Apple price {apple.Price}, rows {table.GetDataCount()}, "
            + $"undo {table.History.UndoSize}, redo {table.History.RedoSize}, "
            + $"buttons Undo={UndoEnabled} Redo={RedoEnabled}");
    }

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>Undo and redo: events on undo.</summary>
public sealed class HistoryEvents : DocExample
{
    public override string Name => "history-events";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns = { new ColumnDefinition("Price", "Price") { Editor = "number" } },
        History = true,
    };

    public override void AfterLoad(GridTable table)
    {
        // <events>
        table.CellEdited += (_, e) => Log($"CellEdited: {e.OldValue} -> {e.NewValue}");
        table.CellValueChanged += (_, e) => Log($"CellValueChanged: {e.OldValue} -> {e.NewValue} ({e.Source})");
        table.History.Changed += (_, _) => Log("History.Changed");
        // </events>

        var cell = table.GetRows()[0].GetCell("Price")!;
        Log("-- Edit to 150");
        table.Edit.BeginEdit(cell);
        table.Edit.Commit("150");
        Log("-- Undo");
        table.History.Undo();
        Log("-- Redo");
        table.History.Redo();
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
