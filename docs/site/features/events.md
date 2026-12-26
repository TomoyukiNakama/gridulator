# Click and other events

## What you can do

- Get events for clicks, double-clicks and right-clicks on cells, headers and group headers, and for the mouse moving over them.
- Get events for row clicks, and for the mouse moving onto and off a row. Show your own context menu for a row (the table can also show menus for you: [Menus and popups](menus.md)).
- Find the cell, row or column at a point, such as the mouse position.
- Know when the focused cell changes, and move the focus from code.
- Know when a cell with the link format (`link`) is clicked. The app decides whether to open the URL.
- Get events for sorting, filtering, editing, adding and deleting rows and columns, and more.

Events are in two places.

- **Table (`GridTable`) events**: The same in WinForms, WPF and Avalonia. Register them on the `GridTable` returned by `Load` (or the control's `Table`).
- **Control (`GridControl`) members**: The `LinkClicked` event, the `FocusedCell` property, and the `GetCellAt`, `GetRowAt` and `GetColumnAt` methods. The code differs a little for each UI.

## Minimal code

Get cell and header clicks.
`table` is the `GridTable` returned by the control's `Load`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/EventsExamples.cs#click)]

`Status` is a text property of the example class. Replace it with a label on your own screen or similar.

## Result

Click events are raised only by mouse actions, so the examples on this page do not produce images or outputs.
An image of link cells is in "[Link clicks](#link-clicks)" below.

## Common settings

### Click events

| Event | When it is raised | Arguments |
|---|---|---|
| `CellClick` | When the left mouse button is pressed on a cell and released on the same cell | `e.Cell` (the cell), `e.Modifiers` (the Shift, Ctrl and Alt keys held down) |
| `CellDoubleClick` | When a cell is double-clicked (on the second press) | Same as `CellClick` |
| `CellContextMenu` | When the right mouse button is pressed on a cell and released on the same cell | Same as `CellClick` |
| `HeaderClick` | When the left mouse button is pressed on a header and released on the same header | `e.Column` (the column) |
| `HeaderDoubleClick` | When a header is double-clicked (right after the second `HeaderClick`) | `e.Column` (the column) |
| `HeaderContextMenu` | When the right mouse button is pressed on a header and released on the same header | `e.Column` (the column) |

`e.Modifiers` is a combination of `KeyModifiers`. Check it like `(e.Modifiers & KeyModifiers.Control) != 0`.

The order of the events, and when they are not raised:

- On a double-click, the first click raises `CellClick` and the second raises `CellDoubleClick`.
- When you click a cell that can be edited, editing starts after `CellClick`.
  The second click of a double-click lands on the editor, and it still raises `CellDoubleClick`. The editor stays open.
  A double-click inside an open editor also raises `CellDoubleClick` ([Editing](editing.md)).
- On a header that can be sorted, `HeaderClick` is raised after sorting. `e.Column.SortDirection` is the new direction.
- `HeaderClick` is not raised for the right edge of a header (where you resize the column), for the filter input box under the header, or when you drag a header to move the column.
- In a data tree (a table with child rows), clicking the expand/collapse mark does not raise `CellClick`.
- While a value being edited is stopped by validation ([Validation](validation.md)), clicking another cell does not raise `CellClick`.
  Clicking a header that can be sorted does not sort and does not raise `HeaderClick`.
- The right button raises only `CellContextMenu` (and `RowContextMenu` below). It does not select rows, move the focus or start editing.
- The middle button does not raise any of these events.

### Mouse hover events

| Event | When it is raised | Arguments |
|---|---|---|
| `CellMouseEnter` | When the mouse moves onto a cell | `e.Cell` (the cell) |
| `CellMouseLeave` | When the mouse moves off a cell, or leaves the control | `e.Cell` (the cell) |
| `HeaderMouseEnter` | When the mouse moves onto a header (including its filter box and its ⋮ button) | `e.Column` (the column) |
| `HeaderMouseLeave` | When the mouse moves off a header | `e.Column` (the column) |

- The leave event comes before the next enter event.
- They are raised when the mouse moves. When scrolling changes the cell under the mouse, nothing is raised until the mouse moves.

### Group header events

Events for the group header rows of a [grouped](grouping.md) table. `e.Group` is the group (`e.Group.Key` is the value the rows were grouped by, `e.Group.AllRows` the rows in it).

| Event | When it is raised |
|---|---|
| `GroupClick` | When a group header is clicked (after it opens or closes) |
| `GroupDoubleClick` | When it is double-clicked (right after the second `GroupClick`) |
| `GroupContextMenu` | When the right button is pressed on it and released on the same header |
| `GroupMouseEnter` | When the mouse moves onto a group header |
| `GroupMouseLeave` | When the mouse moves off a group header |

### Row events

Row events tell you which row the mouse is on. They are raised for data rows only, not for group headers or calculation rows.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/EventsExamples.cs#row)]

| Event | When it is raised | Arguments |
|---|---|---|
| `RowClick` | Right after `CellClick` | `e.Row` (the row), `e.Cell` (the cell under the mouse), `e.Modifiers` (the keys held down) |
| `RowDoubleClick` | Right after `CellDoubleClick` | Same as `RowClick` |
| `RowContextMenu` | Right after `CellContextMenu` (when the right button is released) | Same as `RowClick` |
| `RowMouseEnter` | When the mouse moves onto a row | `e.Row` (the row) |
| `RowMouseLeave` | When the mouse moves off a row, or leaves the control | `e.Row` (the row) |

- `RowClick` and `RowDoubleClick` are raised in the same cases as `CellClick` and `CellDoubleClick` (see the list above).
  For example, `RowDoubleClick` is also raised when the first click starts editing.
- The part of a row to the right of the last column is not a cell. Clicking it raises no click event, and moving the mouse there raises `RowMouseLeave`.
- When the row under the mouse is deleted, `RowMouseLeave` is not raised for it.

### Context menus

The easiest way is to let the table show the menu: set `TableOptions.RowContextMenu` or `ColumnDefinition.ContextMenu`.
See [Menus and popups](menus.md).

You can also show a menu you made yourself in `RowContextMenu` (or `CellContextMenu`), for example a menu that is already on your screen.
Do not set the table's menu options at the same time, or two menus open.

WinForms:

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.WinForms/Features/MouseExample.cs#contextmenu)]

WPF:

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/MouseExample.cs#contextmenu)]

Avalonia:

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Features/MouseExample.cs#contextmenu)]

### The cell under the mouse

The control's `GetCellAt` returns the cell at a point. Use it in the control's own mouse events, for example to show the value under the mouse.

WinForms (the point is in pixels, as `e.Location`):

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.WinForms/Features/MouseExample.cs#hittest)]

WPF:

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/MouseExample.cs#hittest)]

Avalonia:

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Features/MouseExample.cs#hittest)]

| `GridControl` method | Returns |
|---|---|
| `GetCellAt(point)` | The data cell at the point, or `null` |
| `GetRowAt(point)` | The data row at the point, or `null`. The part of a row to the right of the last column counts. Group headers and calculation rows return `null` |
| `GetColumnAt(point)` | The column at the point, or `null`: the column (or column group) whose header is there, or the column under the point in the rows |

The point is relative to the control: WPF and Avalonia use `e.GetPosition(grid)`, WinForms uses the pixel position `e.Location`.
Outside the rows and headers (the scroll bars, the page buttons, outside the control) the methods return `null`.

### The focused cell

The focused cell is the cell with the focus frame. The arrow keys move it, and Enter or typing edits it.
`FocusedCellChanged` of `GridTable` tells you when it changes.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/EventsExamples.cs#focus)]

`e.OldCell` is the cell that had the focus and `e.NewCell` is the cell that has it now. Either can be `null`.
The event is raised for clicks, keys, editing, the `FocusedCell` property, and when the focused row is deleted or its column is hidden.

Read and set the focused cell with the control's `FocusedCell`. The code is the same in WinForms, WPF and Avalonia.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.WinForms/Features/MouseExample.cs#focus)]

- Setting `FocusedCell` scrolls the cell into view. It does not move the keyboard focus to the control.
- With the default `EditTriggerEvent` (`EditTrigger.Focus`), setting `FocusedCell` to another cell that can be edited starts editing it, and the editor gets the keyboard focus ([Editing](editing.md)).
- If another cell is being edited, the edit is finished first. If validation stops it ([Validation](validation.md)), the focus does not move.
- A cell that is not shown (a row filtered out or on another page, a hidden column, or a cell of another table) throws `ArgumentException`.
- Set `null` to remove the focus.

The following events are **not supported**:

- Touch events (tap, long press)
- Events for pressing, releasing or moving the mouse over a cell or a header. Use `GetCellAt` or `GetColumnAt` in the control's mouse events instead.

### Link clicks

If you set the column format to `"link"`, the cell value is shown as a link.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/EventsExamples.cs#link)]

![A table where the Code column is shown as links](../images/features/events-link.png)

| `FormatterParams` setting | Meaning |
|---|---|
| `urlPrefix` | Text put before the URL |
| `url` | Decides the URL. Text, or a function that makes the URL from the cell (`Func<Cell, string>`) |
| `urlField` | The field that holds the URL |
| `label` | The text to show. Text or a function (`Func<Cell, string>`) |
| `labelField` | The field that holds the text to show |

When a link cell is clicked, the control's `LinkClicked` event is raised.
The argument is the URL text. **The URL is not opened automatically.**
To open it, open it yourself in the event.

WinForms:

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.WinForms/Features/LinkClickedExample.cs#linkclicked)]

WPF:

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/LinkClickedExample.cs#linkclicked)]

Avalonia:

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Features/LinkClickedExample.cs#linkclicked)]

`LinkClicked` is raised after `CellClick`.
If the link column can be edited (it has an `Editor`), a click starts editing and `LinkClicked` is not raised.

### Other events

These are table (`GridTable`) events. They are the same in every UI.

| Event | When it is raised | Page |
|---|---|---|
| `DataLoaded` | When the data is replaced with `SetData` or `ReplaceData`. Also raised when you change `ItemsSource` or `DataSource` after the table is created | |
| `DataChanged` | When the data changes (replace, add or delete rows, change values, undo) | |
| `RowAdded`, `RowDeleted` | When a row is added or deleted | |
| `RowUpdated` | When row values are changed with `row.Update` or similar | |
| `CellValueChanged` | When a cell value changes | [Editing](editing.md) |
| `CellEdited` | When a value changes by editing | [Editing](editing.md) |
| `ValidationFailed` | When an entered value breaks a rule | [Validation](validation.md) |
| `DataSorted` | When the table is sorted | [Sorting](sorting.md) |
| `DataFiltered` | When the table is filtered. Also when rows are added and when the data is replaced | [Filtering](filtering.md) |
| `RowSelectionChanged` | When the row selection changes | |
| `ColumnResized`, `ColumnMoved`, `ColumnVisibilityChanged` | When a column's width, order or visibility changes | [Column width and layout](layout.md) |
| `ColumnAdded`, `ColumnDeleted` | When a column is added with `AddColumn` or deleted with `DeleteColumn` | [Column width and layout](layout.md) |
| `GroupVisibilityChanged` | When a group is expanded or collapsed | |
| `PageLoaded` | When you move to another page | |

These are events of the features inside `GridTable`.

| Event | When it is raised | Page |
|---|---|---|
| `table.Edit.CellEditing` | When editing starts | [Editing](editing.md) |
| `table.Edit.CellEditCancelled` | When editing is cancelled | [Editing](editing.md) |
| `table.History.Changed` | When the history changes (an action is added, an undo, a redo, the history is removed) | [Undo and redo](history.md) |
| `table.Clipboard.Copied` | When rows are copied. The argument is the copied text | |
| `table.Clipboard.Pasted` | When data is pasted. The argument is the changed rows | [Clipboard](clipboard.md) |
| `table.Clipboard.PasteError` | When the text cannot be pasted. The argument is the text | [Clipboard](clipboard.md) |
| `table.DataTree.RowExpanded`, `RowCollapsed` | When child rows of a data tree are expanded or collapsed | |
| `table.Localize.LocaleChanged` | When the display language changes | |

## Notes

- Register table events after the table is created with `Load`. Calling `Load` again creates a new `GridTable`, so register them again.
- When the `Data` passed to `Load`, or the `ItemsSource` or `DataSource` set before `Load`, is loaded, your handlers are not registered yet, so you cannot receive `DataLoaded`.
- When Ctrl+C copies a single selected cell, `table.Clipboard.Copied` is not raised. It is raised when rows are selected and copied.
