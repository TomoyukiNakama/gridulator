# Adding, deleting and updating rows (from code)

## What you can do

Work with the table's rows from code.

- Add rows. You can add them at the end, at the start, or next to another row.
- Change row values, one row at a time or several at once. You can also update the rows that exist and add the rest in one call.
- Delete rows. You can also replace all the data or empty the table.
- Get rows and data. You can choose all rows, the rows after filtering, or the rows in display order.
- Scroll until an added row is visible.

You do this with the methods of the table (`GridTable`) that `Load` returns.
One row is a `Row`. `Row.Data` is that row's data itself (an object of your own class, or a `Dictionary`).

## Minimal code

First, choose the field that identifies a row with `Index`.
`Index` is the name of a field whose value only that row has. Here it is the product code (`Code`).

[!code-csharp[](../../../samples/Docs/En/Shared/Features/RowsExamples.cs#options)]

Add rows.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/RowsExamples.cs#add)]

- `top: true` adds at the start, `top: false` adds at the end. If you leave it out, `TableOptions.AddRowPos` decides.
- `AddData` keeps the order you pass the rows in, also with `top: true`. It returns the added rows in the same order.
- When you pass a row to `relativeTo`, the new row goes next to it. If it is added at the start (`top: true`, or no `top` and `AddRowPos` is `Top`), it goes before that row; otherwise after it.
- `GetRow(value)` returns the row whose `Index` field has that value. It returns `null` if there is none.

## Result

![A table with New product D, E and B at the top, and New product C after Mandarin](../images/features/rows-add.png)

The 2 rows added with `AddData` (New product D and E) are at the top, in the order they were passed.
New product C is right after Mandarin (P-002).
New product A is at the end, so it is not in this image.

## Common settings

### Changing values

[!code-csharp[](../../../samples/Docs/En/Shared/Features/RowsExamples.cs#update)]

[!code-text[](output/rows-update.txt)]

- Pass the values to change as a `Dictionary` of field names and values. Fields you do not pass are not changed.
- Values are converted to the property type before they are set. The text `"250"` in the example above becomes the `decimal` 250.
- `UpdateData` finds each row by the `Index` field (here `Code`) in each `Dictionary`.
  Ones that are not found are ignored. It returns the list of rows it changed.
- To change just one cell, you can also use `Cell.SetValue(value)` (`row.GetCell("Price")!.SetValue(500)`).

### Updating rows that exist and adding the rest

`UpdateOrAddData` works like `UpdateData`, but it adds the items that match no row as new rows.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/RowsExamples.cs#upsert)]

[!code-text[](output/rows-replace.txt)]

- It finds each row by the `Index` field, as `UpdateData` does. An item without the `Index` field is always added.
- A new row is created with the same class as the current rows (here `Product`), in the same way as `CreateDataObject`.
  Text values are converted to the property type (`"150"` becomes the `decimal` 150).
  A value that cannot be converted is skipped, and the property keeps the value a new object starts with.
  In a row that is updated, such a value throws an exception, as with `UpdateRow`.
- New rows go where `TableOptions.AddRowPos` says (the end by default).
  Each new row is added on its own. So with `AddRowPosition.Top`, the new rows are at the top in reverse order.
- It returns the updated and added rows, in the order of the items you pass.

### Deleting and replacing

[!code-csharp[](../../../samples/Docs/En/Shared/Features/RowsExamples.cs#delete)]

[!code-csharp[](../../../samples/Docs/En/Shared/Features/RowsExamples.cs#setdata)]

[!code-text[](output/rows-delete.txt)]

| Method | Meaning |
|---|---|
| `DeleteRow(row)`, `Row.Delete()` | Deletes one row |
| `SetData(data)` | Deletes all current rows and rebuilds the table from the data you pass. The table scrolls back to the top, and pagination goes back to page 1 |
| `ReplaceData(data)` | Same as `SetData`, but the scroll position and the current page stay where they are |
| `ClearData()` | Deletes all rows. While the table follows a collection that it can change, the collection is emptied (see below) |

`ReplaceData` is useful when you reload the data from time to time, for example from a database, and the user should not lose their place.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/RowsExamples.cs#replacedata)]

- With both `SetData` and `ReplaceData`, the current sort, filters and grouping apply to the new rows.
- Both create every row again. Rows are not matched by `Index`, so the row selection and the undo history are cleared.
  To keep the other rows, use `UpdateData` or `UpdateOrAddData`.
- If the current page no longer exists after `ReplaceData` (there are fewer rows), the last page is shown.
- With `TableOptions.AutoColumns = true`, `SetData` creates the columns when the table has none. `ReplaceData` never creates columns.

### Getting rows and data

[!code-csharp[](../../../samples/Docs/En/Shared/Features/RowsExamples.cs#get)]

[!code-text[](output/rows-get.txt)]

| Method or property | Returns |
|---|---|
| `GetRows(RowRange.All)` | All rows, in load order (added rows are at the position where they were added). This is also what you get with no argument |
| `GetRows(RowRange.Active)` | Rows that pass the filter, in sorted order |
| `GetRows(RowRange.Display)` | Rows in display order. With pagination, only the current page; with grouping, the rows of open groups |
| `GetData(activeOnly)` | The list of row data. With `activeOnly: true`, only the data that passes the filter, in sorted order |
| `GetDataCount(activeOnly)` | The number of rows. With `activeOnly: true`, the number of rows that pass the filter |
| `GetRow(value)` | The row whose `Index` field has that value, or `null` |
| `Row.Index` | The value of that row's `Index` field |
| `Row.Position` | The display order (from 1). 0 for rows that are not shown |
| `Row.GetValue(field)` | That row's value |

### Scrolling to an added row

Scrolling is done with a method of the control (`GridControl`), not the table.
It is written the same way in WinForms, WPF and Avalonia.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/RowsFeatureWindow.cs#scroll)]

| `ScrollPosition` | Where the row is shown |
|---|---|
| `Nearest` (default) | If it is not visible, scrolls as little as needed to show it |
| `Top` | At the top |
| `Center` | In the middle |
| `Bottom` | At the bottom |

If you pass a row that is not shown, such as a row removed by the filter or a row on another page, nothing happens.

### Events that report row changes

[!code-csharp[](../../../samples/Docs/En/Shared/Features/RowsExamples.cs#events)]

This is the output after adding a row, changing its value and deleting it.

[!code-text[](output/rows-events.txt)]

| Event | Raised when |
|---|---|
| `RowAdded` | A row is added (`AddRow`, `AddData`, `UpdateOrAddData`, paste, an add to the collection) |
| `RowUpdated` | Values are changed with `UpdateRow`, `UpdateData`, `UpdateOrAddData` or `Row.Update`. Also raised when an item value in a bound collection changes |
| `RowDeleted` | A row is deleted |
| `DataChanged` | The data changes in any way (load, add, update, delete, edit) |
| `DataLoaded` | Data is loaded with `SetData`, `ReplaceData` or `ClearData` |
| `CellValueChanged` | A cell value changes through `Cell.SetValue`, editing, or a range paste (`ClipboardPasteAction = "range"`). Not raised by `UpdateRow` |

### Changes in a bound collection

When you pass an `ObservableCollection` or similar to `ItemsSource` (`DataSource` in WinForms) or `TableOptions.Data`,
the results of `AddRow` and `DeleteRow` also go into the collection.
`UpdateRow` values go directly into the item objects.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/RowsExamples.cs#writeback)]

[!code-text[](output/rows-writeback.txt)]

`SetData` and `ReplaceData` do not change the collection.
The table switches to the new data and stops following the previous collection.
If the new data is an `ObservableCollection` or similar, the table follows that one from then on.
`ClearData` empties the collection and keeps following it, if the table can change it (an `ObservableCollection`, `BindingList` or `DataView` that is not read-only).
Rows added by `UpdateOrAddData` go into the collection, as with `AddRow`.
For details, see [Data binding](binding.md).

### Table settings

| `TableOptions` setting | Meaning | Default |
|---|---|---|
| `Index` | The name of the field that identifies a row. Used by `GetRow`, `UpdateData`, `UpdateOrAddData` and the `"update"` paste action | `"id"` |
| `AddRowPos` | Where rows are added when you leave out `top` (`AddRowPosition.Bottom` or `Top`). Also used by `UpdateOrAddData` and paste | `AddRowPosition.Bottom` |

## Notes

- The default `Index` is `"id"`. If your data has no field named `id`, set `Index`.
  If you do not, every row's `Index` is `null`, and `GetRow` and `UpdateData` cannot find rows.
  `GetRow(null)` always returns `null`.
- `GetRows()` returns a copy of the list for every `RowRange`. You can delete rows while you loop over it with `foreach`.
- When the table is sorted or filtered, added rows also follow that sort and filter.
  Adding with `top: true` does not always put the row at the top of the screen.
- Changing values with `UpdateRow`, `UpdateData` or `UpdateOrAddData` does not run the sort and filter again.
