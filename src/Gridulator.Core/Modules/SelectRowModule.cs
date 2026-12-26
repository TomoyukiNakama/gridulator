// Ported from Tabulator (MIT) src/js/modules/SelectRow/SelectRow.js
namespace Gridulator.Modules;

/// <summary>Row selection (Tabulator "selectRow" module).</summary>
public sealed class SelectRowModule : GridModule
{
    private readonly List<Row> _selected = new();
    private Row? _lastClicked;
    private bool _dragSelecting;
    private Row? _dragPrev0;
    private Row? _dragPrev1;

    internal SelectRowModule(GridTable table)
        : base(table)
    {
        Table.RowManager.DataRefreshed += (_, _) => OnDataRefreshed();
        Table.DataLoadingInternal += () =>
        {
            if (_selected.Count == 0) return;
            var removed = _selected.ToList();
            foreach (var r in removed) r.IsSelected = false;
            _selected.Clear();
            Raise(Array.Empty<Row>(), removed);
        };
    }

    /// <inheritdoc />
    public override string Name => "selectRow";

    /// <summary>True when row selection is enabled.</summary>
    public bool IsEnabled => Table.Options.SelectableRows;

    /// <summary>Selected rows in selection order.</summary>
    public IReadOnlyList<Row> SelectedRows => _selected;

    /// <summary>Selected data objects (Tabulator <c>getSelectedData</c>).</summary>
    public IReadOnlyList<object> GetSelectedData() => _selected.Select(r => r.Data).ToList();

    /// <summary>True if the row may be selected (Tabulator <c>checkRowSelectability</c>).</summary>
    public bool IsSelectable(Row row) =>
        row is not null && IsEnabled && (Table.Options.SelectableRowsCheck?.Invoke(row) ?? true);

    /// <summary>Selects a row (Tabulator <c>selectRow</c>).</summary>
    public void Select(Row row) => SelectRows(new[] { row });

    /// <summary>Selects rows.</summary>
    public void SelectRows(IEnumerable<Row> rows)
    {
        if (rows is null) throw new ArgumentNullException(nameof(rows));
        var added = new List<Row>();
        var removed = new List<Row>();
        foreach (var r in rows)
        {
            SelectInternal(r, added, removed, force: false);
        }

        Raise(added, removed);
    }

    /// <summary>Selects all active (filtered) rows.</summary>
    public void SelectAll() => SelectRows(Table.RowManager.ActiveRows.ToList());

    /// <summary>Deselects a row.</summary>
    public void Deselect(Row row) => DeselectRows(new[] { row });

    /// <summary>Deselects rows.</summary>
    public void DeselectRows(IEnumerable<Row> rows)
    {
        if (rows is null) throw new ArgumentNullException(nameof(rows));
        var removed = new List<Row>();
        foreach (var r in rows.ToList())
        {
            if (DeselectInternal(r, removed)) removed.Insert(removed.Count, r);
        }

        Raise(Array.Empty<Row>(), removed);
    }

    /// <summary>Deselects every row.</summary>
    public void DeselectAll() => DeselectRows(_selected.ToList());

