# Export

## What you can do

Turn the table's rows into CSV, JSON, JSON Lines or HTML text, or into an Excel (xlsx) file.

- The rows exported are the rows after filtering and sorting. You can also pass only the rows you want.
- For each column, you can choose whether to export it and the shape of the exported value.
- You can also get the rows to export, with header, group and calculation rows. Use them to write formats Gridulator does not write, such as PDF, in your app.

Gridulator only makes the text or the bytes. Saving them to a file is done by your app's code.

## Minimal code

`ToCsv` of `GridTable.Export` makes the CSV text.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ExportExamples.cs#csv)]

## Result

This table (filtered to snacks only and sorted by price, highest first) is exported.

![A table with the 5 snack rows sorted by price, highest first](../images/features/export-csv.png)

The exported CSV:

[!code-text[](output/export-csv.txt)]

- The first line is the column titles.
- Every value is enclosed in `"`. A `"` inside a value becomes `""`.
- Rows are separated by line breaks (`\n`). There is no line break after the last row.
- Values are the values before the display format (`Formatter`) is applied. For example, even if the price column uses the `money` formatter, it is exported as `360`, not as formatted text such as `¥360`.

## Common settings

### Saving to a file

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ExportExamples.cs#file)]

[!code-text[](output/export-file.txt)]

With `bom: true`, a BOM (`EF BB BF`, a mark that says the text is UTF-8) is added at the start of the text.
Then non-ASCII text (such as accented letters or Japanese) in the CSV is not garbled when you open it in Excel.

Your app decides where to save it.
To let the user choose, use the UI's "Save as" dialog (`SaveFileDialog` in WPF and WinForms, `StorageProvider.SaveFilePickerAsync` in Avalonia).

### ToCsv arguments

| Argument | Meaning | Default |
|---|---|---|
| `rows` | The rows to export | `null` (the rows that pass the filter, in sorted order) |
| `delimiter` | The value separator. Use `"\t"` for tab-separated | `","` |
| `bom` | Whether to add a BOM at the start | `false` |

### JSON

`ToJson` makes the text of a JSON array.
Each row becomes one object, and the keys are the column field names.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ExportExamples.cs#json)]

[!code-text[](output/export-json.txt)]

| Argument | Meaning | Default |
|---|---|---|
| `rows` | The rows to export | `null` (the rows that pass the filter, in sorted order) |
| `indent` | Whether to add line breaks and indentation (tabs) for readability. When `false`, it is written on one line | `true` |

Numbers and true / false become JSON numbers and booleans. Dates become text (in the form `"2020-02-17T00:00:00.0000000"`).

### JSON Lines

`ToJsonLines` writes one JSON object per line (the JSON Lines format).
The columns and keys are the same as for `ToJson`. The `rows` argument is also the same as for `ToJson`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ExportExamples.cs#jsonl)]

[!code-text[](output/export-jsonl.txt)]

### Excel (xlsx)

`ToXlsx` makes the content (bytes) of an Excel file.
No other library is needed.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ExportExamples.cs#xlsx)]

[!code-text[](output/export-xlsx.txt)]

