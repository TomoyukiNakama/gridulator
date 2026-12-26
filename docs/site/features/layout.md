# Column width and layout

## What you can do

- Choose how column widths are decided (the layout) for the whole table. For example, fit the values, or fit the table width exactly.
- Set the width of each column in pixels or as a percentage of the table width.
- The user can change a column width by dragging the right edge of the header. Double-clicking returns it to a width that fits the values.
- If you turn it on, the user can change the column order by dragging the headers.
- If you turn it on, the user can change the height of a row by dragging its bottom edge.
- Columns that do not fit the table width can be hidden automatically. The values of hidden columns can be listed under each row.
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
| `FitDataTable` | Same widths as `FitData`. The table ends at the right edge of the last column (see below) |

`FitData`:

![A FitData table. The 3 columns fit their values, and there is gray space on the right](../images/features/layout-fitdata.png)

`FitDataFill`:

![A FitDataFill table. The 3 columns fit their values, and the row backgrounds continue to the right edge](../images/features/layout-fitdatafill.png)

`FitDataStretch`:

![A FitDataStretch table. The last column, Price, extends to the right edge](../images/features/layout-fitdatastretch.png)

`FitDataTable`:

![A FitDataTable table. The header, rows and border end at the last column, and the space on the right is empty](../images/features/layout-fitdatatable.png)

With `FitDataTable`, the grid draws only up to the last column. The control cannot change its own size, so the space on the right stays empty.
To make the control itself as narrow as its columns, let the parent give it the width it asks for:

- WPF and Avalonia: set `HorizontalAlignment="Left"` (or `Center`, `Right`) on `GridControl`. The control asks for the total width of the columns, plus the vertical scroll bar when it is shown.
- WinForms: set `AutoSize = true` on `GridControl` (do not use `Dock = DockStyle.Fill`). The width follows the columns, and the height stays as you set it.

When a column width changes later, the control width follows it.

The image for `FitColumns` is the one under "Result" above.

With `FitData`, `FitDataFill`, `FitDataStretch` and `FitDataTable`, when the width fits the header and values, the values of the first 200 rows are measured: the [frozen rows](frozen-rows.md), then the other rows in display order.
Values are measured as the text after [formatters](formatters.md) are applied.
The values in the [calculation rows](calculations.md) are measured too, in bold as they are drawn.

### Width settings for each column

[!code-csharp[](../../../samples/Docs/En/Shared/Features/LayoutExamples.cs#width)]

These are the column widths when the code above runs in a table that is 440 wide.

[!code-text[](output/layout-width.txt)]

| `ColumnDefinition` setting | Meaning | Default |
|---|---|---|
| `Width` | The column width. A number is in DIPs (a length where 1 is one pixel at 100% screen scaling). A string like `"20%"` is a percentage of the control width (see Notes) | None (decided by the layout) |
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
| `ResizableRows` | Whether the user can change the height of a row by dragging its bottom edge | `false` |
| `ResizableRowGuide` | With `ResizableRows`, only a line moves while dragging, and the height changes when the mouse is released | `false` |

### Changing the width as a user

When you put the mouse on the right edge of a header, the cursor changes to a left-right arrow. Drag there to change the column width.
Double-click the same place to fit the column to its header and values. This also applies to a column with `Width` (in pixels or a percentage) or `MaxInitialWidth`: they are ignored, and the column keeps the fitted width afterwards, even when the table width changes.

For a column whose width should not change, write `ColumnDefinition.Resizable = false`.
To prevent it for all columns of the table, set `TableOptions.ResizableColumns = false`.

A column whose width the user changed keeps that width, even if the table width changes later.
The last column with `FitDataStretch` is different. It keeps the width the user gave it until the table width changes.
Then it is widened again to fill the table. If the other columns already fill the table, it goes back to the width that fits its values.

### Moving columns as a user

With `MovableColumns = true`, the user can drag a header left or right to change the column order.
While dragging, a line shows where the column will be placed.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/LayoutExamples.cs#movable)]

A column with `Movable = false` does not move when dragged. Other columns can still be placed before or after it.
Dragging a column group header moves the whole group.

### Hiding columns that do not fit

With `ResponsiveLayout` set, columns are hidden one by one while they do not fit the table width. When the table gets wider and they fit again, the hidden columns come back.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/LayoutExamples.cs#responsive)]

![A narrow table. The category and stock columns are hidden, and their values are listed under each row](../images/features/layout-responsive.png)

| Setting | Meaning | Default |
|---|---|---|
| `TableOptions.ResponsiveLayout` | `None`: do not hide. `Hide`: hide the columns that do not fit. `Collapse`: hide them and list their values under each row | `ResponsiveLayoutMode.None` |
| `TableOptions.ResponsiveLayoutCollapseStartOpen` | With `Collapse`, whether the list under each row starts open | `true` |
| `TableOptions.ResponsiveLayoutCollapseUseFormatters` | With `Collapse`, whether the values in the list are drawn with the column's `Formatter`. With `false`, the values are shown as plain text | `true` |
| `ColumnDefinition.Responsive` | The order of hiding. Columns with higher numbers are hidden first; with the same number, the right-most first. Columns with `0` are never hidden | `1` |

- A column with the `"responsiveCollapse"` formatter shows a button (+/-) on each row. The column is shown only while columns are hidden. Pressing the button opens or closes the list of that row.
- The list contains only the columns that have a header text (`Title`) and a `Field`.
- With `FitColumns`, columns are hidden when the total of their widths (the larger of `Width` and `MinWidth`) does not fit. With the other layouts, the current column widths are used.
- `ColumnVisibilityChanged` is raised when a column is hidden or shown. A column that you show or hide from code with `Show()` or `Hide()` is no longer hidden or shown automatically.

### Changing row heights as a user

With `ResizableRows = true`, the cursor changes to an up-down arrow when the mouse is on the bottom edge of a data row (about 5 pixels above and below it).
Drag there to change the height of the row.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/LayoutExamples.cs#resizable-rows)]

- The new height is in the row's `Height`. You can also change it from code, like `row.Height = 50;`. Set `null` to go back to the normal height.
- `RowResizing` is raised when the drag starts, and `RowResized` when the mouse is released.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/LayoutExamples.cs#row-resized)]

- A row cannot be made shorter than 10 pixels.
- The heights of group header rows and calculation rows cannot be changed by dragging.
- Loading new data creates the rows again, so changed heights are lost.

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
| `ColumnAdded` | A column is added with `AddColumn` |
| `ColumnDeleted` | A column is deleted with `DeleteColumn`. Not raised for a column that is not in the table |

## Notes

- `SetColumns` does not raise `ColumnAdded` or `ColumnDeleted`.
- `MoveColumn` can only move columns that have the same parent (columns in the same column group, or columns in the top header row). If the parents are different, an `InvalidOperationException` is thrown.
- A user's drag cannot move a column across the border between [frozen columns](frozen.md) and columns that are not frozen.
- The width of a column group is the sum of its child column widths. It cannot be changed directly.
- A percentage width like `"20%"` is a percentage of the whole control width, including the vertical scroll bar. With `FitColumns` only, it is a percentage of the width without the scroll bar.
- With `FitDataFill`, `FitDataTable` and `FitColumns`, a percentage width is calculated again when the table width changes. With `FitData` and `FitDataStretch`, it is calculated when the column widths are first decided, and does not follow later changes of the table width.
- With `FitDataTable`, a percentage width is a percentage of the control width, not of the total column width.
