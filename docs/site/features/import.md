# Import

## What you can do

Read CSV or JSON text and replace the table's data with it.

- When the first line of the CSV holds headers, the headers decide which column each value goes to.
- When the table's data is a class (for example `Product`), objects of the same class are made, and text is converted to the property types (numbers, dates).
- When the text cannot be read, the table's data is not changed, and an event tells you why.

Opening the file is done by your app's code. Gridulator takes the text you read.

## Minimal code

Pass CSV text to `Import` of `GridTable.Import`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ImportExamples.cs#csv)]

## Result

The table of 26 products is replaced by the 2 rows of the CSV.

![A table with the 2 rows imported from the CSV](../images/features/import-csv.png)

The data of the imported rows:

[!code-text[](output/import-csv.txt)]

- Enclose a value in `"` to put `,` or line breaks in it. Write a `"` inside a value as `""`.
- Columns that are not in the CSV (Category and Stock) keep the class's initial values (empty text or 0).
- The price `"150"` becomes a `decimal`, the type of the `Price` property. Text that cannot be converted (such as `"abc"` in a number column) is skipped, and that value keeps its initial value.

## Common settings

### Importing a file

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ImportExamples.cs#file)]

This is the result of reading a broken JSON file:

[!code-text[](output/import-file.txt)]

- To let the user choose a file, use the UI's "Open" dialog (`OpenFileDialog` in WPF and WinForms, `StorageProvider.OpenFilePickerAsync` in Avalonia).
- `Import` returns `true` when it replaced the table's data. When the text cannot be read, or the check function (`ImportDataValidator`, below) refuses it, it returns `false` and raises the `ImportError` event with the reason. The table's data is not changed then.
- After the data is replaced, the `Imported` event is raised. Its argument is the new data objects.

### Import arguments

| Argument | Meaning | Default |
|---|---|---|
| `content` | The text of the file | None |
| `format` | `"csv"` or `"json"`. Names added to `ImportModule.Importers` also work. Other names throw `ArgumentException` | `"csv"` |

### How the text is read

- **CSV:** values are separated by `,`, and rows by line breaks (CR, LF or CRLF). Every value is read as text. Empty lines and a BOM at the start are skipped.
- **JSON:** an array of objects (`[{"Code":"N-001"}, ...]`). The keys are the column field names. Numbers and true / false are read as JSON values. Text that is not an array cannot be read.
- **Which column a value goes to (CSV, and JSON arrays of arrays):**
  - When every value of the first line is the title (`Title`) of a column, the first line holds headers. Each value goes to the column its header names. Field names (`Field`) work the same way.
  - Otherwise, values go to the columns from left to right (hidden columns count too). The first line is skipped when its first value is the first column's title.
  - When `TableOptions.AutoColumns` is `true`, the first line gives the field names, and columns are made from it.
- When you have the values in arrays, pass them to `ImportArray`. They are read as CSV rows are.

### Fixing values and checking rows before importing

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ImportExamples.cs#options)]

[!code-text[](output/import-options.txt)]

| `TableOptions` setting | Meaning | Default |
|---|---|---|
| `ImportHeaderTransform` | A function that fixes CSV headers. Its arguments are the header and the whole header line. It returns the new header | None |
| `ImportValueTransform` | A function that fixes CSV values. Its arguments are the value and its whole row. It returns the new value | None |
| `ImportDataValidator` | A function that checks all rows (dictionaries of field names and values) before importing. Return `null` to import them, or text to refuse them with that reason | None |

`ImportHeaderTransform` and `ImportValueTransform` are not used for JSON arrays of objects.

## Notes

- Importing replaces the table's data (as `SetData` does). It cannot add to the current rows.
- In a table of dictionaries (not a class), CSV values stay text. To make them numbers or true / false, convert them with `ImportValueTransform`.
- Excel (xlsx) files cannot be read.
- Gridulator has no screen for choosing a file. Your app opens the file.
