// Ported from Tabulator (MIT) src/js/modules/History/History.js
namespace Gridulator.Modules;

/// <summary>Undo/redo (Tabulator "history" module).</summary>
public sealed class HistoryModule : GridModule
{
    private readonly List<HistoryAction> _history = new();
    private int _index = -1;
    private bool _replaying;

    internal HistoryModule(GridTable table)
        : base(table)
    {
        Table.CellValueChangedInternal += e =>
        {
            if (e.Source == CellChangeSource.History) return;
            Record(new HistoryAction(HistoryActionType.CellEdit, e.Cell.Row) { Cell = e.Cell, OldValue = e.OldValue, NewValue = e.NewValue });
        };
        Table.RowAddedInternal += r => Record(new HistoryAction(HistoryActionType.RowAdd, r) { Data = r.Data, Position = Table.RowManager.Rows.IndexOf(r) });
        Table.RowDeletingInternal += r => Record(new HistoryAction(HistoryActionType.RowDelete, r) { Data = r.Data, Position = Table.RowManager.Rows.IndexOf(r) });
        Table.DataLoadingInternal += Clear;
    }

    /// <inheritdoc />
    public override string Name => "history";

    /// <summary>
    /// Raised whenever the history changes: after an action is recorded, after <see cref="Undo"/> and
    /// <see cref="Redo"/>, and after <see cref="Clear"/> removed actions. <see cref="UndoSize"/>,
    /// <see cref="RedoSize"/>, <see cref="CanUndo"/> and <see cref="CanRedo"/> already have their new values.
    /// Upstream raises <c>historyUndo</c> / <c>historyRedo</c> only for undo and redo; Gridulator raises this one
    /// event for every change so that undo/redo buttons can be kept up to date from one place.
    /// </summary>
    public event EventHandler? Changed;

    /// <summary>Number of undoable actions (Tabulator <c>getHistoryUndoSize</c>).</summary>
    public int UndoSize => _index + 1;

    /// <summary>Number of redoable actions (Tabulator <c>getHistoryRedoSize</c>).</summary>
    public int RedoSize => _history.Count - _index - 1;

    /// <summary>True when undo is possible.</summary>
    public bool CanUndo => UndoSize > 0;

    /// <summary>True when redo is possible.</summary>
    public bool CanRedo => RedoSize > 0;

    /// <summary>Clears the history (Tabulator <c>clearHistory</c>).</summary>
    public void Clear()
    {
        if (_history.Count == 0) return;
        _history.Clear();
        _index = -1;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Record(HistoryAction action)
    {
        if (!Table.Options.History || _replaying) return;
        if (_index < _history.Count - 1) _history.RemoveRange(_index + 1, _history.Count - _index - 1);
        _history.Add(action);
        _index = _history.Count - 1;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Undoes the last action (Tabulator <c>undo</c>). Returns false if there is nothing to undo.</summary>
    public bool Undo()
    {
        if (!CanUndo) return false;
        var action = _history[_index];
        // Move the index before replaying (upstream moves it after), so DataChanged handlers raised by the
        // replay already see the new UndoSize / RedoSize.
        _index--;
        Replay(() =>
        {
            switch (action.Type)
            {
                case HistoryActionType.CellEdit:
                    Table.SetCellValue(action.CurrentCell(), action.OldValue, CellChangeSource.History);
                    break;
                case HistoryActionType.RowAdd:
                    Table.DeleteRowInternal(action.Row, recordHistory: false);
                    break;
                case HistoryActionType.RowDelete:
                    var row = Table.AddRowInternal(action.Data!, null, null, recordHistory: false, exactIndex: action.Position);
                    Rebind(action.Row, row);
                    break;
            }
        }, () => _index++);
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>Redoes the next action (Tabulator <c>redo</c>). Returns false if there is nothing to redo.</summary>
    public bool Redo()
    {
        if (!CanRedo) return false;
        _index++;
        var action = _history[_index];
        Replay(() =>
        {
            switch (action.Type)
            {
                case HistoryActionType.CellEdit:
                    Table.SetCellValue(action.CurrentCell(), action.NewValue, CellChangeSource.History);
                    break;
                case HistoryActionType.RowAdd:
                    var row = Table.AddRowInternal(action.Data!, null, null, recordHistory: false, exactIndex: action.Position);
                    Rebind(action.Row, row);
                    break;
                case HistoryActionType.RowDelete:
                    Table.DeleteRowInternal(action.Row, recordHistory: false);
                    break;
            }
        }, () => _index--);
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void Replay(Action a, Action restoreIndex)
    {
        _replaying = true;
        try
        {
            a();
        }
        catch
        {
            restoreIndex();
            throw;
        }
        finally
        {
            _replaying = false;
        }
    }

    // A deleted row is re-created as a new Row object; point every history entry at the new one.
    private void Rebind(Row oldRow, Row newRow)
    {
        foreach (var h in _history)
        {
            if (h.Row == oldRow) h.Row = newRow;
        }
    }

    private enum HistoryActionType
    {
        CellEdit,
        RowAdd,
        RowDelete,
    }

    private sealed class HistoryAction
    {
        public HistoryAction(HistoryActionType type, Row row)
        {
            Type = type;
            Row = row;
        }

        public HistoryActionType Type { get; }

        public Row Row { get; set; }

        public Cell? Cell { get; init; }

        public object? OldValue { get; init; }

        public object? NewValue { get; init; }

        public object? Data { get; init; }

        public int Position { get; init; }

        public Cell CurrentCell() => Row.GetCell(Cell!.Column);
    }
}
