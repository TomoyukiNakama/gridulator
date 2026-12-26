// Ported from Tabulator (MIT) src/js/modules/History/History.js
namespace Gridulator.Modules;

/// <summary>Undo/redo (Tabulator "history" module).</summary>
public sealed class HistoryModule : GridModule
{
    private readonly List<HistoryAction> _history = new();
    private int _index = -1;
    private bool _replaying;
    private List<HistoryAction>? _group;
    private int _groupDepth;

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

    /// <summary>
    /// Collects the cell edits made until the returned object is disposed into one action, undone and redone in one step
    /// (upstream SelectRange's "rangeEdit" action). Groups can nest; the outermost one records the action.
    /// </summary>
    internal IDisposable Group()
    {
        if (_groupDepth++ == 0) _group = new List<HistoryAction>();
        return new GroupScope(this);
    }

    /// <summary>Runs <paramref name="action"/> and returns the cell edits it made, without recording them.</summary>
    internal object? CaptureEdits(Action action)
    {
        var saved = _group;
        var depth = _groupDepth;
        _group = new List<HistoryAction>();
        _groupDepth = 1;
        try
        {
            action();
            return _group.Count > 0 ? _group : null;
        }
        finally
        {
            _group = saved;
            _groupDepth = depth;
        }
    }

    /// <summary>
    /// Records a row move (upstream "rowMove"): the row's index in all rows before and after, with the cell edits that
    /// changed its group values (from <see cref="CaptureEdits"/>), undone and redone in one step.
    /// </summary>
    internal void RecordRowMove(Row row, int from, int to, object? edits) =>
        Record(new HistoryAction(HistoryActionType.RowMove, row) { Position = from, ToPosition = to, Edits = (List<HistoryAction>?)edits });

    private void EndGroup()
    {
        if (--_groupDepth > 0) return;
        var edits = _group!;
        _group = null;
        if (edits.Count == 0) return;
        if (edits.Count == 1)
        {
            Record(edits[0]);
            return;
        }

        Record(new HistoryAction(HistoryActionType.RangeEdit, edits[0].Row) { Edits = edits });
    }

    private sealed class GroupScope : IDisposable
    {
        private HistoryModule? _owner;

        public GroupScope(HistoryModule owner) => _owner = owner;

        public void Dispose()
        {
            _owner?.EndGroup();
            _owner = null;
        }
    }

    private void Record(HistoryAction action)
    {
        if (!Table.Options.History || _replaying) return;
        if (_group is not null && action.Type == HistoryActionType.CellEdit)
        {
            _group.Add(action);
            return;
        }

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
                case HistoryActionType.RangeEdit:
                    ReplayEdits(action, undo: true);
                    break;
                case HistoryActionType.RowAdd:
                    Table.DeleteRowInternal(action.Row, recordHistory: false);
                    break;
                case HistoryActionType.RowDelete:
                    var row = Table.AddRowInternal(action.Data!, null, null, recordHistory: false, exactIndex: action.Position);
                    Rebind(action.Row, row);
                    break;
                case HistoryActionType.RowMove:
                    Table.RowManager.MoveRowToIndex(action.Row, action.Position);
                    if (action.Edits is not null) ReplayEdits(action, undo: true);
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
                case HistoryActionType.RangeEdit:
                    ReplayEdits(action, undo: false);
                    break;
                case HistoryActionType.RowAdd:
                    var row = Table.AddRowInternal(action.Data!, null, null, recordHistory: false, exactIndex: action.Position);
                    Rebind(action.Row, row);
                    break;
                case HistoryActionType.RowDelete:
                    Table.DeleteRowInternal(action.Row, recordHistory: false);
                    break;
                case HistoryActionType.RowMove:
                    if (action.Edits is not null) ReplayEdits(action, undo: false);
                    Table.RowManager.MoveRowToIndex(action.Row, action.ToPosition);
                    break;
            }
        }, () => _index--);
        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    // Upstream rangeEdit undo/redo: setValueProcessData on every cell. Undo goes backwards so a cell written twice ends
    // with its first old value.
    private void ReplayEdits(HistoryAction action, bool undo)
    {
        var edits = action.Edits!;
        Table.BlockRedraw();
        try
        {
            for (var i = 0; i < edits.Count; i++)
            {
                var e = edits[undo ? edits.Count - 1 - i : i];
                Table.SetCellValue(e.CurrentCell(), undo ? e.OldValue : e.NewValue, CellChangeSource.History);
            }
        }
        finally
        {
            Table.RestoreRedraw();
        }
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
            if (h.Edits is null) continue;
            foreach (var e in h.Edits)
            {
                if (e.Row == oldRow) e.Row = newRow;
            }
        }
    }

    private enum HistoryActionType
    {
        CellEdit,
        RowAdd,
        RowDelete,
        RangeEdit,
        RowMove,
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

        public int ToPosition { get; init; }

        public List<HistoryAction>? Edits { get; init; }

        public Cell CurrentCell() => Row.GetCell(Cell!.Column);
    }
}
