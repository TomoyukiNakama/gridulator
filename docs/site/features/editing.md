# Editing

## What you can do

- Change cell values directly in the table.
- Choose the kind of editor (the part used to enter a value) for each column. There are text boxes, number boxes, lists to choose from, and values that switch with a click.
- Decide which cells can be edited, per column or per cell.
- Get events when editing starts, when a value changes, and when editing is cancelled.
- Start editing and change values from code.

Checking entered values is explained in [Validation](validation.md).

## Minimal code

Write the editor name in the column's `Editor`, and the cells of that column can be edited.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/EditingExamples.cs#basic)]

Columns without `Editor` cannot be edited.

## Result

The image below shows the table after clicking a Name cell to start editing.

![A table where a name is being edited](../images/features/editing-basic.png)

When you press Enter, the entered value is put into the row data (in this example, `Name` of `Product`).

## Common settings

### Editor types

These are the names you can use for `Editor`.

| Name | How you edit |
|---|---|
| `"input"` | A one-line text box |
| `"textarea"` | A multi-line text box. Enter adds a new line, and Ctrl+Enter commits |
| `"number"` | A number box. The entered text is converted to a number of the same type as the original value (`int`, `decimal` and so on) |
| `"list"` | Choose from a list (drop-down). Set the choices with `EditorParams` |
| `"tickCross"` | No editor appears. A click or the Space key switches between true and false (with `tristate`, also an empty state) |

`"select"` and `"autocomplete"` are the same as `"list"`. With `"autocomplete"`, you can also enter values that are not in the list.

The following names are **partly supported**.

| Name | Behavior in this version | Not supported |
|---|---|---|
| `"date"`, `"time"`, `"datetime"` | A text box | No date picker appears. The value is first shown in a form like `2020-02-17T00:00:00.0000000` (ISO 8601) |
| `"star"`, `"progress"`, `"range"` | The same number box as `"number"` | No stars or slider appear. The range (minimum and maximum) is not enforced |

Text entered in a `"date"` (and similar) box is converted to a date and time using the OS regional settings, if the column value is a `DateTime`.

If you write a name that is not listed here, no exception is thrown, but the column cannot be edited.
A warning is written with `System.Diagnostics.Trace` when the column is created. You can see it in the Output window of the Visual Studio debugger.

### Settings passed to the editor (EditorParams)

