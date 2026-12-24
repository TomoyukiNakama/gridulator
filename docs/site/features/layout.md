# Column width and layout

## What you can do

- Choose how column widths are decided (the layout) for the whole table. For example, fit the values, or fit the table width exactly.
- Set the width of each column in pixels or as a percentage of the table width.
- The user can change a column width by dragging the right edge of the header. Double-clicking returns it to a width that fits the values.
- If you turn it on, the user can change the column order by dragging the headers.
- From code, you can add, delete and move columns, change their widths, and show or hide them.

## Minimal code

Choose the layout with `TableOptions.Layout`.
The next example adjusts the column widths to fit the table width exactly (`LayoutMode.FitColumns`).

[!code-csharp[](../../../samples/Docs/En/Shared/Features/LayoutExamples.cs#fitcolumns)]

## Result

![A table whose 3 columns, Code, Name and Price, fill the table width. The Name column is the widest](../images/features/layout-fitcolumns.png)

The Name column has `WidthGrow = 2`, so it is wider than the other columns.
When you change the width of the table (the window), the column widths change with it.

## Common settings

### Layout modes

These are the values you can use for `Layout`. The default is `LayoutMode.FitData`.
Each image shows the same 3-column table at the same width.

| `LayoutMode` | How column widths are decided |
|---|---|
| `FitData` | Fit the width of the header and values. Nothing is drawn in the space left on the right of the table |
| `FitDataFill` | Same widths as `FitData`. The row backgrounds and lines are drawn to the right edge of the table |
| `FitDataStretch` | Same widths as `FitData`, but only the last column is widened to fit the table width |
| `FitColumns` | Adjust all column widths to fit the table width exactly |
| `FitDataTable` | **Not supported.** In the current version it behaves the same as `FitData` (the table width does not shrink to fit the columns) |

`FitData`:

![A FitData table. The 3 columns fit their values, and there is gray space on the right](../images/features/layout-fitdata.png)

`FitDataFill`:

![A FitDataFill table. The 3 columns fit their values, and the row backgrounds continue to the right edge](../images/features/layout-fitdatafill.png)

`FitDataStretch`:

![A FitDataStretch table. The last column, Price, extends to the right edge](../images/features/layout-fitdatastretch.png)

`FitDataTable` (the same table as `FitData`):

![A FitDataTable table. Same as FitData](../images/features/layout-fitdatatable.png)

The image for `FitColumns` is the one under "Result" above.

With `FitData`, `FitDataFill` and `FitDataStretch`, when the width fits the header and values, the values of the first 200 rows in display order are measured.
Values are measured as the text after [formatters](formatters.md) are applied.

### Width settings for each column

[!code-csharp[](../../../samples/Docs/En/Shared/Features/LayoutExamples.cs#width)]

These are the column widths when the code above runs in a table that is 440 wide.

[!code-text[](output/layout-width.txt)]

| `ColumnDefinition` setting | Meaning | Default |
|---|---|---|
| `Width` | The column width. A number is in DIPs (a length where 1 is one pixel at 100% screen scaling). A string like `"20%"` is a percentage of the table width | None (decided by the layout) |
| `MinWidth` | The minimum width. Dragging cannot make it narrower | `40` |
| `MaxWidth` | The maximum width. Dragging cannot make it wider | None |
| `MaxInitialWidth` | The maximum width when the width is fitted to the header and values. The user can make it wider than this | None |
| `WidthGrow` | With `FitColumns`, the share of the remaining width this column gets | `1` |
| `WidthShrink` | With `FitColumns`, how much a column with `Width` is shrunk when there is not enough width. 0 means it is not shrunk | `0` |

With `FitColumns`, columns with `Width` keep that width. The remaining width is shared among the columns without `Width`, by their `WidthGrow`.

### Table settings

| `TableOptions` setting | Meaning | Default |
|---|---|---|
| `Layout` | The layout mode (see the table above) | `LayoutMode.FitData` |
| `LayoutColumnsOnNewData` | Whether to decide the column widths again when new data is loaded with `SetData` | `false` |
| `ResizableColumns` | Whether the user can change column widths by dragging. It applies to all columns of the table | `true` |
| `MovableColumns` | Whether the user can move columns by dragging the headers | `false` |

### Changing the width as a user

When you put the mouse on the right edge of a header, the cursor changes to a left-right arrow. Drag there to change the column width.
Double-click the same place to return to a width that fits the header and values. For a column with `Width`, it returns to the `Width` width.

For a column whose width should not change, write `ColumnDefinition.Resizable = false`.
To prevent it for all columns of the table, set `TableOptions.ResizableColumns = false`.

A column whose width the user changed keeps that width, even if the table width changes later.
However, the last column with `FitDataStretch` still widens to fit the table width.

### Moving columns as a user

With `MovableColumns = true`, the user can drag a header left or right to change the column order.
While dragging, a line shows where the column will be placed.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/LayoutExamples.cs#movable)]

A column with `Movable = false` does not move when dragged. Other columns can still be placed before or after it.
Dragging a column group header moves the whole group.

### Working with columns from code

Get columns with `GetColumn` (find by field name) and `GetColumns` (all columns) of `GridTable`.
Use the methods of the `Column` you got and of `GridTable` to work with columns.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/LayoutExamples.cs#code)]

![A table with the columns Price, Name, Stock and Release date. The Name column is 120 wide](../images/features/layout-code.png)

| Method | Meaning |
|---|---|
| `GridTable.GetColumn(field)` | Finds a column by field name. Returns null when not found |
| `GridTable.GetColumns()` | Returns all columns in display order. Hidden columns are included |
| `GridTable.GetColumns(structured: true)` | Returns the columns and column groups of the top header row. Child columns are in `Column.Children` |
| `GridTable.AddColumn(definition, relativeTo, before)` | Adds a column. Without `relativeTo` it is added at the end. With it, the column is added after that column (before it with `before: true`) |
| `GridTable.DeleteColumn(column)` | Deletes a column |
| `GridTable.MoveColumn(column, target, after)` | Moves a column after the target column (before it with `after: false`) |
| `GridTable.SetColumns(definitions)` | Recreates all columns from new definitions |
| `Column.SetWidth(width)` | Changes the column width. It is kept between `MinWidth` and `MaxWidth` |
| `Column.Hide()` / `Column.Show()` | Hides / shows the column |

Read the current width with `Width` of `Column`, and whether it is shown with `Visible`.

### Knowing when columns change

When columns change, `GridTable` raises events. They are raised both for user actions and for operations from code.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/LayoutExamples.cs#events)]

This is the output when the two pieces of code above run.

[!code-text[](output/layout-code.txt)]

| Event | Raised when |
|---|---|
| `ColumnMoved` | A column is moved |
| `ColumnResized` | A column width is changed. While dragging, it is raised each time the mouse moves |
| `ColumnVisibilityChanged` | A column is hidden or shown |

## Notes

- `AddColumn` and `DeleteColumn` do not raise events.
- `MoveColumn` can only move columns that have the same parent (columns in the same column group, or columns in the top header row). If the parents are different, an `InvalidOperationException` is thrown.
- A user's drag cannot move a column across the border between [frozen columns](frozen.md) and columns that are not frozen.
- The width of a column group is the sum of its child column widths. It cannot be changed directly.
- A percentage width like `"20%"` is calculated from the table width when the column widths are first decided. Except with `FitColumns`, the column width does not change when the table width changes later.
- `FitDataTable` is not supported. Setting it does not cause an error; it behaves the same as `FitData`.
