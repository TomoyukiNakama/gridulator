using Gridulator.Rendering;

namespace Gridulator.Input;

/// <summary>Keyboard modifiers.</summary>
[Flags]
public enum KeyModifiers
{
    /// <summary>None.</summary>
    None = 0,

    /// <summary>Shift.</summary>
    Shift = 1,

    /// <summary>Control (or Command on macOS).</summary>
    Control = 2,

    /// <summary>Alt.</summary>
    Alt = 4,
}

/// <summary>Pointer buttons.</summary>
internal enum PointerButton
{
    /// <summary>Primary.</summary>
    Left,

    /// <summary>Secondary.</summary>
    Right,

    /// <summary>Middle.</summary>
    Middle,
}

/// <summary>Keys the grid reacts to (platforms map their key codes to these).</summary>
internal enum GridKey
{
    /// <summary>Any other key.</summary>
    None,

    /// <summary>Up arrow.</summary>
    Up,

    /// <summary>Down arrow.</summary>
    Down,

    /// <summary>Left arrow.</summary>
    Left,

    /// <summary>Right arrow.</summary>
    Right,

    /// <summary>Page up.</summary>
    PageUp,

    /// <summary>Page down.</summary>
    PageDown,

    /// <summary>Home.</summary>
    Home,

    /// <summary>End.</summary>
    End,

    /// <summary>Tab.</summary>
    Tab,

    /// <summary>Enter/Return.</summary>
    Enter,

    /// <summary>Escape.</summary>
    Escape,

    /// <summary>Space.</summary>
    Space,

    /// <summary>F2.</summary>
    F2,

    /// <summary>Delete.</summary>
    Delete,

    /// <summary>Backspace.</summary>
    Backspace,

    /// <summary>A (select all with Ctrl).</summary>
    A,

    /// <summary>C (copy with Ctrl).</summary>
    C,

    /// <summary>V (paste with Ctrl).</summary>
    V,

    /// <summary>Y (redo with Ctrl).</summary>
    Y,

    /// <summary>Z (undo with Ctrl; redo with Ctrl+Shift).</summary>
    Z,

    /// <summary>The context-menu key or Shift+F10: opens the cell or row menu of the focused cell.</summary>
    ContextMenu,
}

/// <summary>Mouse cursor shapes the grid asks for.</summary>
internal enum GridCursor
{
    /// <summary>Arrow.</summary>
    Default,

    /// <summary>Hand (clickable).</summary>
    Hand,

    /// <summary>Horizontal resize.</summary>
    ResizeHorizontal,

    /// <summary>Move.</summary>
    Move,

    /// <summary>Crosshair (the fill handle of a cell range).</summary>
    Crosshair,

    /// <summary>Vertical resize (the edge of a row).</summary>
    ResizeVertical,
}

/// <summary>How an editor was left.</summary>
internal enum EditorExit
{
    /// <summary>Focus moved elsewhere (blur) or Enter.</summary>
    Commit,

    /// <summary>Tab: commit and edit the next editable cell.</summary>
    Next,

    /// <summary>Shift+Tab: commit and edit the previous editable cell.</summary>
    Previous,

    /// <summary>Up arrow: commit and edit the cell above.</summary>
    Up,

    /// <summary>Down arrow: commit and edit the cell below.</summary>
    Down,

    /// <summary>Enter: commit (with range selection, then move down, back to the column where a Tab run started).</summary>
    Enter,

    /// <summary>Shift+Enter: commit (with range selection, then move up).</summary>
    ShiftEnter,
}

/// <summary>Services the platform control provides to the controller.</summary>
internal interface IGridHost
{
    /// <summary>Sets the mouse cursor.</summary>
    void SetCursor(GridCursor cursor);

    /// <summary>Reads text from the system clipboard (null if none).</summary>
    string? GetClipboardText();

    /// <summary>Writes text to the system clipboard.</summary>
    void SetClipboardText(string text);

    /// <summary>Shows an editor for a column's header filter at the given bounds.</summary>
    void ShowHeaderFilterEditor(Column column, GridRect bounds);

    /// <summary>
    /// Asks the open cell editor (if any) to commit its current value via <see cref="GridController.CommitEditor"/>.
    /// Returns false if the edit could not be committed (blocking validation).
    /// </summary>
    bool CommitActiveEditor();

    /// <summary>Moves keyboard focus to the grid control.</summary>
    void FocusGrid();

    /// <summary>
    /// Shows a menu as the platform's native context menu with its top left corner at a point (view coordinates, DIPs).
    /// Each chosen entry calls <see cref="Modules.GridMenuEntry.Invoke"/>; closing calls <see cref="Modules.GridMenu.NotifyClosed"/>.
    /// </summary>
    void ShowMenu(Modules.GridMenu menu, double x, double y);

    /// <summary>
    /// Shows popup content (a string as plain text, or a control of the platform) in a light-dismiss popup with its
    /// top left corner at a point (view coordinates, DIPs). Closing calls <see cref="Modules.GridPopup.NotifyClosed"/>.
    /// </summary>
    void ShowPopup(Modules.GridPopup popup, double x, double y);
}

/// <summary>Arguments for cell click events.</summary>
public sealed class CellClickEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public CellClickEventArgs(Cell cell, KeyModifiers modifiers)
    {
        Cell = cell;
        Modifiers = modifiers;
    }

    /// <summary>The cell.</summary>
    public Cell Cell { get; }

    /// <summary>Modifier keys held.</summary>
    public KeyModifiers Modifiers { get; }
}

/// <summary>
/// Arguments for row mouse events (<see cref="GridTable.RowClick"/>, <see cref="GridTable.RowDoubleClick"/>,
/// <see cref="GridTable.RowContextMenu"/>).
/// </summary>
public sealed class RowClickEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public RowClickEventArgs(Row row, Cell cell, KeyModifiers modifiers)
    {
        Row = row;
        Cell = cell;
        Modifiers = modifiers;
    }

    /// <summary>The row.</summary>
    public Row Row { get; }

    /// <summary>The cell of the row under the pointer.</summary>
    public Cell Cell { get; }

    /// <summary>Modifier keys held.</summary>
    public KeyModifiers Modifiers { get; }
}

/// <summary>Arguments for <see cref="GridTable.FocusedCellChanged"/>.</summary>
public sealed class FocusedCellChangedEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public FocusedCellChangedEventArgs(Cell? oldCell, Cell? newCell)
    {
        OldCell = oldCell;
        NewCell = newCell;
    }

    /// <summary>The cell that had the focus, or null.</summary>
    public Cell? OldCell { get; }

    /// <summary>The cell that has the focus now, or null when no cell has it.</summary>
    public Cell? NewCell { get; }
}

/// <summary>Arguments for header click events.</summary>
public sealed class HeaderClickEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public HeaderClickEventArgs(Column column) => Column = column;

    /// <summary>The column.</summary>
    public Column Column { get; }
}
