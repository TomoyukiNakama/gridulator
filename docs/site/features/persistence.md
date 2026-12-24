# Saving and restoring state

## What you can do

Turn the table state that the user changed into one string, and restore it later.
For example, you can save it when the app closes and show the table in the same state the next time it opens.

These parts of the state can be saved:

- Sort
- Filters (set from code) and header filters (the input boxes in the headers)
- Group-by fields
- Page size and current page
- Column order, widths, and visibility

Row data is not saved. Your app loads the data in its usual way.

Your app decides where to keep the saved string (a file, settings, a database and so on).

## Minimal code

`Save` of `GridTable.Persistence` turns the current state into a string.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/PersistenceExamples.cs#save)]

When you create the next table, put that string in `TableOptions.InitialState`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/PersistenceExamples.cs#initial)]

## Result

Before saving, the table was changed like this:

- Sorted by price, highest first
- Only rows with stock greater than 0
- The Code column hidden
- The Name column width set to 200

This is a new table created from the saved string. It opens in the same state.

![A table without the Code column, sorted by price from highest, with no rows that have 0 stock](../images/features/persistence-restore.png)

## Common settings

### Contents of the saved string

`Save` returns JSON text. Saving the state above gives the following (it is actually one line).

[!code-text[](output/persistence-save.txt)]

| Key | Contents |
|---|---|
| `version` | The version of the format (currently 1) |
| `sort` | The sort. Later entries have higher priority |
| `filter` | Filters set from code (field, comparison, value) |
| `headerFilter` | The values of the header filter boxes |
| `groupBy` | The group-by field names |
| `pageSize`, `page` | Page size and current page. Included even when pagination is not used |
| `columns` | In column order: field name, title, width, and whether it is visible |

Apps are not expected to edit the contents of this string. Pass the string made by `Save` as it is to `Restore` or `InitialState`.

### Saving to a file and reading it at the next start

[!code-csharp[](../../../samples/Docs/En/Shared/Features/PersistenceExamples.cs#file)]

To use it, call `GridState.Save` when the window closes, for example, and load it into `TableOptions` with `GridState.Load` when you create the table.
Save it in a per-user folder, such as under `Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)`.

[!code-text[](output/persistence-file.txt)]

### Restoring into a running table

To restore without recreating the table, use `Restore`.
The second argument of `Save` and `Restore` chooses which parts to handle.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/PersistenceExamples.cs#parts)]

[!code-text[](output/persistence-parts.txt)]

The first line is the string with only the sort saved.
`Restore` brought back only the sort; the filter was not restored (0 filters).

| `PersistenceParts` | Part |
|---|---|
| `Sort` | Sort |
| `Filter` | Filters set from code |
| `HeaderFilter` | Header filters |
| `Group` | Grouping |
| `Page` | Page size and current page |
| `Columns` | Column order, widths, and visibility |
| `All` (default) | All of the above |
| `None` | Nothing |

- Combine them with `|`, as in `PersistenceParts.Sort | PersistenceParts.Columns`.
- `Restore` changes only the parts that you chose in the argument and that are in the string. Everything else stays as it is.
- `InitialState` uses every part that is in the string.

### Columns after the app changes

If you change your app after saving and add or remove columns, the saved string still works.

- Columns that are not in the saved string (newly added columns) come after the saved columns.
- Columns that are in the saved string but no longer exist are ignored.
- Columns are identified by field name. Columns without a field name are identified by title.

| `TableOptions` setting | Meaning | Default |
|---|---|---|
| `InitialState` | A string saved with `Save`, used when the table is created | None |

## Notes

- If you pass a broken string, or one not made by `Save`, a `FormatException` is thrown.
  When it is in `InitialState`, it is thrown in `Load` (when the `GridTable` is created). When you read it from a file, catch the exception and create the table without the saved string.
- Column widths are saved as numbers, even widths that were set automatically. After restoring, columns are fixed at those widths.
- Filters set with a function (`SetFilter(function)`) and grouping by a function are not saved.
- Filter values are saved as JSON values (text, numbers, true / false, null). Dates become text.
- Row selection, scroll position, and values being edited are not saved.
- **If a column that was hidden at first (`ColumnDefinition.Visible = false`) is shown with `Column.Show()` and then saved, it is saved as hidden (this is a bug).**
- **If you call `Save` on a table that has never been drawn (such as a `GridTable` created without a control), column widths are saved as 0 (this is a bug).**
  When you restore with this string, the columns get the narrowest width. Save after the table has been shown.
  The widths of hidden columns can also be 0.