    /// <summary>Toggles a row.</summary>
    public void Toggle(Row row)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));
        if (!IsSelectable(row)) return;
        if (row.IsSelected) Deselect(row);
        else Select(row);
    }

    private bool SelectInternal(Row row, List<Row> added, List<Row> removed, bool force)
    {
        if (row is null || row.IsDeleted || row.IsSelected || !IsSelectable(row)) return false;
        if (Table.Options.SelectableRowsMax is { } max && !force && _selected.Count >= max)
        {
            if (!Table.Options.SelectableRowsRollingSelection) return false;
            var first = _selected[0];
            DeselectInternal(first);
            removed.Add(first);
        }

        row.IsSelected = true;
        _selected.Add(row);
        added.Add(row);

        // Upstream childRowSelection: with dataTreeSelectPropagate, the children (and theirs) are selected too.
        if (Table.Options.DataTreeSelectPropagate && Table.DataTree.IsEnabled)
        {
            foreach (var child in TreeChildren(row)) SelectInternal(child, added, removed, force: false);
        }

        return true;
    }

    private bool DeselectInternal(Row row) => DeselectInternal(row, null);

    private bool DeselectInternal(Row row, List<Row>? removed)
    {
        if (row is null || !row.IsSelected) return false;
        row.IsSelected = false;
        _selected.Remove(row);
        if (Table.Options.DataTreeSelectPropagate && Table.DataTree.IsEnabled && removed is not null)
        {
            foreach (var child in TreeChildren(row))
            {
                if (DeselectInternal(child, removed)) removed.Add(child);
            }
        }

        return true;
    }

    // A child row of a data tree stays selected while its top-level row is active.
    private static Row Root(Row row)
    {
        while (row.TreeParent is { } parent) row = parent;
        return row;
    }

    // Upstream getChildren(row, true, true): the children whether the row is expanded or not, filtered like the shown ones.
    private List<Row> TreeChildren(Row row)
    {
        var children = Table.DataTree.GetChildren(row).ToList();
        return Table.Options.DataTreeFilter ? Table.Filter.FilterList(children) : children;
    }

    private void Raise(IReadOnlyList<Row> added, IReadOnlyList<Row> removed)
    {
        if (added.Count == 0 && removed.Count == 0) return;
        Table.RaiseRowSelectionChanged(new RowSelectionChangedEventArgs(_selected.ToList(), added, removed));
        Table.Invalidate(InvalidationKind.Render);
    }

    internal void OnRowDeleted(Row row)
    {
        if (DeselectInternal(row)) Raise(Array.Empty<Row>(), new[] { row });
        if (_lastClicked == row) _lastClicked = null;
    }

    private void OnDataRefreshed()
    {
        if (Table.Options.SelectableRowsPersistence || _selected.Count == 0) return;
        var active = new HashSet<Row>(Table.RowManager.ActiveRows);
        var gone = _selected.Where(r => !active.Contains(Root(r))).ToList();
        if (gone.Count > 0) DeselectRows(gone);
    }

    // ---- pointer interaction (driven by the platform controller) ----

    /// <summary>
    /// Handles a click on a data row (Tabulator row click handlers). Returns true if selection changed.
    /// </summary>
    public void HandleRowClick(Row row, bool shift, bool ctrl)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));
        if (!IsSelectable(row)) return;
        if (Table.Options.SelectableRowsRangeMode == "click")
        {
            HandleComplexRowClick(row, shift, ctrl);
            return;
        }

        if (_dragSelecting) return;
        Toggle(row);
    }

    private void HandleComplexRowClick(Row row, bool shift, bool ctrl)
    {
        var max = Table.Options.SelectableRowsMax;
        if (shift)
        {
            _lastClicked ??= row;
            // Upstream slices getDisplayRows() between the two rows' display indexes. Frozen rows are not display
            // rows there (getDisplayRowIndex returns false, which slice treats as 0), so a range that touches a frozen
            // row runs from the first display row and leaves the frozen row out. Gridulator uses the keyboard order
            // instead: the frozen rows, then the display data rows (group header rows are skipped, as upstream
            // selectRows ignores them).
            var rows = Table.FrozenRows.RowsInNavigationOrder();
            var a = rows.IndexOf(_lastClicked);
            var b = rows.IndexOf(row);
            if (a < 0) a = b;
            var from = Math.Min(a, b);
            var to = Math.Max(a, b);
            var range = b < 0 ? new List<Row> { row } : rows.Skip(from).Take(to - from + 1).ToList();
            if (ctrl)
            {
                foreach (var r in range)
                {
                    if (r == _lastClicked) continue;
                    if (max is { } m && !row.IsSelected)
                    {
                        if (_selected.Count < m) Toggle(r);
                    }
                    else
                    {
                        Toggle(r);
                    }
                }

                _lastClicked = row;
            }
            else
            {
                DeselectAll();
                if (max is { } m && range.Count > m) range = range.Take(m).ToList();
                SelectRows(range);
            }
        }
        else if (ctrl)
        {
            Toggle(row);
            _lastClicked = row;
        }
        else
        {
            DeselectAll();
            Select(row);
            _lastClicked = row;
        }
    }

    /// <summary>Shift+mouse down in "drag" mode starts a drag selection.</summary>
    public void BeginDragSelect(Row row)
    {
        if (row is null || Table.Options.SelectableRowsRangeMode == "click" || !IsSelectable(row)) return;
        _dragSelecting = true;
        _dragPrev0 = _dragPrev1 = null;
        Toggle(row);
    }

    /// <summary>The pointer entered a row during a drag selection.</summary>
    public void DragSelectEnter(Row row)
    {
        if (!_dragSelecting || row is null) return;
        Toggle(row);
        if (_dragPrev1 == row && _dragPrev0 is not null) Toggle(_dragPrev0);
    }

    /// <summary>The pointer left a row during a drag selection.</summary>
    public void DragSelectLeave(Row row)
    {
        if (!_dragSelecting) return;
        _dragPrev1 = _dragPrev0;
        _dragPrev0 = row;
    }

    /// <summary>Ends a drag selection. Returns true if one was active (the click must then be ignored).</summary>
    public bool EndDragSelect()
    {
        var was = _dragSelecting;
        _dragSelecting = false;
        return was;
    }

    /// <summary>Header checkbox state for a rowSelection column: true all, false none, null some.</summary>
    public bool? HeaderCheckState()
    {
        var active = Table.RowManager.ActiveRows;
        if (active.Count == 0 || _selected.Count == 0) return false;
        var count = active.Count(r => r.IsSelected);
        return count == 0 ? false : count == active.Count ? true : null;
    }
}
