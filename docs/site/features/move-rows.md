# Moving rows

## What you can do

- Reorder rows by dragging them with the mouse.
- Add a column that rows are dragged by (a **handle**). Without a handle, press anywhere on a row, hold it for a moment, then drag.
- In a grouped table, move a row into another group. The row's values in the grouped columns become the values of the group it moves to.
- Undo a move. Get an event when a row has been moved.
- Move rows from code.

## Minimal code

Set `TableOptions.MovableRows` to `true`. The example below adds a column with `RowHandle` set to `true` on the left, so rows are dragged by the cells of that column.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/MoveRowsExamples.cs#handle)]

## Result

![A table with a column of ≡ marks on the left](../images/features/move-rows.png)

When you drag a ≡ mark, the row follows the mouse and a line shows where it will go. Release the mouse to put the row there.
Releasing over the lower half of a row puts it below that row; over the upper half, above it.

## Common settings

| Setting | Meaning | Default |
|---|---|---|
| `TableOptions.MovableRows` | Lets rows be moved by dragging | `false` |
| `ColumnDefinition.RowHandle` | Rows are dragged by the cells of this column. Usually combined with `Formatter = "handle"` (a ≡ mark) | `false` |

Without a `RowHandle` column, press anywhere on a row, wait a moment (0.15 seconds) and then drag to move the row.
Dragging straight away does what it normally does (such as selecting a range).

### Events

[!code-csharp[](../../../samples/Docs/En/Shared/Features/MoveRowsExamples.cs#moved)]

| Event | When it is raised |
|---|---|
| `RowMoving` | When you start dragging a row |
| `RowMoved` | When you release a row and it moves |
| `RowMoveCancelled` | When you release a row but it does not move (for example, released where it was) |

`e.Row` is the row being moved.

### Moving rows from code

Use `GridTable.MoveRow(row, target, before)` or `Row.Move(target, before)`. With `before` set to `false` (the default) the row goes below the target row; with `true`, above it.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/MoveRowsExamples.cs#code)]

Result (the first 4 rows):

[!code-text[](output/move-rows.txt)]

## Notes

- Moving a row does not sort again. In a sorted table, the next sort puts a moved row back in sorted order.
- Moves from code (`MoveRow`, `Row.Move`) are not recorded for undo, and they do not raise `RowMoved`.
- Moving a row into another group changes its values in the grouped columns (one undo restores both the values and the position). In a table grouped by functions (`GroupByFunctions`), the values do not change.
- Releasing over the lower half of a group header puts the row first in that group. The upper half puts it last in the group above.
- Frozen rows ([Frozen rows](frozen-rows.md)) and child rows of a data tree ([Tree data](data-tree.md)) cannot be moved.
- Dragging above or below the table scrolls it.
- While dragging, the other rows stay where they are. A line shows where the row will go.
- The order of the original data (the collection in `ItemsSource` or `DataSource`) does not change. Only the order of the rows in the table changes.
- Dragging rows to another table or control is **not supported**. Moving rows by touch is **not supported** either.
