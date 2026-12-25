# Undo and redo

## What you can do

- Undo edits and row additions and deletions. Redo what you undid.
- On the keyboard, Ctrl+Z undoes and Ctrl+Y redoes.
- Undo and redo from code. You can also check how many actions can be undone.

This feature is off unless you turn it on. Set `TableOptions.History` to true.

## Minimal code

[!code-csharp[](../../../samples/Docs/En/Shared/Features/HistoryExamples.cs#options)]

## Result

After an undo, the table only looks the same as before the edit. So this page has no image.
Instead, "[Undo from code](#undo-from-code)" below shows in an output how the values and the undo counts change.

## Common settings

### Keys

| Key | Result |
|---|---|
| Ctrl+Z | Undo |
| Ctrl+Y | Redo |
| Ctrl+Shift+Z | Redo |

The keys work when the table has focus.
While you are typing in an editor, Ctrl+Z undoes the typing in the input box. The table history is not undone.

If you set `TableOptions.Keybindings` to false, these keys do not work. You can still undo and redo from code.

### Undo from code

The undo operations are in `History` of `GridTable`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/HistoryExamples.cs#code)]

[!code-text[](output/history-basic.txt)]

| Method or property | Meaning |
|---|---|
| `Undo()` | Undoes one action. Returns false if there is nothing to undo |
| `Redo()` | Redoes one action. Returns false if there is nothing to redo |
| `CanUndo`, `CanRedo` | Whether you can undo, and whether you can redo |
| `UndoSize`, `RedoSize` | The number of actions you can undo, and redo |
| `Clear()` | Removes the whole history |

If you make a new edit after an undo, the actions you could redo are removed.
There is no limit on the size of the history.

### Update whether buttons can be pressed

If you place "Undo" and "Redo" buttons, update whether they can be pressed in the `table.History.Changed` event.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/HistoryExamples.cs#state)]

`History.Changed` is raised each time the history changes:

- When an action is added to the history (editing, adding or deleting rows, and so on)
- After an undo and after a redo
- When the history is removed (`Clear()`, `SetData`, `ReplaceData`)

In the handler, `CanUndo`, `CanRedo`, `UndoSize` and `RedoSize` already have the new values.
They also have the new values in `DataChanged` and `CellValueChanged` handlers that run during an undo or a redo.

### Actions kept in the history

| Action | Kept in the history |
|---|---|
| Editing in an editor | Yes |
| `cell.SetValue`, `row.Update`, `table.UpdateRow`, `table.UpdateData` | Yes |
| Paste (Ctrl+V) | Yes. But when `TableOptions.ClipboardPasteAction` is `"replace"`, it works like `SetData` and the history is removed |
| Adding rows with `table.AddRow` or `table.AddData` | Yes. When you add several rows, they are undone one row at a time |
| Deleting rows with `table.DeleteRow` or `row.Delete` | Yes |
| `table.SetData` or `table.ReplaceData` (replacing the data) | No. The whole history is removed |
| Adding to or removing from the `ItemsSource` or `DataSource` collection, and changing item properties | No |
| Sorting, filtering, changing column widths or order, selecting rows | No |

When you undo a row deletion, the row goes back to where it was before.
When the table is linked to an `ObservableCollection` or similar, the row also goes back into the collection.

### Events on undo

[!code-csharp[](../../../samples/Docs/En/Shared/Features/HistoryExamples.cs#events)]

This is the output after editing a value to 150, then undoing and redoing.

[!code-text[](output/history-events.txt)]

- `History.Changed` is raised when the edit is added to the history (before `CellValueChanged`), after the undo, and after the redo.
- Undo and redo raise `CellValueChanged`. `e.Source` is `CellChangeSource.History`.
- `CellEdited` is not raised.
- Undoing a row addition raises `RowDeleted`, and undoing a deletion raises `RowAdded`.

## Notes

- The default of `TableOptions.History` is false. Actions done while it is false are not in the history, even if you set it to true later.
- Undone values are not validated ([Validation](validation.md)).
- When you undo a cell value, the table is not sorted or filtered again.
- When a paste changes several cells or rows, they are undone one at a time. They are not undone all at once.
- In a data tree (a table with child rows), deleting a child row is not kept in the history.
