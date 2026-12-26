// Ported from Tabulator (MIT) src/js/core/column/Column.js
using Gridulator.Data;

namespace Gridulator;

/// <summary>A column (leaf or group) in a <see cref="GridTable"/>.</summary>
public sealed class Column
{
    private readonly List<Column> _children = new();

    internal Column(GridTable table, ColumnDefinition definition, Column? parent, bool rowHeader = false)
    {
        Table = table;
        IsRowHeader = rowHeader;
        Definition = definition;
        Parent = parent;
        Field = string.IsNullOrEmpty(definition.Field) ? null : definition.Field;
        if (Field is not null) Accessor = new FieldAccessor(Field, table.Options.NestedFieldSeparator);
        Visible = definition.Visible;
        MinWidth = definition.MinWidth;
        MaxWidth = definition.MaxWidth;
        Level = parent is null ? 0 : parent.Level + 1;
    }

    /// <summary>The owning table.</summary>
    public GridTable Table { get; }

    /// <summary>The definition this column was created from.</summary>
    public ColumnDefinition Definition { get; }

    /// <summary>Parent group column, if any.</summary>
    public Column? Parent { get; }

    /// <summary>Child columns (for groups).</summary>
    public IReadOnlyList<Column> Children => _children;

    /// <summary>True for the row header column made from <see cref="TableOptions.RowHeader"/>.</summary>
    public bool IsRowHeader { get; }

    /// <summary>True if this is a column group.</summary>
    public bool IsGroup => _children.Count > 0;

    /// <summary>Nesting level, 0 for top-level columns.</summary>
    public int Level { get; }

    /// <summary>The data field, or null.</summary>
    public string? Field { get; }

    /// <summary>Header title.</summary>
    public string Title => Definition.Title ?? Field ?? string.Empty;

    internal FieldAccessor? Accessor { get; }

    /// <summary>Visibility. For groups: true if any child is visible.</summary>
    public bool Visible
    {
        get => IsGroup ? _children.Any(c => c.Visible) : _visible;
        internal set => _visible = value;
    }

    private bool _visible;

    /// <summary>Width in DIPs. For groups: the sum of visible children.</summary>
    public double Width
    {
        get => IsGroup ? _children.Where(c => c.Visible).Sum(c => c.Width) : _width;
        internal set => _width = value;
    }

    private double _width;

    /// <summary>Minimum width.</summary>
    public double MinWidth { get; internal set; }

    /// <summary>Maximum width, if any.</summary>
    public double? MaxWidth { get; internal set; }

    /// <summary>True once the user (or code) has set the width explicitly; layout keeps it.</summary>
    public bool WidthFixed { get; internal set; }

    /// <summary>Frozen side (computed from the definition and column order).</summary>
    public FrozenSide Frozen { get; internal set; }

    /// <summary>Current sort direction shown in the header.</summary>
    public SortDirection SortDirection { get; internal set; }

    /// <summary>Current header filter value.</summary>
    public object? HeaderFilterValue { get; internal set; }

    /// <summary>Horizontal alignment.</summary>
    public HorizontalAlign HozAlign => Definition.HozAlign;

    /// <summary>True if the user can sort by clicking the header.</summary>
    public bool IsSortable => Definition.HeaderSort && !IsGroup && Field is not null;

    /// <summary>True if the column can be resized.</summary>
    public bool IsResizable => Definition.Resizable && Table.Options.ResizableColumns && !IsGroup;

    internal void AddChild(Column child) => _children.Add(child);

    /// <summary>Reads this column's value from a row's data.</summary>
    internal object? GetFieldValue(object? data) => Accessor?.GetValue(data);

    /// <summary>Writes this column's value to a row's data.</summary>
    internal void SetFieldValue(object data, object? value)
    {
        if (Accessor is null) throw new InvalidOperationException($"Column '{Title}' has no field.");

        // The grid's own write must not come back as a change notification (upstream cell-value-save-before/after).
        using (Table.ReactiveData.Block()) Accessor.SetValue(data, value);
    }

    /// <summary>All leaf columns under this column (itself if a leaf).</summary>
    public IEnumerable<Column> GetLeaves()
    {
        if (!IsGroup)
        {
            yield return this;
            yield break;
        }

        foreach (var c in _children)
        {
            foreach (var l in c.GetLeaves()) yield return l;
        }
    }

    /// <summary>Shows the column.</summary>
    public void Show() => Table.Columns.SetVisibility(this, true);

    /// <summary>Hides the column.</summary>
    public void Hide() => Table.Columns.SetVisibility(this, false);

    /// <summary>Sets the width (marks it fixed).</summary>
    public void SetWidth(double width) => Table.Columns.SetWidth(this, width);

    /// <summary>Cells of this column for the rows currently displayed.</summary>
    public IEnumerable<Cell> GetCells() => Table.RowManager.DisplayRows.OfType<Row>().Select(r => r.GetCell(this));

    /// <inheritdoc />
    public override string ToString() => $"Column({Title})";
}
