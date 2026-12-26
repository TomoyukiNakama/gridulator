// Ported from Tabulator (MIT) src/js/core/row/Row.js and modules/GroupRows/Group.js
namespace Gridulator;

/// <summary>An item in the display row list: a data row, group header or calc row.</summary>
public abstract class DisplayRow
{
    /// <summary>The kind of row.</summary>
    public abstract DisplayRowKind Kind { get; }

    private double? _height;

    /// <summary>
    /// Explicit height in DIPs, or null for the table default (Tabulator <c>row.setHeight</c>). Setting it on a data row
    /// or a group row redraws the table.
    /// </summary>
    public double? Height
    {
        get => _height;
        set
        {
            if (_height == value) return;
            _height = value;
            OnHeightChanged();
        }
    }

    private protected virtual void OnHeightChanged()
    {
    }

    /// <summary>
    /// The height the content needs (wrapped text, images) when it is taller than the table default and
    /// <see cref="TableOptions.RowHeight"/> is not set; computed by the view (upstream Row.normalizeHeight).
    /// </summary>
    internal double? AutoHeight { get; set; }
}

/// <summary>A data row.</summary>
public sealed class Row : DisplayRow
{
    private Dictionary<Column, Cell>? _cells;

    internal Row(GridTable table, object data)
    {
        Table = table;
        Data = data;
    }

    /// <inheritdoc />
    public override DisplayRowKind Kind => DisplayRowKind.Data;

    /// <summary>The owning table.</summary>
    public GridTable Table { get; }

    private protected override void OnHeightChanged() => Table.Invalidate(InvalidationKind.Rows);

    /// <summary>The row's data object (dictionary or plain object).</summary>
    public object Data { get; internal set; }

    /// <summary>1-based position among the displayed data rows, 0 if not displayed.</summary>
    public int Position { get; internal set; }

    /// <summary>True if selected.</summary>
    public bool IsSelected { get; internal set; }

    /// <summary>The innermost group containing the row, if grouping is on.</summary>
    public GroupRow? Group { get; internal set; }

    /// <summary>True once deleted from the table.</summary>
    public bool IsDeleted { get; internal set; }

    /// <summary>The value of the table's index field.</summary>
    public object? Index => Table.IndexAccessor.GetValue(Data);

    /// <summary>Depth in the data tree (0 for top-level rows).</summary>
    public int TreeLevel { get; internal set; }

    /// <summary>Parent row in the data tree, or null for top-level rows.</summary>
    public Row? TreeParent { get; internal set; }

    /// <summary>True if the row's children are shown (data tree).</summary>
    public bool IsTreeExpanded { get; internal set; }

    /// <summary>True if the row has a child field (data tree), even an empty one.</summary>
    public bool HasTreeChildren => Table.DataTree.HasChildren(this);

    /// <summary>Child rows (data tree), unfiltered and unsorted.</summary>
    public IReadOnlyList<Row> TreeChildren => Table.DataTree.GetChildren(this);

    /// <summary>Expands the row's children (Tabulator <c>treeExpand</c>).</summary>
    public void TreeExpand() => Table.DataTree.Expand(this);

    /// <summary>Collapses the row's children (Tabulator <c>treeCollapse</c>).</summary>
    public void TreeCollapse() => Table.DataTree.Collapse(this);

    /// <summary>Toggles the row's children (Tabulator <c>treeToggle</c>).</summary>
    public void TreeToggle() => Table.DataTree.Toggle(this);

    internal List<Row>? TreeChildRows { get; set; }

    internal object? TreeChildSource { get; set; }

    internal bool TreeInitialized { get; set; }

    /// <summary>Gets (creating if needed) the cell for a column.</summary>
    public Cell GetCell(Column column)
    {
        if (column is null) throw new ArgumentNullException(nameof(column));
        _cells ??= new Dictionary<Column, Cell>();
        if (!_cells.TryGetValue(column, out var cell))
        {
            cell = new Cell(this, column);
            _cells[column] = cell;
        }

        return cell;
    }

    /// <summary>Gets the cell for a field, or null if there is no such column.</summary>
    public Cell? GetCell(string field)
    {
        var c = Table.Columns.FindColumn(field);
        return c is null ? null : GetCell(c);
    }

    /// <summary>Existing cells (only those that have been created).</summary>
    internal IEnumerable<Cell> ExistingCells => _cells?.Values ?? Enumerable.Empty<Cell>();

    internal void ForgetCell(Column column) => _cells?.Remove(column);

    /// <summary>Reads a field value from the row data.</summary>
    public object? GetValue(string field)
    {
        var c = Table.Columns.FindColumn(field);
        if (c is not null) return c.GetFieldValue(Data);
        return new Data.FieldAccessor(field, Table.Options.NestedFieldSeparator).GetValue(Data);
    }

    /// <summary>Updates fields of the row (Tabulator <c>row.update</c>).</summary>
    public void Update(IDictionary<string, object?> changes) => Table.UpdateRow(this, changes);

    /// <summary>Deletes the row.</summary>
    public void Delete() => Table.DeleteRow(this);

    /// <summary>Moves the row above or below another row (Tabulator <c>row.move</c>). See <see cref="GridTable.MoveRow"/>.</summary>
    /// <param name="to">The row to move it next to.</param>
    /// <param name="before">True to put it above <paramref name="to"/>, false (the default) below.</param>
    public void Move(Row to, bool before = false) => Table.MoveRow(this, to, before);

