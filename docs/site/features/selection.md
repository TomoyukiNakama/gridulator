# Row selection

## What you can do

- Click rows to select them. Selected rows change color.
- Get the selected rows from code. You can also select rows from code.
- Show a checkbox column at the start of each row.
- Limit how many rows can be selected, and which rows can be selected.
- Get an event when the selected rows change.

Row selection is off by default. Set `SelectableRows` to `true` to turn it on.

## Minimal code

[!code-csharp[](../../../samples/Docs/En/Shared/Features/SelectionExamples.cs#basic)]

## Result

![A grid with the 2nd and 4th rows selected](../images/features/selection-basic.png)

This image shows the grid after clicking the 2nd and 4th rows.

## Common settings

### Selecting with the mouse and keyboard

`SelectableRowsRangeMode` decides how the mouse selects rows. The value is the string `"drag"` (default) or `"click"`.

With `"drag"`:

| Action | Result |
|---|---|
| Click a row | Toggles that row. Other rows stay as they are |
| Drag while holding Shift | Toggles the rows you drag over |

With `"click"` (close to the file list in File Explorer):

| Action | Result |
|---|---|
| Click a row | Selects only that row. Other rows are deselected |
| Click while holding Ctrl | Toggles that row |
| Click while holding Shift | Selects the rows from the row you clicked before to this row. Other rows are deselected. With [frozen rows](frozen-rows.md), the frozen rows come first, then the scrolling rows |

In both modes, these keys work:

| Key | Result |
|---|---|
| Ctrl + A | Selects all rows (when filtered, only the remaining rows) |
| Space | Toggles the row of the current cell (the cell with focus) |

### Checkbox column

A column whose `Formatter` is `"rowSelection"` shows a selection checkbox in each row.
Do not set a field name (`Field`) for this column.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/SelectionExamples.cs#checkbox)]

![A grid with a checkbox column at the start](../images/features/selection-checkbox.png)

- Clicking a row's checkbox toggles that row. Other rows stay as they are, whatever `SelectableRowsRangeMode` is.
- The header checkbox is checked when all rows are selected. When only some rows are selected, it shows a dash.
- Clicking the header checkbox deselects all rows when one or more rows are selected. When no row is selected, it selects all rows.

### Selecting from code

The selection operations are on `GridTable.Selection` and on the row (`Row`).

[!code-csharp[](../../../samples/Docs/En/Shared/Features/SelectionExamples.cs#code)]

| Member | Meaning |
|---|---|
| `Row.Select()`, `Selection.Select(row)` | Selects one row |
| `Row.Deselect()`, `Selection.Deselect(row)` | Deselects one row |
| `Row.ToggleSelect()`, `Selection.Toggle(row)` | Toggles one row |
| `Row.IsSelected` | Whether the row is selected |
| `Selection.SelectRows(rows)` | Selects several rows |
| `Selection.DeselectRows(rows)` | Deselects several rows |
| `Selection.SelectAll()` | Selects all rows (when filtered, only the remaining rows) |
| `Selection.DeselectAll()` | Deselects all rows |
| `Selection.SelectedRows` | The selected rows, in the order they were selected |
| `Selection.GetSelectedData()` | The data of the selected rows, in the order they were selected |
| `Selection.IsSelectable(row)` | Whether the row can be selected |

### Knowing when the selection changes

The `RowSelectionChanged` event is raised every time the selected rows change.
When `SelectRows` or `DeselectAll` changes several rows at once, the event is raised once.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/SelectionExamples.cs#event)]

This is the output of the two pieces of code above:

[!code-text[](output/selection-code.txt)]

| `RowSelectionChangedEventArgs` | Meaning |
|---|---|
| `Selected` | All rows selected now |
| `Added` | Rows selected by this change |
| `Removed` | Rows deselected by this change |

### Limiting how many rows and which rows

[!code-csharp[](../../../samples/Docs/En/Shared/Features/SelectionExamples.cs#options)]

This is the result of selecting the top 6 rows one by one with these settings.
"Peach" has 0 stock, so it cannot be selected. When the 4th row is selected, the first row is deselected.

[!code-text[](output/selection-options.txt)]

### Table settings

| `TableOptions` setting | Meaning | Default |
|---|---|---|
| `SelectableRows` | Whether rows can be selected | `false` |
| `SelectableRowsMax` | The maximum number of selected rows. `null` means no limit | `null` |
| `SelectableRowsRollingSelection` | When the limit is reached and another row is selected, whether to deselect the first selected row. If `false`, the new row is not selected | `true` |
| `SelectableRowsCheck` | A function that decides whether a row can be selected. Rows for which it returns `false` cannot be selected | None (all rows can be selected) |
| `SelectableRowsRangeMode` | How the mouse selects rows (`"drag"` or `"click"`) | `"drag"` |
| `SelectableRowsPersistence` | Whether to keep the selection of rows hidden by a filter. If `false`, hidden rows are deselected | `true` |

To change the color of selected rows, set `RowSelectedBackground` in `GridTable.Theme`.

## Notes

- When `SelectableRows` is `false`, calling `Select` from code does not select the row. No exception is thrown.
- Loading data again with `SetData` deselects all rows. `RowSelectionChanged` is raised at that time.
- Deleting a row also removes it from the selection.
- Clicking an editable cell selects the row and starts editing at the same time.
- Sorting does not change the selection. `SelectedRows` is in the order the rows were selected, not the order in the grid.
- If `SelectableRowsCheck` makes some rows unselectable, the header checkbox selects only the rows that can be selected.
  The header checkbox then shows a dash, not a check. Click it again to deselect the rows.
- Row selection and [Range selection](ranges.md) cannot be used together. While `SelectableRows` is `true`, range selection is off.
