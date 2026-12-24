# Clipboard

## What you can do

- Ctrl+C copies the selected rows, or the value of the selected cell.
- Ctrl+V pastes the clipboard text into the table.
  You can choose one of 4 ways: add as rows, overwrite the matching rows, replace everything, or write from the selected cell.
- You can copy and paste between the table and spreadsheet apps such as Excel. The text is tab-separated (TSV).
- From code, you can make the text to copy and paste text.

Copy and paste work without any settings.

## Minimal code

`ClipboardPasteAction` decides how pasting works.
The next example overwrites the rows that have the same code as the pasted rows.
The field that identifies a row is set with `Index` (see [Adding, deleting and updating rows](rows.md)).

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ClipboardExamples.cs#options)]

If you paste the following text into this table, the stock of P-001 becomes 77.

```text
Code	Stock
P-001	77
```

## Result

The next image shows the table after pasting 2 rows with the default `"insert"`.
The pasted rows go to the top of the table.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ClipboardExamples.cs#paste)]

![A table with New product A and New product B at the top](../images/features/clipboard-paste.png)

[!code-text[](output/clipboard-paste.txt)]

The data of the added rows is created with the same class as the current rows (here `Product`).
Text values are converted to the property type (`"120"` becomes the `decimal` 120).

## Common settings

### Keyboard

| Key | What it does |
|---|---|
| Ctrl+C (rows selected) | Copies the selected rows. The first line is the headers (`ClipboardCopyHeader`) |
| Ctrl+C (no rows selected, a cell selected) | Copies only that cell's value. No headers |
| Ctrl+C (nothing selected) | Copies the rows of `ClipboardCopyRowRange` |
| Ctrl+V | Pastes in the way set by `ClipboardPasteAction` |

Rows can be selected when `TableOptions.SelectableRows` is `true`.
When `TableOptions.Keybindings` is `false`, Ctrl+C and Ctrl+V do not work either.

### Paste actions

| `ClipboardPasteAction` | What it does |
|---|---|
| `"insert"` (default) | Adds the pasted rows at the top of the table |
| `"update"` | Finds table rows by the `Index` value of the pasted rows and overwrites their values. Rows that are not found are ignored |
| `"replace"` | Deletes all table rows and replaces them with the pasted rows |
| `"range"` | Writes into cells to the right and down, with the selected cell as the top-left |

With `"insert"`, `"update"` and `"replace"`, the first line of the pasted text decides which column each value belongs to.

1. If every value on the first line matches a column title (the first argument of `ColumnDefinition`), they are used as titles.
2. Otherwise, if every value matches a column field name, they are used as field names.
3. If neither, the first line is treated as data too, and the values are matched to the visible columns in order.

Here is a `"range"` example. It writes from the price cell of Apple.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ClipboardExamples.cs#range)]

![A table where the price and stock of Apple and Mandarin have been overwritten](../images/features/clipboard-range.png)

- Only the range of visible rows and columns is written. Anything outside is dropped. No rows are added.
- Values are converted to the type of the cell's current value. Values that cannot be converted skip that cell.
- When you paste with `"range"` from code, pass the top-left cell (`Cell`) as the second argument of `Paste`. Without it, nothing happens.

### Making the copy text from code

`CopyText` of `GridTable.Clipboard` returns the text to copy.
It does not put it on the system clipboard. To do that, use the UI's feature (`Clipboard.SetText` in WPF and WinForms).

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ClipboardExamples.cs#copy)]

[!code-text[](output/clipboard-copy.txt)]

| Method | Meaning |
|---|---|
| `CopyText()` | Returns the text to copy: the selected rows if any, otherwise the rows of `ClipboardCopyRowRange`. Raises the `Copied` event |
| `CopyText(range)` | Returns the text of the rows of the named range (table below). Raises the `Copied` event |
| `ToText(rows, includeHeader)` | Returns the text of the rows you pass. No event is raised |
| `Paste(text)` | Pastes the text in the way set by `ClipboardPasteAction` and returns the changed rows |
| `Paste(text, cell)` | With `"range"`, writes from that cell |

The names you can use for `ClipboardCopyRowRange`:

| Name | Rows copied |
|---|---|
| `"active"` (default) | Rows that pass the filter, in sorted order |
| `"visible"` | Rows in display order (with pagination, the current page; with grouping, the rows of open groups). Not only the rows you can see on screen |
| `"selected"` | Selected rows |
| `"all"` | All rows, in load order |

### Format of the copy text

- Columns are separated by tabs and rows by line breaks (`\n`). There is no line break after the last row.
- The columns copied are the visible columns that have a field name and whose `ColumnDefinition.Download` is `true`.
- The headers are the column titles (`Title`).
- Values are the values before the display format (`Formatter`) is applied. Dates look like `2020-02-17T00:00:00.0000000`.
  To change the format, use the column's `Accessor`. Its second argument `type` is `"clipboard"` for copying (see the example in [Export](export.md)).
- Values that contain a tab, a line break or `"` are enclosed in `"`, as Excel does.

### Events

| `GridTable.Clipboard` event | Raised when |
|---|---|
| `Copied` | Text is made with `CopyText`. The argument is the text. Not raised when Ctrl+C copies the value of one cell |
| `Pasted` | A paste changes rows. The argument is the list of changed rows |

### Table settings

| `TableOptions` setting | Meaning | Default |
|---|---|---|
| `Clipboard` | Whether to use Ctrl+C and Ctrl+V | `true` |
| `ClipboardPaste` | Whether to allow pasting. When `false`, Ctrl+V and `Paste` do nothing | `true` |
| `ClipboardCopyHeader` | Whether to put the headers on the first line when copying rows | `true` |
| `ClipboardCopyRowRange` | The rows to copy when no rows are selected | `"active"` |
| `ClipboardPasteAction` | How to paste | `"insert"` |
| `RowFactory` | A function that creates row data for `"insert"` and `"replace"`. If not set, an object of the same class as the current rows is created (a `Dictionary` if there is no parameterless constructor) | None |

## Notes

- With the default `"insert"`, pasting the value of one cell (text with no tabs or line breaks) does nothing.
  If you want to copy a cell value with Ctrl+C and paste it into another cell with Ctrl+V, set `ClipboardPasteAction = "range"`.
- `"update"` needs the `Index` field to be a column, and the pasted text must have that column too.
- `"replace"` replaces the table data in the same way as `SetData`.
  When the table is bound to a collection through `ItemsSource` or similar, the binding is broken. The collection's contents do not change.
- **`"insert"`, `"update"` and `"replace"` cannot read values enclosed in `"` correctly (this is a bug).**
  If you copy and paste rows whose values contain tabs or line breaks, a value is cut off with the `"` still in it, and the rest goes into the next column.
  `"range"` reads them correctly.
- `"insert"` adds at the top of the table regardless of `TableOptions.AddRowPos`.
- Selecting and copying a block of cells (a rectangular range) is not supported. You can copy rows or one cell.
- If you write a name that does not exist for `ClipboardCopyRowRange` or `ClipboardPasteAction`, no exception is thrown.
  `ClipboardCopyRowRange` works as `"active"`, and `ClipboardPasteAction` as `"insert"`.
