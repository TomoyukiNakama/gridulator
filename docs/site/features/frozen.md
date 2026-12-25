# Frozen columns

## What you can do

- Freeze columns to the left or right edge of the table. A frozen column stays in the same place when the table scrolls horizontally.
- In a table with many columns that scrolls horizontally, you can always show the columns that identify a row, such as a code or a name.

## Minimal code

Write `ColumnDefinition.Frozen = true` on the columns to freeze.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FrozenExamples.cs#frozen)]

The position of the column decides whether it is frozen on the left or the right.

- Frozen columns in a row from the start are frozen on the left.
- Frozen columns in a row from the end are frozen on the right.

## Result

![A table with the Code column frozen on the left edge and the Stock column frozen on the right edge. There is a horizontal scroll bar at the bottom](../images/features/frozen-basic.png)

The total column width is wider than the table, so a horizontal scroll bar is shown at the bottom.
The Stock column is frozen on the right edge, and it is drawn on top of the columns in between (the Price column in this image).
When you scroll horizontally, the Code and Stock columns do not move. Only the columns between them move.

## Common settings

### Finding which side a column is frozen on

You can check which side a column was actually frozen on with `Column.Frozen`.

| `Column.Frozen` value | Meaning |
|---|---|
| `FrozenSide.None` | Not frozen |
| `FrozenSide.Left` | Frozen on the left |
| `FrozenSide.Right` | Frozen on the right |

This is `Frozen` of each column in the example above.

[!code-text[](output/frozen-basic.txt)]

### Freezing a column group

To freeze a column group (see [Column definitions](columns.md)), write `Frozen = true` on the `ColumnDefinition` of the group.
All columns in the group are frozen on the same side.

## Notes

- Writing `Frozen = true` on a column in the middle (a column with non-frozen columns both before and after it) does not freeze it.
  Put columns to freeze on the left at the start, and columns to freeze on the right at the end.
- `Frozen` written on a column inside a column group is not used. Whether it is frozen is decided by `Frozen` of the top-level column (the group).
- Hidden columns (`Visible = false`) are not counted when deciding left or right.
- A user's drag cannot move a column across the border between frozen and non-frozen columns.
- To always show rows at the top, see [Frozen rows](frozen-rows.md).
