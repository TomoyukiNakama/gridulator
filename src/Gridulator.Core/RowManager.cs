// Ported from Tabulator (MIT) src/js/core/RowManager.js (data/display pipelines, refreshActiveData).
namespace Gridulator;

/// <summary>A data pipeline stage: filters/reorders data rows (e.g. filter = 10, sort = 20).</summary>
internal delegate List<Row>? DataPipelineHandler(List<Row> rows);

/// <summary>A display pipeline stage: turns rows into display rows (e.g. group = 20, page = 50).</summary>
internal delegate List<DisplayRow>? DisplayPipelineHandler(List<DisplayRow> rows);

/// <summary>Where a pipeline refresh starts (Tabulator <c>refreshActiveData</c> stages).</summary>
internal enum PipelineStage
{
    /// <summary>Rerun everything.</summary>
    All,

    /// <summary>Rerun the data pipeline (and everything after it).</summary>
    DataPipeline,

    /// <summary>Rerun the display pipeline from its start.</summary>
    Display,

    /// <summary>Rerun the display pipeline from a given handler.</summary>
    DisplayPipeline,

    /// <summary>Only regenerate row positions.</summary>
    End,
}

/// <summary>Holds the table's rows and runs the data and display pipelines.</summary>
internal sealed class RowManager
{
    private readonly GridTable _table;
    private readonly List<(DataPipelineHandler Handler, int Priority)> _dataPipeline = new();
    private readonly List<(DisplayPipelineHandler Handler, int Priority)> _displayPipeline = new();
    private readonly List<List<Row>> _activeRowsPipeline = new();
    private readonly List<List<DisplayRow>> _displayRows = new();
    private List<Row> _activeRows = new();
    private int _redrawBlock;
    private (PipelineStage Stage, int Index)? _pendingRefresh;

    internal RowManager(GridTable table) => _table = table;

    /// <summary>All data rows, in load order.</summary>
    public List<Row> Rows { get; } = new();

    /// <summary>Rows after the data pipeline (filtered and sorted).</summary>
    public IReadOnlyList<Row> ActiveRows => _activeRows;

    /// <summary>Rows after the display pipeline (with groups, calcs, paging applied).</summary>
    public IReadOnlyList<DisplayRow> DisplayRows => _displayRows.Count > 0 ? _displayRows[_displayRows.Count - 1] : Array.Empty<DisplayRow>();

    /// <summary>Display rows as of a given display pipeline stage (Tabulator <c>getDisplayRows(index)</c>).</summary>
    public IReadOnlyList<DisplayRow> GetDisplayRows(int index) =>
        index >= 0 && index < _displayRows.Count ? _displayRows[index] : DisplayRows;

    /// <summary>
    /// Display rows before the display handlers with <paramref name="priority"/> or higher ran (Tabulator
    /// <c>getDisplayRows(displayRows.length - 2)</c> skips the page stage this way).
    /// </summary>
    internal IReadOnlyList<DisplayRow> DisplayRowsBefore(int priority)
    {
        var index = _displayPipeline.FindLastIndex(h => h.Priority < priority);
        return index < 0 ? _activeRows : GetDisplayRows(index);
    }

    /// <summary>Raised after the pipelines ran.</summary>
    public event EventHandler? DataRefreshed;

    /// <summary>Registers a data pipeline handler; lower priority runs first.</summary>
    public void RegisterDataPipelineHandler(DataPipelineHandler handler, int priority)
    {
        _dataPipeline.Add((handler, priority));
        StableSortByPriority(_dataPipeline, x => x.Priority);
    }

    /// <summary>Registers a display pipeline handler; lower priority runs first.</summary>
    public void RegisterDisplayPipelineHandler(DisplayPipelineHandler handler, int priority)
    {
        _displayPipeline.Add((handler, priority));
        StableSortByPriority(_displayPipeline, x => x.Priority);
    }

    /// <summary>Suspends pipeline refreshes until <see cref="RestoreRedraw"/>; the earliest requested stage runs then.</summary>
    public void BlockRedraw() => _redrawBlock++;

    /// <summary>Resumes refreshes, running any that were requested while blocked.</summary>
    public void RestoreRedraw()
    {
        if (_redrawBlock == 0) return;
        _redrawBlock--;
        if (_redrawBlock == 0 && _pendingRefresh is { } p)
        {
            _pendingRefresh = null;
            Run(p.Stage, p.Index);
        }
    }

    /// <summary>Reruns the pipelines from a stage.</summary>
    public void RefreshActiveData(PipelineStage stage = PipelineStage.All) => Request(stage, 0);

    /// <summary>Reruns the pipelines from a data handler.</summary>
    public void RefreshActiveData(DataPipelineHandler handler, bool skipStage = false)
    {
        var index = _dataPipeline.FindIndex(x => x.Handler == handler);
        if (index < 0) throw new ArgumentException("Handler is not registered.", nameof(handler));
        if (skipStage)
        {
            if (index == _dataPipeline.Count - 1)
            {
                Request(PipelineStage.Display, 0);
                return;
            }

            index++;
        }

        Request(PipelineStage.DataPipeline, index);
    }

    /// <summary>Reruns the pipelines from a display handler.</summary>
    public void RefreshActiveData(DisplayPipelineHandler handler, bool skipStage = false)
    {
        var index = _displayPipeline.FindIndex(x => x.Handler == handler);
        if (index < 0) throw new ArgumentException("Handler is not registered.", nameof(handler));
        if (skipStage)
        {
            if (index == _displayPipeline.Count - 1)
            {
                Request(PipelineStage.End, 0);
                return;
            }

            index++;
        }

        Request(PipelineStage.DisplayPipeline, index);
    }