    /// <summary>Selects the row.</summary>
    public void Select() => Table.Selection.Select(this);

    /// <summary>Deselects the row.</summary>
    public void Deselect() => Table.Selection.Deselect(this);

    /// <summary>Toggles selection.</summary>
    public void ToggleSelect() => Table.Selection.Toggle(this);

    /// <summary>
    /// True if the row is frozen at the top of the table (Tabulator <c>row.isFrozen()</c>). See <see cref="Freeze"/>.
    /// </summary>
    public bool IsFrozen => Table.FrozenRows.IsRowFrozen(this);

    /// <summary>
    /// Freezes the row at the top of the table, below the column headers (Tabulator <c>row.freeze()</c>). Frozen rows do
    /// not scroll vertically and are drawn in the order they were frozen. Does nothing if the row is already frozen.
    /// </summary>
    public void Freeze() => Table.FrozenRows.Freeze(this);

    /// <summary>Returns a frozen row to the scrolling rows (Tabulator <c>row.unfreeze()</c>). Does nothing if it is not frozen.</summary>
    public void Unfreeze() => Table.FrozenRows.Unfreeze(this);

    /// <summary>Data as seen from outside, with accessors applied (Tabulator <c>row.getData()</c>).</summary>
    public object GetData() => Data;

    /// <inheritdoc />
    public override string ToString() => $"Row({Index})";
}

/// <summary>A group header row.</summary>
public sealed class GroupRow : DisplayRow
{
    internal GroupRow(GridTable table, GroupRow? parent, object? key, int level, string? field)
    {
        Table = table;
        Parent = parent;
        Key = key;
        Level = level;
        Field = field;
    }

    /// <inheritdoc />
    public override DisplayRowKind Kind => DisplayRowKind.Group;

    /// <summary>The owning table.</summary>
    public GridTable Table { get; }

    private protected override void OnHeightChanged() => Table.Invalidate(InvalidationKind.Rows);

    /// <summary>The parent group, if nested.</summary>
    public GroupRow? Parent { get; }

    /// <summary>The group's key value.</summary>
    public object? Key { get; }

    /// <summary>Nesting level, 0 = outermost.</summary>
    public int Level { get; }

    /// <summary>The grouped field, if grouping by field.</summary>
    public string? Field { get; }

    /// <summary>Header text (computed by the GroupRows module).</summary>
    public string HeaderText { get; internal set; } = string.Empty;

    /// <summary>True if expanded.</summary>
    public bool IsVisible { get; internal set; } = true;

    /// <summary>Sub-groups.</summary>
    public IReadOnlyList<GroupRow> SubGroups => SubGroupList;

    internal List<GroupRow> SubGroupList { get; } = new();

    /// <summary>Direct rows (empty when the group has sub-groups).</summary>
    public IReadOnlyList<Row> Rows => RowList;

    internal List<Row> RowList { get; } = new();

    /// <summary>All data rows in this group and its sub-groups.</summary>
    public IEnumerable<Row> AllRows => SubGroups.Count > 0 ? SubGroups.SelectMany(g => g.AllRows) : Rows;

    /// <summary>Calculation row shown above the group's rows, if any.</summary>
    public CalcRow? TopCalc { get; internal set; }

    /// <summary>Calculation row shown below the group's rows, if any.</summary>
    public CalcRow? BottomCalc { get; internal set; }

    /// <summary>Expands the group.</summary>
    public void Show() => Table.Groups.SetGroupVisible(this, true);

    /// <summary>Collapses the group.</summary>
    public void Hide() => Table.Groups.SetGroupVisible(this, false);

    /// <summary>Toggles the group.</summary>
    public void Toggle() => Table.Groups.SetGroupVisible(this, !IsVisible);

    /// <inheritdoc />
    public override string ToString() => $"Group({Key})";
}

/// <summary>A row of column calculation results.</summary>
public sealed class CalcRow : DisplayRow
{
    private Row? _dataRow;

    internal CalcRow(GridTable table, bool isTop, GroupRow? group)
    {
        Table = table;
        IsTop = isTop;
        Group = group;
    }

    internal GridTable Table { get; }

    /// <inheritdoc />
    public override DisplayRowKind Kind => DisplayRowKind.Calc;

    /// <summary>True for a top calc row.</summary>
    public bool IsTop { get; }

    /// <summary>The group, or null for table-level calcs.</summary>
    public GroupRow? Group { get; }

    /// <summary>Calculated values by column.</summary>
    public IReadOnlyDictionary<Column, object?> Values => ValueMap;

    internal Dictionary<Column, object?> ValueMap { get; } = new();

    /// <summary>Gets the value for a column (null if not calculated).</summary>
    public object? GetValue(Column column) => Values.TryGetValue(column, out var v) ? v : null;

    /// <summary>
    /// Upstream ColumnCalcs.generateRow builds a Row of type "calc" whose data holds the calc values by field
    /// (generateRowData) and gives it a cell per column. Here a stand-in <see cref="Row"/> (not in the table) carries that
    /// data, so calc formatters get an ordinary <see cref="Cell"/> whose <see cref="Cell.Value"/> is the calc value.
    /// </summary>
    internal Row DataRow => _dataRow ??= new Row(Table, new Dictionary<string, object?>(StringComparer.Ordinal));

    /// <summary>The cell of a column in this calc row (see <see cref="Cell.CalcRow"/>).</summary>
    internal Cell GetCell(Column column)
    {
        var cell = DataRow.GetCell(column);
        cell.CalcRow = this;
        return cell;
    }
}
