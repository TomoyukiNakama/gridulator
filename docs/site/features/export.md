# Export

## What you can do

Turn the table's rows into CSV or JSON text.

- The rows exported are the rows after filtering and sorting. You can also pass only the rows you want.
- For each column, you can choose whether to export it and the shape of the exported value.

Gridulator only makes the text. Saving it to a file is done by your app's code.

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

### Per-column settings

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ExportExamples.cs#columns)]

[!code-text[](output/export-columns.txt)]

| `ColumnDefinition` setting | Meaning | Default |
|---|---|---|
| `Download` | Whether to export the column to CSV and JSON. `null`: export it when it is shown and has a field name. `true`: always export it, even when it is hidden. `false`: never export it. Clipboard copies also leave out `false` columns | `null` |
| `TitleDownload` | The header text of the column in CSV, used instead of `Title`. JSON keys stay the field names | `null` (use `Title`) |
| `Accessor` | A function that changes the exported value. Its third argument `type` is `"download"` for CSV and JSON, and `"clipboard"` for the clipboard | None |
| `AccessorParams` | Settings passed as the fourth argument of `Accessor` | None |

- Hidden columns (`Visible = false` or `Column.Hide()`) are not exported to CSV or JSON, unless the column has `Download = true`.
- Columns without a field name are not exported, unless the column has `Download = true`. Then CSV has an empty value for it and JSON has no key for it.
- `Download = true` does not add a hidden column to clipboard copies.
- Without an `Accessor`, dates are in the form `2020-02-17T00:00:00.0000000`. To use the same form as the table shows, turn them into text with an `Accessor`, as in the example above.

## Notes

- JSON (`ToJson`) exports the same columns as CSV. The keys are the field names, not the titles.
- Exporting to Excel (xlsx), PDF and HTML is not supported.
- Reading a file into the table (import) is not supported.
- The display format (`Formatter`) is not used for exporting. The shape of exported values is set with `Accessor`.

This is the result of exporting a table with the stock column set to `Download = false` and the price column set to `Visible = false`.

[!code-text[](output/export-json-columns.txt)]
