// Ported from Tabulator (MIT) src/js/modules/ResponsiveLayout/ResponsiveLayout.js
namespace Gridulator.Modules;

/// <summary>
/// Hides columns that do not fit the table width (Tabulator "responsiveLayout" module). <see cref="Layout.ColumnLayout"/>
/// calls <see cref="Update"/> after it sized the columns; with <see cref="ResponsiveLayoutMode.Collapse"/> the view makes
/// rows taller and the painter lists the hidden columns' values under the cells.
/// </summary>
internal sealed class ResponsiveLayoutModule : GridModule
{
    /// <summary>The formatter of the column whose cells open and close a row's list.</summary>
    public const string CollapseFormatter = "responsiveCollapse";

    // Columns this module hid, in the order they were hidden (upstream walks its sorted list with an index).
    private readonly List<Column> _hidden = new();

    // Rows opened or closed by the user (the others follow ResponsiveLayoutCollapseStartOpen).
    private readonly Dictionary<Row, bool> _open = new();
    private bool _toggling;

    internal ResponsiveLayoutModule(GridTable table)
        : base(table)
    {
        // Upstream updateColumnVisibility: a column the user shows or hides is no longer the module's to show again.
        Table.ColumnVisibilityChanged += (_, e) =>
        {
            if (_toggling) return;
            foreach (var leaf in e.Column.GetLeaves()) _hidden.Remove(leaf);
        };
        Table.DataLoadingInternal += () => _open.Clear();
    }

    /// <inheritdoc />
    public override string Name => "responsiveLayout";

    /// <summary>The mode (<see cref="TableOptions.ResponsiveLayout"/>).</summary>
    public ResponsiveLayoutMode Mode => Table.Options.ResponsiveLayout;

    /// <summary>The columns hidden because they did not fit, most recently hidden last.</summary>
    public IReadOnlyList<Column> HiddenColumns => _hidden;

    /// <summary>
    /// The hidden columns listed under a row in collapse mode: those with a title and a field (upstream
    /// generateCollapsedRowData), in the order the columns are in the table.
    /// </summary>
    public IReadOnlyList<Column> CollapsedColumns =>
        Mode != ResponsiveLayoutMode.Collapse || _hidden.Count == 0
            ? Array.Empty<Column>()
            : Table.Columns.Leaves.Where(c => _hidden.Contains(c) && !string.IsNullOrEmpty(c.Definition.Title) && c.Field is not null).ToList();

    /// <summary>The list of a row is shown (collapse mode).</summary>
    public bool IsOpen(Row row) => _open.TryGetValue(row, out var open) ? open : Table.Options.ResponsiveLayoutCollapseStartOpen;

    /// <summary>Opens or closes the list under a row (the <c>responsiveCollapse</c> toggle).</summary>
    public void Toggle(Row row)
    {
        _open[row] = !IsOpen(row);
        Table.Invalidate(InvalidationKind.Rows);
    }

    /// <summary>
    /// Hides columns while they are wider than <paramref name="available"/>, and shows hidden ones again while there is
    /// room for them (upstream update). <paramref name="totalWidth"/> gives the width the visible columns need.
    /// Returns true when a column was shown or hidden.
    /// </summary>
    public bool Update(double available, Func<double> totalWidth)
    {
        var changed = false;
        _hidden.RemoveAll(c => !Table.Columns.Leaves.Contains(c));
        if (Mode == ResponsiveLayoutMode.None)
        {
            // The option was turned off: show what the module hid.
            while (_hidden.Count > 0) changed |= Show(_hidden[_hidden.Count - 1]);
            return changed;
        }

        _hidden.RemoveAll(c => c.Visible || !Table.Columns.Leaves.Contains(c));
        var order = Order();
        for (var guard = 0; guard < 1000; guard++)
        {
            var diff = available - totalWidth();
            if (diff < 0)
            {
                // Table too wide: hide the next column in the order.
                var next = order.FirstOrDefault(c => c.Visible);
                if (next is null) break;
                Hide(next);
                changed = true;
            }
            else
            {
                // Spare room: show the column hidden last when it fits.
                if (_hidden.Count == 0 || diff <= 0) break;
                var last = _hidden[_hidden.Count - 1];
                if (diff < last.Width) break;
                Show(last);
                changed = true;
            }
        }

        return UpdateCollapseColumn() | changed;
    }

    // Upstream initializeResponsivity: columns with a responsive order (not 0) that the user left visible, sorted by order
    // (highest first) and then from the last column to the first.
    private List<Column> Order()
    {
        var leaves = Table.Columns.Leaves;
        return leaves
            .Select((c, i) => (Column: c, Index: i))
            .Where(x => x.Column.Definition.Responsive > 0 && (x.Column.Visible || _hidden.Contains(x.Column))
                && x.Column.Definition.Formatter != CollapseFormatter && !x.Column.IsRowHeader)
            .OrderByDescending(x => x.Column.Definition.Responsive)
            .ThenByDescending(x => x.Index)
            .Select(x => x.Column)
            .ToList();
    }

    private void Hide(Column column)
    {
        _hidden.Add(column);
        SetVisibility(column, false);
    }

    private bool Show(Column column)
    {
        _hidden.Remove(column);
        SetVisibility(column, true);
        return true;
    }

    // Upstream: the column with the responsiveCollapse formatter is shown only while columns are hidden.
    private bool UpdateCollapseColumn()
    {
        var toggle = Table.Columns.Leaves.FirstOrDefault(c => c.Definition.Formatter == CollapseFormatter);
        if (toggle is null) return false;
        var visible = _hidden.Count > 0;
        if (toggle.Visible == visible) return false;
        SetVisibility(toggle, visible);
        return true;
    }

    // The view is laying out the columns when this runs: it is not notified, and picks the change up from Changed.
    private void SetVisibility(Column column, bool visible)
    {
        _toggling = true;
        try
        {
            Table.WithoutInvalidation(() => Table.Columns.SetVisibility(column, visible));
            Changed = true;
        }
        finally
        {
            _toggling = false;
        }
    }

    /// <summary>A column was shown or hidden since the view last reset this (the view then measures the rows again).</summary>
    public bool Changed { get; set; }
}
