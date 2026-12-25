# Frozen rows

## What you can do

- Freeze rows at the top of the table. Frozen rows are drawn right below the column headers and stay there when the table scrolls vertically.
- Frozen rows still scroll horizontally with their columns, so each value stays under its column header.
- You can always show important rows, such as a total row in your data or items that need attention.

## Minimal code

Set `TableOptions.FrozenRows` to the number of rows to freeze.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FrozenRowsExamples.cs#basic)]

## Result

![A table of products. The rows P-001 and P-002 are frozen right below the column headers, with a line under them. The other rows are below them and there is a vertical scroll bar](../images/features/frozen-rows-basic.png)

The first two rows (P-001 and P-002) are frozen. There is a line under the frozen rows.
When you scroll down, these two rows do not move. The rows below the line scroll.

## Common settings

### Options

| Option | Meaning | Default |
|---|---|---|
| `FrozenRows` | Freezes this many rows from the top when data is loaded. `0` freezes none | `0` |
| `FrozenRowsFunction` | A function that gets a `Row` and returns `true` for rows to freeze | `null` |
| `FrozenRowsValues` | Freezes the rows whose `FrozenRowsField` value is in this list | `null` |
| `FrozenRowsField` | The field that is compared with `FrozenRowsValues` | `"id"` |

If you set more than one of `FrozenRows`, `FrozenRowsFunction` and `FrozenRowsValues`, a row is frozen when any of them selects it.

### Choosing rows with a function

`FrozenRowsFunction` is called for every row when data is loaded, and for each row added later.
This example freezes the products that are out of stock.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FrozenRowsExamples.cs#function)]

![A table of products. The five products with a stock of 0 (P-005, P-010, P-015, P-020 and P-025) are frozen below the column headers. The other products start from P-001 below them](../images/features/frozen-rows-function.png)

The frozen rows, from `table.FrozenRows.Rows`:

[!code-text[](output/frozen-rows-function.txt)]

### Choosing rows by a field value

With `FrozenRowsValues`, the rows whose `FrozenRowsField` value is in the list are frozen.
Like `FrozenRowsFunction`, the list is checked when data is loaded and when a row is added.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FrozenRowsExamples.cs#values)]

The frozen rows are in the order of the data, not in the order of the list:

[!code-text[](output/frozen-rows-values.txt)]

Numbers match when their values are equal, even if their types differ (for example `5` and `5L`).
A string does not match a number (`"5"` does not match `5`).

### Freezing from code

`Row.Freeze()` freezes a row, and `Row.Unfreeze()` returns it to the scrolling rows.
`Row.IsFrozen` tells whether a row is frozen.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FrozenRowsExamples.cs#freeze)]

[!code-text[](output/frozen-rows-freeze.txt)]

| Member | Meaning |
|---|---|
| `Row.Freeze()` | Freezes the row. It is added under the rows that are already frozen. Does nothing if the row is already frozen |
| `Row.Unfreeze()` | Returns the row to the scrolling rows, in its place by the current sort. Does nothing if the row is not frozen |
| `Row.IsFrozen` | `true` if the row is frozen |
| `GridTable.FrozenRows.Rows` | The frozen rows, from top to bottom |
| `GridTable.FrozenRows.HasFrozenRows` | `true` if at least one row is frozen |

### How frozen rows work with other features

- **Position**: frozen rows are below the column headers and below a calculation row at the top (see [Calculation rows](calculations.md)).
- **Sorting, filtering and pagination**: once a row is frozen, it stays at the top. Sorting does not move it, a filter does not hide it, and it is not counted on any page.
- **Calculations**: frozen rows are still included in column calculations, if they pass the filters.
- **Clicks and keys**: you can click, select and edit cells of frozen rows like other rows. The arrow keys move between the frozen rows and the scrolling rows.
- **Row order for ranges**: the arrow keys, Shift+click with `SelectableRowsRangeMode = "click"`, and pasting with `ClipboardPasteAction = "range"` all use the same order: the frozen rows from top to bottom, then the scrolling rows.
  For example, Shift+click from a frozen row to a scrolling row selects the frozen rows below the first one, and the scrolling rows down to the clicked row. A paste that starts in a frozen row continues into the scrolling rows.
- **Column widths**: when column widths fit the values, the values in frozen rows are measured too (see [Column width and layout](layout.md)).

## Notes

- `FrozenRows` (the number) is applied only when data is loaded (when the table is created, and by `SetData` and `ReplaceData`).
  It freezes the first rows in display order at that time: after sorting and filtering, on the current page. Rows added later are not frozen by it.
- When data is loaded again, all frozen rows are unfrozen. Then the options are applied to the new rows.
  Rows that you froze with `Row.Freeze()` are not frozen again.
- `table.GetRows(RowRange.Display)` does not include frozen rows.
- Frozen rows do not scroll vertically. If the frozen rows are taller than the table, the rows that do not fit are not shown, and there is no space left for the scrolling rows.
