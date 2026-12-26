# Troubleshooting

Common problems, their causes and fixes.

## Nothing is shown

- **No table or data is given:** Placing the control alone shows nothing.
  Set a collection to `ItemsSource` (`DataSource` in WinForms), or pass table settings with `Load`. → [Tutorials](tutorials/wpf.md)
- **There are no columns:** If the `TableOptions` passed to `Load` has no `Columns` and `AutoColumns` is `false`, there are no columns.
  Write `Columns`, or set `AutoColumns = true`. → [Columns](features/columns.md)
- **You replaced the template in WPF:** The new template needs a `GridSurface` named `PART_Surface`. The table is drawn there. → [Appearance (themes)](features/theme.md)

## The height of the table is not decided (WPF and Avalonia)

Inside a `StackPanel`, a `ScrollViewer` or another place that does not limit the height, the table becomes 400 wide and 300 high.
The table scrolls by itself, so place it where its size is decided, such as a row of a `Grid` with a `*` height.

## Changing the collection does not change the table

- **You pass a `List<T>` or an array:** These do not report items being added or removed.
  Use `ObservableCollection<T>` (or `BindingList<T>` in WinForms), or change the rows with the table's `AddRow`, `DeleteRow` and so on. → [Data binding](features/binding.md)
- **`ReactiveData = false` is set:** Binding is turned off, so the table does not follow the collection.

## Changing a property does not change what is shown

If the item class does not implement `INotifyPropertyChanged`, the table does not know that a value changed.
Implement `INotifyPropertyChanged`, or change the value with `Update` of the table's row. → [Adding, deleting and updating rows](features/rows.md)

## The exception "The data shown in the grid was changed from a thread other than the UI thread." is thrown

Items were added to, removed from or replaced in the collection on a thread other than the UI thread.
Do these on the UI thread (for example `Dispatcher.Invoke` in WPF, `Control.Invoke` in WinForms, `Dispatcher.UIThread.Post` in Avalonia).
Changing property values of items is fine from any thread. → [Data binding](features/binding.md) ("Threading rules")

## The Avalonia version cannot be used in a .NET Framework project

The Avalonia version (`Gridulator.Avalonia`) runs only on .NET 8 and later. On .NET Framework 4.7.2 and later, use the WinForms or WPF version.

## Edited values do not reach the DataTable, or empty values are confusing

- For `ItemsSource` in WPF, pass `DataTable.DefaultView`, not the `DataTable`. For `DataSource` in WinForms, you can pass the `DataTable` as it is.
- A value that cannot be converted to the column type (`DataColumn.DataType`) cannot be committed. The editor stays open and `ValidationFailed` is raised.
- `DBNull` is treated as no value (null) and shown empty. When a value is cleared in the table, `DBNull` goes into the `DataTable`.

→ [Data binding](features/binding.md)

## A typed value is not committed

A value that cannot be converted to the type of the field (such as text for a number field), or that does not pass the validation (`Validators`), cannot be committed.
The editor stays open. Press Esc to stop editing and get the original value back. → [Validation](features/validation.md)
