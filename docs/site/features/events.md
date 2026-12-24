# Click and other events

## What you can do

- Get events for cell clicks, cell double-clicks and header clicks.
- Know when a cell with the link format (`link`) is clicked. The app decides whether to open the URL.
- Get events for sorting, filtering, editing, adding and deleting rows, and more.

Events are in two places.

- **Table (`GridTable`) events**: The same in WinForms, WPF and Avalonia. Register them on the `GridTable` returned by `Load` (or the control's `Table`).
- **Control (`GridControl`) events**: Only `LinkClicked`. The code differs a little for each UI.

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
| `HeaderClick` | When the left mouse button is pressed on a header and released on the same header | `e.Column` (the column) |

`e.Modifiers` is a combination of `KeyModifiers`. Check it like `(e.Modifiers & KeyModifiers.Control) != 0`.

The order of the events, and when they are not raised:

- On a double-click, the first click raises `CellClick` and the second raises `CellDoubleClick`.
- When you click a cell that can be edited, editing starts after `CellClick`.
  The second click then goes to the editor, so `CellDoubleClick` is not raised.
  It is raised if you set `TableOptions.EditTriggerEvent` to `EditTrigger.DoubleClick` ([Editing](editing.md)).
- On a header that can be sorted, `HeaderClick` is raised after sorting. `e.Column.SortDirection` is the new direction.
- `HeaderClick` is not raised for the right edge of a header (where you resize the column), for the filter input box under the header, or when you drag a header to move the column.
- In a data tree (a table with child rows), clicking the expand/collapse mark does not raise `CellClick`.
- While a value being edited is stopped by validation ([Validation](validation.md)), clicking another cell does not raise `CellClick`.
  Clicking a header that can be sorted does not sort and does not raise `HeaderClick`.
- The right and middle buttons do not raise any of these events.

**There is no row click event.**
Use `e.Cell.Row` of `CellClick` to know the clicked row. The row data is `e.Cell.Row.Data`.

The following events are **not supported**:

- An event that tells which cell was right-clicked (you cannot make a context menu per cell)
- Events that tell when the mouse moves over a cell or row
- An event that tells when the focused cell changes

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
| `DataLoaded` | When the data is replaced with `SetData`. Also raised when you change `ItemsSource` or `DataSource` after the table is created | |
| `DataChanged` | When the data changes (replace, add or delete rows, change values, undo) | |
| `RowAdded`, `RowDeleted` | When a row is added or deleted | |
| `RowUpdated` | When row values are changed with `row.Update` or similar | |
| `CellValueChanged` | When a cell value changes | [Editing](editing.md) |
| `CellEdited` | When a value changes by editing | [Editing](editing.md) |
| `ValidationFailed` | When an entered value breaks a rule | [Validation](validation.md) |
| `DataSorted` | When the table is sorted | [Sorting](sorting.md) |
| `DataFiltered` | When the table is filtered | [Filtering](filtering.md) |
| `RowSelectionChanged` | When the row selection changes | |
| `ColumnResized`, `ColumnMoved`, `ColumnVisibilityChanged` | When a column's width, order or visibility changes | |
| `GroupVisibilityChanged` | When a group is expanded or collapsed | |
| `PageLoaded` | When you move to another page | |

These are events of the features inside `GridTable`.

| Event | When it is raised | Page |
|---|---|---|
| `table.Edit.CellEditing` | When editing starts | [Editing](editing.md) |
| `table.Edit.CellEditCancelled` | When editing is cancelled | [Editing](editing.md) |
| `table.History.Changed` | After an undo or a redo | [Undo and redo](history.md) |
| `table.Clipboard.Copied` | When rows are copied. The argument is the copied text | |
| `table.Clipboard.Pasted` | When data is pasted. The argument is the changed rows | |
| `table.DataTree.RowExpanded`, `RowCollapsed` | When child rows of a data tree are expanded or collapsed | |
| `table.Localize.LocaleChanged` | When the display language changes | |

## Notes

- Register table events after the table is created with `Load`. Calling `Load` again creates a new `GridTable`, so register them again.
- When the `Data` passed to `Load`, or the `ItemsSource` or `DataSource` set before `Load`, is loaded, your handlers are not registered yet, so you cannot receive `DataLoaded`.
- When Ctrl+C copies a single selected cell, `table.Clipboard.Copied` is not raised. It is raised when rows are selected and copied.