    private static readonly PipelineStage[] CascadeOrder =
    {
        PipelineStage.All, PipelineStage.DataPipeline, PipelineStage.Display, PipelineStage.DisplayPipeline, PipelineStage.End,
    };

    private void Request(PipelineStage stage, int index)
    {
        if (_redrawBlock > 0)
        {
            if (_pendingRefresh is not { } p
                || (p.Stage == stage && index < p.Index)
                || Array.IndexOf(CascadeOrder, stage) < Array.IndexOf(CascadeOrder, p.Stage))
            {
                _pendingRefresh = (stage, index);
            }

            return;
        }

        Run(stage, index);
    }

    private void Run(PipelineStage stage, int index)
    {
        RefreshPipelines(stage, index);
        DataRefreshed?.Invoke(this, EventArgs.Empty);
        _table.Invalidate(InvalidationKind.Rows);
    }

    private void RefreshPipelines(PipelineStage stage, int index)
    {
        if (stage == PipelineStage.All || _activeRowsPipeline.Count == 0)
        {
            SetPipelineSlot(0, new List<Row>(Rows));
        }

        if (stage <= PipelineStage.DataPipeline)
        {
            if (stage == PipelineStage.All) index = 0;
            for (var i = index; i < _dataPipeline.Count; i++)
            {
                var input = new List<Row>(_activeRowsPipeline[i]);
                var result = _dataPipeline[i].Handler(input);
                SetPipelineSlot(i + 1, result ?? new List<Row>(_activeRowsPipeline[i]));
            }

            _activeRows = new List<Row>(_activeRowsPipeline[_dataPipeline.Count]);
        }

        if (stage <= PipelineStage.Display)
        {
            index = 0;
            _displayRows.Clear();
            _displayRows.Add(new List<DisplayRow>(_activeRows));
        }

        if (stage <= PipelineStage.DisplayPipeline)
        {
            for (var i = index; i < _displayPipeline.Count; i++)
            {
                var input = i > 0 ? new List<DisplayRow>(GetDisplayRows(i - 1)) : new List<DisplayRow>(_activeRows);
                var result = _displayPipeline[i].Handler(input);
                var output = result ?? new List<DisplayRow>(i > 0 ? GetDisplayRows(i - 1) : _activeRows);
                while (_displayRows.Count <= i) _displayRows.Add(new List<DisplayRow>());
                _displayRows[i] = output;
            }

            // Drop stale stages beyond the pipeline (e.g. after handlers produced fewer stages).
            var keep = Math.Max(1, _displayPipeline.Count);
            if (_displayRows.Count > keep) _displayRows.RemoveRange(keep, _displayRows.Count - keep);
        }

        RegenerateRowPositions();
    }

    private void SetPipelineSlot(int i, List<Row> rows)
    {
        while (_activeRowsPipeline.Count <= i) _activeRowsPipeline.Add(new List<Row>());
        _activeRowsPipeline[i] = rows;
    }

    private void RegenerateRowPositions()
    {
        foreach (var r in Rows) r.Position = 0;
        var position = 1;
        foreach (var dr in DisplayRows)
        {
            if (dr is Row row) row.Position = position++;
        }
    }

    internal void ResetPipelineCache() => _activeRowsPipeline.Clear();

    /// <summary>
    /// Moves a data row next to another (Tabulator <c>moveRowActual</c>): in the rows and in every data pipeline stage,
    /// then reruns the display pipeline. Sorting and filtering do not rerun.
    /// </summary>
    internal void MoveRow(Row from, Row to, bool after)
    {
        if (from == to) return;
        MoveRowInList(Rows, from, to, after);
        foreach (var slot in _activeRowsPipeline) MoveRowInList(slot, from, to, after);
        MoveRowInList(_activeRows, from, to, after);
        Request(PipelineStage.Display, 0);
    }

    /// <summary>
    /// Moves a data row to a position among the active (filtered and sorted) rows: undo and redo of a row move
    /// (upstream getRowFromPosition and moveRowActual: positions count the rows as shown, not in data order).
    /// </summary>
    internal void MoveRowToIndex(Row row, int index)
    {
        var others = _activeRows.Where(r => r != row).ToList();
        if (others.Count == 0 || !_activeRows.Contains(row)) return;
        if (index < others.Count) MoveRow(row, others[Math.Max(0, index)], after: false);
        else MoveRow(row, others[others.Count - 1], after: true);
    }

    // Upstream moveRowInArray: a row whose target is not in the list goes back where it was.
    private static void MoveRowInList(List<Row> rows, Row from, Row to, bool after)
    {
        var fromIndex = rows.IndexOf(from);
        if (fromIndex < 0) return;
        rows.RemoveAt(fromIndex);
        var toIndex = rows.IndexOf(to);
        if (toIndex < 0) rows.Insert(fromIndex, from);
        else rows.Insert(after ? toIndex + 1 : toIndex, from);
    }

    private static void StableSortByPriority<T>(List<T> list, Func<T, int> key)
    {
        var sorted = list.Select((x, i) => (x, i)).OrderBy(t => key(t.x)).ThenBy(t => t.i).Select(t => t.x).ToList();
        list.Clear();
        list.AddRange(sorted);
    }
}
