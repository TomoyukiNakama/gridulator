# Build a task tracker (3): Reorder, group and remember the columns

This page adds ways to organize the tasks to the screen from [the previous page](tracker-edit.md).

## What you can do

- Drag rows to change their order, and save the order
- Group the tasks by status, with totals for each group
- Drag a row to another group to change its status
- Hide finished tasks
- Right-click to change the status of all selected tasks
- Restore the column widths and order the next time the app starts

## Minimal code

### 1. Save the row order

When `MovableRows` is true in the grid settings, the user can drag rows.
`RowHeader` is a column that is fixed at the left edge. When it is a column with `RowHandle`, a row moves only when the user drags this column (the handle).
Both are in the settings of the task grid on [page 1](tracker-display.md).

After a move, the code saves only the tasks whose position changed.

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerScreen.cs#order)]

`RowMoved` occurs only when the user drags a row. It does not occur for undo and redo.
So the code also calls `SaveOrder` in `History.Changed`, which occurs when the history changes.
The code that connects them is in "Save in the grid's events" on [the previous page](tracker-edit.md).

### 2. Group by status and hide finished tasks

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerScreen.cs#group)]

- Pass a field name to `SetGroupBy` to group the rows that have the same value. Pass nothing to stop grouping.
- `SetFilter` keeps only the rows that match the condition.

When the rows are grouped and the user drags a row to another group, "Status" of that row changes to the status of the new group.

### 3. Change several rows from the context menu

`RowContextMenu` holds the menu items.
When the user chooses an item, this method runs.

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerGrids.cs#menu)]

`SetValue` raises `CellValueChanged`, just like an edit.
You do not need more code to save.

### 4. Remember the column widths and order

`Persistence.Save` turns the state of the grid into a string. `Restore` brings the state back from that string.
Pass `PersistenceParts.Columns` to use only the columns.

The window saves when it closes.

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerScreen.cs#layout)]

The string goes to the `settings` table in the database.

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerRepository.cs#settings)]

When the app starts, the constructor of `TrackerScreen` calls `Restore` before it sets the data.

## Result

"Group by status" is on. Each group shows the number of tasks and the total hours.

![The task grid grouped by status](../images/wpf/tracker-group.png)

Try these steps in the app.

1. Drag the handle at the left edge to change the order of the tasks. "Undo" brings the order back.
2. Turn on "Group by status", and drag a "To do" task to the "In progress" group. Its status changes to "In progress".
3. Hold Ctrl and click several tasks. Then right-click and choose "Set to "Done"".
4. Drag the edge of a column header to change its width. Close the app and start it again. The width is still there.

## Common settings

| Setting | Meaning | Default |
|---|---|---|
| `TableOptions.MovableRows` | Lets the user drag rows | `false` |
| `ColumnDefinition.RowHandle` | Makes the column a handle for dragging rows | `false` |
| `TableOptions.RowHeader` | A column that is fixed at the left edge | None |
| `TableOptions.GroupHeader` | Functions that give the text of group headers | None |
| `TableOptions.RowContextMenu` | The menu for a right-click on a row | None |
| `ColumnDefinition.BottomCalc` | The calculation below the column: `"sum"`, `"count"` and others | None |
| `TableOptions.ColumnCalcs` | Where to show calculations when rows are grouped | `Group` (in each group) |

For details, see [Moving rows](../features/move-rows.md), [Grouping](../features/grouping.md), [Calculations](../features/calculations.md) and [Saving and restoring state](../features/persistence.md).

## Notes

- When a value changes, the grid does not group and filter again by itself. In this sample, `RefreshView` does it when a status changes.
- Groups appear in the order in which their first rows appear. A status with no rows has no group. So you cannot drag a task to a status that has no rows.
- Sorting by a click on a header does not change `sort_index`, because `RowRange.All` returns the original order, not the sorted order.
- While a filter is on, the saved order still includes the hidden rows.
- `Restore` matches the saved settings with the current column definitions. If you change the name (`Field`) of a column, its settings are not restored.

## Read next

- [Feature guide](../features/index.md)
- [How-to](../howto.md)
