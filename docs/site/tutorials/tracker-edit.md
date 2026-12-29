# Build a task tracker (2): Edit and save to the database

This page uses the screen from [the previous page](tracker-display.md). You edit, add and delete tasks, and each change is saved to the database.

## What you can do

- Save to the database as soon as a cell is edited
- Reject values such as an empty name, or a due date before the start date
- Add and delete tasks and work logs
- Save the result of undo and redo to the database too
- Reload the grid from the database when saving fails

## Minimal code

### 1. Write the SQL that saves

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerRepository.cs#write)]

`SaveTask` inserts the task when its number (`Id`) is 0, and updates it otherwise.
The update also clears `deleted_at`. So the same method works when the user undoes a deletion.

### 2. Save in the grid's events

There is no "Save" button. The code saves in the events that tell you about changes in the grid.

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerScreen.cs#save)]

These events occur for actions on the screen, and also for undo and redo.

| Event | When it occurs | What is saved |
|---|---|---|
| `CellValueChanged` | A cell value changed: an edit, `SetValue`, undo or redo | Updates the task |
| `RowAdded` | A row was added: an addition, or undo of a deletion | Inserts the task, or clears its deleted mark |
| `RowDeleted` | A row was removed: a deletion, or undo of an addition | Sets the deleted mark |

So you do not need separate SQL for undo.

### 3. Prepare for failure

When the event occurs, the value in the grid has already changed.
If the database could not be written, the grid and the database are different.
So the code reads the data from the database again.

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerScreen.cs#try)]

`_post` runs an action after the current work is finished. The window passes `Dispatcher.BeginInvoke` in WPF, `BeginInvoke` in WinForms, and `Dispatcher.UIThread.Post` in Avalonia.

### 4. Add and delete

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerScreen.cs#actions)]

`AddRow` returns the new row (`Row`).
The window scrolls to that row, and starts editing its name.

#### WPF

[!code-csharp[](../../../samples/Docs/En/Tracker/Gridulator.Docs.En.Tracker.Wpf/MainWindow.xaml.cs#buttons)]

#### WinForms

The code in "Put them on the screen" on the previous page connects the buttons for delete, undo and redo.

[!code-csharp[](../../../samples/Docs/En/Tracker/Gridulator.Docs.En.Tracker.WinForms/MainForm.cs#buttons)]

#### Avalonia

[!code-csharp[](../../../samples/Docs/En/Tracker/Gridulator.Docs.En.Tracker.Avalonia/MainWindow.axaml.cs#buttons)]

### 5. Put the total of the work logs in the task

The work log grid saves in the same way.
After saving, the code puts the total hours in "Actual" of the task.
`TaskItem` tells the grid about the change, so the cell in the task grid is drawn again.

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerScreen.cs#workLogs)]

These are the settings of the work log grid.

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerGrids.cs#workLogs)]

## Result

The user double-clicked a "Status" cell and is choosing from the list.

![The task grid while editing a status](../images/wpf/tracker-edit.png)

Try these steps in the app.

1. Double-click a "Status" cell and change it to "Done". "Progress" in the left grid goes up.
2. Click "Undo", or press Ctrl+Z in the task grid. The status and the progress go back.
3. Set "Due" to a day before "Start". The editor stays open, and you cannot commit the value. Press Esc to cancel.
4. Select a task, delete it, and click "Undo". The task comes back to its original position.
5. Close the app and start it again. Your changes are still there.

## Common settings

| Setting | Meaning | Default |
|---|---|---|
| `TableOptions.EditTriggerEvent` | The action that starts editing. With `DoubleClick`, a click only selects the row | `Focus` (a click starts editing) |
| `TableOptions.History` | Turns on undo and redo | `false` |
| `ColumnDefinition.Editor` | How to edit: `"input"`, `"number"`, `"list"`, `"date"` and others | None (not editable) |
| `ColumnDefinition.Validators` | Names of the conditions for the value: `"required"`, `"min:0"` and others | None |
| `ColumnDefinition.ValidatorFunctions` | Functions that check the value. Return `true` to accept it | None |

For details, see [Editing](../features/editing.md), [Validation](../features/validation.md) and [Undo and redo](../features/history.md).

## Notes

- Validation checks only the cell that is being committed. In this sample, you can still change "Start" to a day after "Due". To prevent both, write `ValidatorFunctions` for the "Start" column too.
- The history records only actions in the grid. If your code changes a property of `TaskItem`, the history does not record it. This is why undo does not affect "Actual".
- Each grid has its own history. The "Undo" button on the screen works only on the task grid. To undo in the work log grid, press Ctrl+Z there.
- When you select another project, `SetData` clears the history of the tasks. You cannot undo what you did in the previous project.
- If you delete several rows together, the history still records them one by one. To bring them all back, click "Undo" once for each row.
- Deleted tasks stay in the database. This sample has no code that really removes them.

## Read next

- [Build a task tracker (3): Reorder, group and remember the columns](tracker-group.md)