[!code-csharp[](../../../samples/Docs/En/Shared/Features/EditingExamples.cs#params)]

The image below shows the Size column being edited. The value is `"M"`, but the list shows "Medium".

![A table where a size is being chosen from a list](../images/features/editing-params.png)

| Setting name | Editor | Meaning |
|---|---|---|
| `values` | `"list"` | The choices. An array, or a dictionary of values and display text (`Dictionary<string, object?>`) |
| `valuesLookup` | `"list"` | If true, the list is made from the values in the column (when there is no `values`) |
| `freetext` | `"list"` | If true, you can also enter values that are not in the list |

`"tickCross"` takes `trueValue` and `falseValue` (values used instead of true and false).
For example, with `trueValue` `"Y"` and `falseValue` `"N"`, the cell switches between `"Y"` and `"N"`.
The cell counts as checked only when its value is `trueValue`.
If you set only one of them, the other state uses true or false.

With `tristate` set to true, `"tickCross"` has a third, empty state. A click or the Space key goes from checked to unchecked, from unchecked to empty, and from empty to checked.
The empty state is stored as `indeterminateValue` (default `null`).
A cell starts in the empty state when its value is `null`, an empty string or `indeterminateValue`.
To show nothing for `null` in the cell, set `allowEmpty` to true in `FormatterParams`.

### Actions that start editing

| Action | Result |
|---|---|
| Click a cell that can be edited | Starts editing |
| Move to a cell that can be edited with Tab or Shift+Tab, or set the control's `FocusedCell` | Starts editing (only with the default `EditTrigger.Focus`) |
| Select a cell and press F2 or Enter | Starts editing |
| Select a cell and type a character | Replaces the value with the typed character and starts editing. Does not start in `"list"`, `"tickCross"` and `"star"` columns |
| Press Space in a `"tickCross"` cell | Switches between true and false (or `trueValue` and `falseValue`). With `tristate`, also goes through the empty state |

To start with a double-click instead of a click, change `TableOptions.EditTriggerEvent`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/EditingExamples.cs#trigger)]

| `EditTriggerEvent` value | Action that starts editing |
|---|---|
| `EditTrigger.Focus` (default) | The cell gets the focus: a click, Tab or Shift+Tab, or setting the control's `FocusedCell` from code |
| `EditTrigger.Click` | Click only |
| `EditTrigger.DoubleClick` | Double-click |

With any value, F2, Enter and typing a character start editing.
Moving to a cell with the arrow keys, Page Up/Down or Home/End does not start editing.
With `EditTrigger.Focus`, moving to a `"tickCross"` cell does not change its value. Click it, or press Space, F2 or Enter.

### Keys while editing

| Key | Result |
|---|---|
| Enter | Commits. In `"textarea"`, it adds a new line, and Ctrl+Enter commits |
| Esc | Cancels and restores the original value |
| Tab | Commits and starts editing the next editable cell to the right. At the right end of a row, moves to the next row |
| Shift+Tab | Commits and starts editing the next editable cell to the left |
| Up, Down | Commits and moves to the cell above or below. If that cell can be edited, editing starts. Not available in `"textarea"` and `"list"` |

The value is also committed when you click another cell or a header, and when focus leaves the editor.

### Decide whether a cell can be edited

[!code-csharp[](../../../samples/Docs/En/Shared/Features/EditingExamples.cs#editable)]

[!code-text[](output/editing-editable.txt)]

| `ColumnDefinition` setting | Meaning | Default |
|---|---|---|
| `Editor` | The editor name (table above) | None (cannot be edited) |
| `EditorParams` | Settings passed to the editor | None |
| `Editable` | Whether the column can be edited. Works only on columns with `Editor` | null (can be edited if there is an `Editor`) |
| `EditableFunction` | A function that returns, for each cell, whether it can be edited. It takes priority over `Editable` | None |

To check whether a cell can be edited, use `table.Edit.IsEditable(cell)`.

### Editing events

[!code-csharp[](../../../samples/Docs/En/Shared/Features/EditingExamples.cs#events)]

| Event | When it is raised | Arguments |
|---|---|---|
| `table.Edit.CellEditing` | When editing starts | `e.Cell` |
| `table.CellValueChanged` | When a cell value changes. Raised by editing, and also by code, pasting and undo | `e.Cell`, `e.OldValue`, `e.NewValue`, `e.Source` (the reason for the change) |
| `table.CellEdited` | When a value changes by editing | Same as `CellValueChanged` |
| `table.Edit.CellEditCancelled` | When editing is cancelled | `e.Cell` |
| `table.ValidationFailed` | When an entered value breaks a rule ([Validation](validation.md)) | `e.Cell`, `e.Value`, `e.Errors` |

`e.Source` is a `CellChangeSource`: `Edit` (editing), `Api` (code), `Paste` (pasting) or `History` (undo or redo).

### Edit from code

[!code-csharp[](../../../samples/Docs/En/Shared/Features/EditingExamples.cs#code)]

This is the output when you run the two pieces of code above.

[!code-text[](output/editing-events.txt)]

The order of the events is `CellEditing`, `CellValueChanged`, `CellEdited`.
When you commit without changing the value, nothing is raised after `CellEditing`. Neither `CellEdited` nor `CellEditCancelled` is raised.

| Method or property | Meaning |
|---|---|
| `table.Edit.BeginEdit(cell)` | Starts editing and shows the editor on the screen. Returns false for a cell that cannot be edited |
| `table.Edit.BeginEdit(cell, text)` | Starts editing as if the text had been typed |
| `table.Edit.Commit(value)` | Commits the value being edited. Returns false if validation stopped it |
| `table.Edit.Cancel()` | Cancels editing |
| `table.Edit.EditingCell` | The cell being edited. null when nothing is being edited |
| `cell.SetValue(value)` | Changes the value without the editor. `CellEdited` is not raised, and no validation is done |
| `cell.IsEdited` | Whether the value has ever been changed by editing. `cell.ClearEdited()` sets it back to false |

Get a cell with `row.GetCell("field")`.

## Notes

- If you commit text that cannot be stored in the field's type (such as `abc` for an `int`, `decimal` or `DateTime` property, or a `DataTable` column of that type), the value is not set.
  The editor stays open, the cell is marked as invalid, and `ValidationFailed` is raised with the error `"type"` (`EditModule.TypeError`).
  This happens whatever `ValidationMode` is, because the value cannot be kept. Correct the text, or press Esc to cancel.
- If you empty the editor of a number column and commit, 0 is set (null if the value type can be null, such as `int?`).
- When a value changes by editing, the table is not sorted or filtered again.
- In a cell that can be edited, the editor appears on the first click and the second click lands on the editor.
  A double-click still raises `CellDoubleClick` and `RowDoubleClick`, and the editor stays open.
  A double-click inside an open editor (for example, to select a word) also raises them.
- In a `"tickCross"` column, calling `table.Edit.BeginEdit` does not show an editor. Change the value with `cell.SetValue`.
- If you start editing a cell that is not visible with `BeginEdit`, the editor is not visible. First show the row with the control's `ScrollToRow`.
- There is no action that clears a cell value with the Delete key.
- Edited values go directly into the row data (the items of `ItemsSource` or `DataSource`).