- Values keep their type. Numbers are numbers, `true` / `false` are Excel TRUE / FALSE, and dates and times are Excel dates. Other values are text.
- The first line is the column titles. With column groups (see [Columns](columns.md)), there are two or more header lines, and the group titles are merged cells.
- When rows are grouped, the group header rows are written too. Calculation rows (see [Calculations](calculations.md)) are written too.
- The column widths follow the table's column widths.
- The display format (`Formatter`) is not used. No colors or borders are set. Only the date number format is set.
- When you save to a `Stream` (for example from Avalonia's `StorageProvider`), `WriteXlsx(stream)` writes to it directly. It does not close the stream.

| Argument | Meaning | Default |
|---|---|---|
| `options` | Which rows to export and what to include (`ExportOptions`, below) | `null` (all defaults) |
| `sheetName` | The sheet name: 1 to 31 characters, without `: \ / ? * [ ]`. Other names throw `ArgumentException` | `"Sheet1"` |

### HTML

`ToHtml` makes the text of an HTML `<table>`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ExportExamples.cs#html)]

[!code-text[](output/export-html.txt)]

- Cells hold the text as the table shows it (with the display format applied). `<` and `&` become `&lt;` and `&amp;`.
- To write the values before formatting, pass `new ExportOptions { FormatCells = false }`.
- Column groups use `colspan` and `rowspan`. Group header rows and calculation rows are written too.
- No styles (colors or borders) are written. Rows have the class `tabulator-print-table-row` (group rows `tabulator-print-table-group`, calculation rows `tabulator-print-table-calcs`), so a style sheet can set the look.
- Only the `<table>` is returned. To make a file, add `<html>` and `<meta charset="utf-8">` in your app.

### The rows to export (for PDF and other formats)

`GetExportList` returns the same rows and cells that the xlsx and HTML exports write.
For formats Gridulator does not write, such as PDF, pass them to a library of your choice.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ExportExamples.cs#list)]

[!code-text[](output/export-list.txt)]

An `ExportRow` is one row.

| Property | Meaning |
|---|---|
| `Kind` | The kind of row: `Header`, `Group` (a group header), `Calc` (calculations) or `Row` (data) |
| `Cells` | The cells. There is one slot per column, and slot `i` is column `i`. A slot covered by a cell that spans over it is `null` |
| `Source` | The table row it comes from (`Row`, `GroupRow` or `CalcRow`). `null` for header rows |
| `Indent` | The depth: the group level for group rows, the tree level for data rows, otherwise 0 |

An `ExportCell` is one cell.

| Property | Meaning |
|---|---|
| `Value` | The value: the title for headers, the group value for groups, the result for calculations, and for data the value after the `Accessor` (with `type` `"download"`) |
| `Text` | The text as the table shows it: data with the column's formatter, calculations with the calculation formatter |
| `Column` | The column. `null` for the cell of a group row |
| `ColumnSpan` / `RowSpan` | How many cells it spans across and down. Column group titles and group rows span 2 or more |

### ExportOptions

Settings for `GetExportList`, `ToHtml` and `ToXlsx`.

| Setting | Meaning | Default |
|---|---|---|
| `Range` | The rows to export: `Active` (rows that pass the filter, on every page), `Display` (the rows of the current page), `Selected` (the selected rows), `All` (every row, filtered or not) or `Range` (the rows and columns of the active range of [range selection](ranges.md)) | `Active` |
| `RowHeaders` | Include the row header column (`TableOptions.RowHeader`). Like other columns, it is exported only when it has a `Field` or its `Download` is `true` | `true` |
| `ColumnHeaders` | Include the header rows | `true` |
| `ColumnGroups` | Include the column group titles. When `false`, there is one line of column titles | `true` |
| `RowGroups` | Include the group header rows | `true` |
| `ColumnCalcs` | Include the calculation rows | `true` |
| `DataTree` | Include tree children. When `false`, only top-level rows | `true` |
| `FormatCells` | In `ToHtml`, write the formatted text. When `false`, write the values | `true` |

- With `Active` and `Display`, rows inside collapsed groups are not exported, as on screen.
- Frozen rows (see [Frozen rows](frozen-rows.md)) are exported first.

### Per-column settings

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ExportExamples.cs#columns)]

[!code-text[](output/export-columns.txt)]

| `ColumnDefinition` setting | Meaning | Default |
|---|---|---|
| `Download` | Whether to export the column (to CSV, JSON, xlsx and HTML). `null`: export it when it is shown and has a field name. `true`: always export it, even when it is hidden. `false`: never export it. Clipboard copies also leave out `false` columns | `null` |
| `TitleDownload` | The header text of the column in CSV, used instead of `Title`. JSON keys stay the field names | `null` (use `Title`) |
| `Accessor` | A function that changes the exported value. Its third argument `type` is `"download"` for exports, and `"clipboard"` for the clipboard | None |
| `AccessorParams` | Settings passed as the fourth argument of `Accessor` | None |

- Hidden columns (`Visible = false` or `Column.Hide()`) are not exported to CSV or JSON, unless the column has `Download = true`.
- Columns without a field name are not exported, unless the column has `Download = true`. Then CSV has an empty value for it and JSON has no key for it.
- `Download = true` does not add a hidden column to clipboard copies.
- Without an `Accessor`, dates are in the form `2020-02-17T00:00:00.0000000`. To use the same form as the table shows, turn them into text with an `Accessor`, as in the example above.

## Notes

- JSON (`ToJson`) exports the same columns as CSV. The keys are the field names, not the titles.
- Gridulator does not write PDF. Pass the result of `GetExportList` to a PDF library.
- CSV, JSON and JSON Lines hold only data rows. Group header rows and calculation rows are not written.
- The display format (`Formatter`) is used only by the HTML export. The shape of values in CSV, JSON and xlsx is set with `Accessor`.
- To read a file into the table, see [Import](import.md).

This is the result of exporting a table with the stock column set to `Download = false` and the price column set to `Visible = false`.

[!code-text[](output/export-json-columns.txt)]
