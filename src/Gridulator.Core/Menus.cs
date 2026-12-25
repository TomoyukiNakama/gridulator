// Ported from Tabulator (MIT) src/js/modules/Menu/Menu.js (menu item shape) and src/js/modules/Popup/Popup.js.
namespace Gridulator;

/// <summary>What a <see cref="GridComponent"/> refers to.</summary>
public enum GridComponentKind
{
    /// <summary>A cell (column menus <c>contextMenu</c>, <c>clickMenu</c>, <c>dblClickMenu</c>).</summary>
    Cell,

    /// <summary>A data row (<c>rowContextMenu</c>, <c>rowClickMenu</c>, <c>rowDblClickMenu</c>).</summary>
    Row,

    /// <summary>A column header (<c>headerMenu</c>, <c>headerContextMenu</c>, <c>headerClickMenu</c>, <c>headerDblClickMenu</c>).</summary>
    Column,

    /// <summary>A group header row (<c>groupContextMenu</c>, <c>groupClickMenu</c>, <c>groupDblClickMenu</c>).</summary>
    Group,
}

/// <summary>
/// The part of the table a menu or popup was opened for (Tabulator passes a cell, row, column or group component).
/// <see cref="Kind"/> says which; the other properties are filled in when they are known: a cell also gives its row
/// and column, and a row gives the cell under the pointer or the focused cell.
/// </summary>
public sealed class GridComponent
{
    internal GridComponent(GridTable table, GridComponentKind kind, Cell? cell = null, Row? row = null, Column? column = null, GroupRow? group = null)
    {
        Table = table;
        Kind = kind;
        Cell = cell;
        Row = row ?? cell?.Row;
        Column = column ?? cell?.Column;
        Group = group;
    }

    internal static GridComponent ForCell(Cell cell) => new(cell.Table, GridComponentKind.Cell, cell);

    internal static GridComponent ForRow(Row row, Cell? cell) => new(row.Table, GridComponentKind.Row, cell, row, cell?.Column);

    internal static GridComponent ForColumn(Column column) => new(column.Table, GridComponentKind.Column, column: column);

    internal static GridComponent ForGroup(GroupRow group) => new(group.Table, GridComponentKind.Group, group: group);

    /// <summary>The table.</summary>
    public GridTable Table { get; }

    /// <summary>Which part of the table this is.</summary>
    public GridComponentKind Kind { get; }

    /// <summary>The cell: set for <see cref="GridComponentKind.Cell"/>; for a row, the cell that was clicked or focused.</summary>
    public Cell? Cell { get; }

    /// <summary>The data row: set for <see cref="GridComponentKind.Row"/> and <see cref="GridComponentKind.Cell"/>.</summary>
    public Row? Row { get; }

    /// <summary>The column: set for <see cref="GridComponentKind.Column"/> and <see cref="GridComponentKind.Cell"/> (and a row with a cell).</summary>
    public Column? Column { get; }

    /// <summary>The group: set for <see cref="GridComponentKind.Group"/>.</summary>
    public GroupRow? Group { get; }

    /// <summary>The component Tabulator would pass: the <see cref="Gridulator.Cell"/>, <see cref="Gridulator.Row"/>, <see cref="Gridulator.Column"/> or <see cref="GroupRow"/>.</summary>
    public object Component => Kind switch
    {
        GridComponentKind.Cell => Cell!,
        GridComponentKind.Row => Row!,
        GridComponentKind.Column => Column!,
        _ => Group!,
    };

    /// <inheritdoc />
    public override string ToString() => $"{Kind}: {Component}";
}

/// <summary>
/// One entry of a menu (Tabulator menu item object: <c>label</c>, <c>action</c>, <c>disabled</c>, <c>separator</c>,
/// <c>menu</c>). The menu is shown as the platform's native context menu.
/// </summary>
public sealed class GridMenuItem
{
    /// <summary>Creates an empty item; set <see cref="Label"/> and <see cref="Action"/>.</summary>
    public GridMenuItem() { }

    /// <summary>Creates an item with a label and an action.</summary>
    public GridMenuItem(string label, Action<GridComponent>? action)
    {
        Label = label;
        Action = action;
    }

    /// <summary>Creates an item with a label that opens a submenu.</summary>
    public GridMenuItem(string label, IList<GridMenuItem> menu)
    {
        Label = label;
        Menu = menu;
    }

    /// <summary>
    /// The text of the item (<c>label</c>). Shown as plain text: upstream accepts HTML here, Gridulator does not.
    /// Characters the platform treats as access keys (<c>&amp;</c> in WinForms, <c>_</c> in WPF and Avalonia) are shown as typed.
    /// </summary>
    public string? Label { get; set; }

    /// <summary>Builds the text for the component the menu is for (<c>label: function(component)</c>); takes precedence over <see cref="Label"/>.</summary>
    public Func<GridComponent, string?>? LabelFunction { get; set; }

    /// <summary>Runs when the item is chosen (<c>action: function(e, component)</c>). Not run for disabled items or items with a submenu.</summary>
    public Action<GridComponent>? Action { get; set; }

    /// <summary>Shows the item greyed out and ignores it (<c>disabled: true</c>).</summary>
    public bool Disabled { get; set; }

    /// <summary>Decides per component whether the item is disabled (<c>disabled: function(component)</c>); takes precedence over <see cref="Disabled"/>.</summary>
    public Func<GridComponent, bool>? DisabledFunction { get; set; }

    /// <summary>Items of a submenu (<c>menu</c>). An item with a non-empty submenu opens it instead of running <see cref="Action"/>.</summary>
    public IList<GridMenuItem>? Menu { get; set; }

    /// <summary>Makes the item a separator line (<c>separator: true</c>); the other properties are ignored.</summary>
    public bool Separator { get; set; }

    /// <summary>Creates a separator item (<c>{separator: true}</c>).</summary>
    public static GridMenuItem CreateSeparator() => new() { Separator = true };
}

/// <summary>
/// Arguments for <see cref="GridTable.MenuOpened"/>, <see cref="GridTable.MenuClosed"/>,
/// <see cref="GridTable.PopupOpened"/> and <see cref="GridTable.PopupClosed"/>.
/// </summary>
public sealed class GridComponentEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public GridComponentEventArgs(GridComponent component) => Component = component ?? throw new ArgumentNullException(nameof(component));

    /// <summary>The cell, row, column or group the menu or popup is for.</summary>
    public GridComponent Component { get; }
}
