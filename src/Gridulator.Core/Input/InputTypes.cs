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

/// <summary>Arguments for header click events.</summary>
public sealed class HeaderClickEventArgs : EventArgs
{
    /// <summary>Creates the arguments.</summary>
    public HeaderClickEventArgs(Column column) => Column = column;

    /// <summary>The column.</summary>
    public Column Column { get; }
}
