# Range selection

## What you can do

Select rectangular ranges of cells, as in a spreadsheet.

- Select a range by dragging the mouse, or with the Shift key and the arrow keys. Hold Ctrl to select more than one range.
- Copy the selected range with Ctrl+C and paste into a range with Ctrl+V. The Delete key can clear the values of a range.
- Make and read ranges from code. Events tell you when a range changes.

Range selection is off by default. Set `SelectableRange` to 1 or more to turn it on.

## Minimal code

[!code-csharp[](../../../samples/Docs/En/Shared/Features/RangeExamples.cs#basic)]

## Result

![A table with two selected ranges](../images/features/range-basic.png)

This picture shows the table after dragging from the name in row 2 to the price in row 4, then dragging over the stock of rows 6 and 7 with Ctrl held.

- Cells in a range change color, and a blue line goes around each range.
- The cell with the thick border is the **active cell**: the cell where the last selected range (the **active range**) was started. Enter and typing edit this cell.
- The headers of the columns a range covers change color.

## Common settings

### Selecting with the mouse and the keyboard

| Action | Result |
|---|---|
| Click a cell | The cell becomes the only range. Other ranges are removed |
| Drag | The range goes from the pressed cell to the cell under the pointer. Dragging past the edge of the table scrolls it |
| Shift+click | Extends the active range to the clicked cell |
| Ctrl+click, Ctrl+drag | Adds a range. The new range becomes the active range |
| Arrow keys | Move the active cell by one. The range becomes one cell |
| Shift+arrow keys | Extend (or shrink) the active range by one cell |
| Ctrl+arrow keys | Jump to the end of the run of filled cells. Next to an empty cell, jump to the next filled cell |
| Ctrl+Shift+arrow keys | Extend the range to where Ctrl+arrow would jump |
| Page Up / Page Down, Home / End | Move by one screen, or to the first or last column. Hold Shift to extend the range. Ctrl+Home / End go to the first or last row |
| Tab / Shift+Tab | Move to the cell on the right or left. Tab in the last column moves the focus out of the table |
| Enter, F2 | Start editing the active cell |

- Pressing Enter to commit an edit moves down. After typing along a row with Tab, Enter goes back to the column where you started pressing Tab, on the next row. Shift+Enter moves up.
- Committing an edit with Tab or the Up and Down keys moves the range that way. No new editor opens.

### Copy, paste and clear

[!code-csharp[](../../../samples/Docs/En/Shared/Features/RangeExamples.cs#paste)]

This is the table after selecting the stock of rows 2 to 5 and pasting "10":

![A table with 10 pasted into four stock cells](../images/features/range-paste.png)

[!code-text[](output/range-paste.txt)]

- **Ctrl+C:** Copies the active range as tab-separated text, without a header row. It can be pasted straight into a spreadsheet.
- **Ctrl+V:** Pastes into the active range.
  - When the range is one cell, the pasted table keeps its own size, with that cell at its top left.
  - When the range has two or more cells, the paste fills the range. A pasted table smaller than the range is repeated (a single value goes into every cell of the range).
  - Text is converted to the type of the cell's value (numbers, dates). Cells whose text cannot be converted keep their value.
- **Delete, Backspace:** When `SelectableRangeClearCells` is `true`, the values of the active range become `SelectableRangeClearCellsValue`.
- With `History` set to `true`, one undo (Ctrl+Z) restores a whole paste or clear.

### All settings

| `TableOptions` setting | Meaning | Default |
|---|---|---|
| `SelectableRange` | How many ranges can be selected at once. Past that number the oldest range is removed. `int.MaxValue` means no limit. `0` turns range selection off | `0` |
| `SelectableRangeClearCells` | Delete and Backspace clear the values of the active range | `false` |
| `SelectableRangeClearCellsValue` | The value written into cleared cells | `null` |
| `SelectableRangeInitializeDefault` | When data is loaded, the first cell becomes the range. When `false`, there is no range until the user selects one | `true` |

Change the range colors with `RangeBorder` (the border line), `RangeHeaderHighlightBackground` and `RangeHeaderHighlightText` (the headers of covered columns) in `GridTheme`. Cells in a range use `RowSelectedBackground`, the color of selected rows.

### Working with ranges from code

Range operations are in `GridTable.SelectRange`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/RangeExamples.cs#api)]

[!code-text[](output/range-api.txt)]

| `SelectRangeModule` member | Meaning |
|---|---|
| `Ranges` | The selected ranges, oldest first |
| `ActiveRange`, `ActiveCell` | The active range and the active cell |
| `AddRange(start, end)` | Adds a range and makes it the active range |
| `ResetRanges()` | Removes every range and makes the first cell the range |
| `GetRangesData()` | The values of every range |
| `GetRanges(cell)`, `GetRanges(row)`, `GetRanges(column)` | The ranges that cover a cell, row or column |
| `RangeAdded`, `RangeChanged`, `RangeRemoved` | Events for a new range, a range that moved or changed size, and a removed range |
| `RangeEdited` | Event raised when `SetData` or `Fill` changed values in a range |

The main members of a range (`CellRange`):

| `CellRange` member | Meaning |
|---|---|
| `Top`, `Bottom`, `Left`, `Right` | The positions of the range's edges, counted from 0 |
| `StartCell`, `EndCell` | The cell where the range was started, and the cell at the opposite corner |
| `GetCells()`, `GetRows()`, `GetColumns()`, `GetData()` | The cells, rows, columns and values of the range |
| `SetBounds(start, end)`, `SetStartBound`, `SetEndBound` | Move the range |
| `SetData(values)`, `Fill(value)` | Write values into the range. Cells that cannot be edited (such as columns without an `Editor`) are not changed |
| `ClearValues()` | Sets the values of the range to `SelectableRangeClearCellsValue` |
| `Remove()` | Removes the range |

## Notes

- Range selection and row selection (`SelectableRows`) cannot be used together. While `SelectableRows` is `true`, range selection is off.
- A range remembers row and column **positions**, not cells. When sorting or filtering changes the order of the rows, the range covers the cells of other rows at the same positions. Loading new data moves the range back to the first cell.
- Row positions follow the keyboard order: frozen rows first, then the rows of the current page. Group headers and calculation rows are not counted.
- With range selection, the focused cell (`FocusedCell`) is always the active cell. Setting `FocusedCell` from code makes that cell the only range.
- A Shift+click, a Ctrl+click and the end of a drag do not start editing.
- The Delete key (`ClearValues()`) and paste also change cells that cannot be edited. To change only editable cells, use `SetData` or `Fill` from code.
- Calling a method of a removed range (`IsRemoved` is `true`) throws `InvalidOperationException`.
- Selecting whole columns or rows by clicking their headers, and dragging the corner of a range to copy its values (a fill handle), are not supported yet.
