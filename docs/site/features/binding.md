# Data binding

## What you can do

Keep the collection you pass to the table and the table's contents in sync.

- When you add or remove items in the collection, rows are added to or removed from the table.
- When you change a property of an item, that row is redrawn.
- Values edited in the table go into the collection's items. Rows added and deleted in the table are also reflected in the collection.

This works without any settings (`TableOptions.ReactiveData` is `true` by default).
It works with collections that report their changes.

| What you pass | Follows adds, removes, etc. | Follows changes to item values | Writes table adds and deletes back |
|---|---|---|---|
| `ObservableCollection<T>` | Yes | Yes, if the items implement `INotifyPropertyChanged` | Yes |
| `BindingList<T>` | Yes | Yes, if the items implement `INotifyPropertyChanged` | Yes |
| `DataView` (`DataTable.DefaultView`) | Yes | Yes | Yes |
| `List<T>`, arrays | No | Yes, if the items implement `INotifyPropertyChanged` | No |

`INotifyPropertyChanged` is an interface that reports that a property value has changed.
The `Product` class in the tutorial implements it.

This page goes into more detail than step 7, "Bind to your data", of the tutorials.

## Minimal code

How you pass the data depends on the UI.

### WPF

Bind a collection to the `ItemsSource` of `GridControl`.

[!code-xml[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Tutorial/DisplayWindow.xaml#window)]

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Tutorial/ProductsViewModel.cs#viewmodel)]

You can also set it in code.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/BindingFeatureWindow.cs#code)]

### WinForms

Set it to the `DataSource` of `GridControl`.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.WinForms/Features/BindingFeatureForm.cs#bindinglist)]

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.WinForms/Features/BindingFeatureForm.cs#code)]

### Avalonia

Bind a collection to the `ItemsSource` of `GridControl`.

[!code-xml[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/DisplayWindow.axaml#window)]

You can also set it in code.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Features/BindingFeatureWindow.cs#code)]

### Columns and Load

The examples above do not specify columns, so columns are created automatically from the items' public properties.
To choose the columns, pass `TableOptions` to `Load`.
The data in `ItemsSource` (`DataSource` in WinForms) is also passed to the table that `Load` creates.
`Load` and `ItemsSource` can be set in either order.

## Result

The next example changes the collection after the table is created.
Here the collection is passed directly to `TableOptions.Data`, without `ItemsSource`.
This works in the same way.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/BindingExamples.cs#data)]

[!code-csharp[](../../../samples/Docs/En/Shared/Features/BindingExamples.cs#changes)]

![A table that shows the collection changes. A new product is at the top, Mandarin is gone, and the price of Apple is 9800](../images/features/binding-data.png)

## Common settings

### What is reflected in the table

These changes to the collection are reflected in the table.

| Change to the collection | What the table does |
|---|---|
| Add (`Add`, `Insert`) | Adds a row at the same position as in the collection |
| Remove (`Remove`, `RemoveAt`) | Deletes that item's row |
| Move (`Move`) | Moves the row to the same position |
| Replace (`collection[i] = newItem`) | Deletes the old row and adds a new row |
| Bulk change (`Clear` and other Reset notifications) | Matches the current contents of the collection. Rows for items that remain are kept as they are |
| Change to an item property | Redraws that row. Column calculations are also recalculated |

- Rows are identified by the item object itself. Two different objects are different rows, even if their values are the same.
- Adding or moving items does not change the selection of the remaining rows.
- The current sort and filter also apply to added rows.
- When an item's **values** change, the sort and filter are not run again. The row is redrawn where it is.
- When an item's value changes, the `GridTable.RowUpdated` event is raised.

When you change the collection several times in a row on the UI thread, the table sorts and filters only once, when the UI thread is idle.
Adding many items in a loop does not slow things down.
If you read from the table in the meantime (with `GetRows`, `GetData` and so on), it applies the pending changes first and then returns.

### What is written back

These operations in the table are also reflected in the collection.

| Operation in the table | What happens in the collection |
|---|---|
| Cell edits, `UpdateRow`, paste | The value goes into the item's property |
| `AddRow`, `AddData`, pasting rows | Adds an item, at the position that matches the order of the table rows |
| `DeleteRow` | Removes the item |
| `ClearData` | Removes all items (see [Replacing the data from code](#replacing-the-data-from-code)) |
| Paste with `ClipboardPasteAction = "replace"` | Removes all items and adds the pasted rows |
| Undo and redo (`History`) | Reflected in the same way as the operations above |

Cell values are written directly to the item object.
So cell edits go into the item whatever collection you passed (even `List<T>`).

You can pass `AddRow` data of a different type from the collection's items (for example, a `Dictionary` for a collection of `Product`).
In that case the row is added only to the table, not to the collection.

### Replacing the data from code

The table has methods that replace all of its rows: `SetData`, `ReplaceData` and `ClearData`.
While the table follows a collection, they work as follows.

| Method | The collection | What the table follows afterwards | `ItemsSource` (`DataSource` in WinForms) |
|---|---|---|---|
| `SetData(newData)`, `ReplaceData(newData)` | Not changed | `newData` | Changes to `newData` |
| `ClearData()` | Emptied | The same collection | Does not change |
| Paste with `ClipboardPasteAction = "replace"` | Emptied, then the pasted rows are added | The same collection | Does not change |

- `ClearData` and the `"replace"` paste change the collection only when the table can change it: an `ObservableCollection`, `BindingList`, `BindingSource` or `DataView` that is not read-only, with `ReactiveData` on.
  For any other data (for example, `List<T>`, an array or a `ReadOnlyObservableCollection`), the collection is not changed. The table lets go of it, as with `SetData(null)` (or `SetData` with the pasted rows), and `ItemsSource` changes to match.
- `ItemsSource` always names the data that the table shows.
  In WPF and Avalonia it is changed with `SetCurrentValue`, so a binding on `ItemsSource` stays in place.
  When the view model's property later gets a new collection, the table shows that collection again.
- `ItemsSource` changes only when you set `ItemsSource` yourself. If you only use `Table` (or `Load`), `ItemsSource` stays `null`.
- To show different data and keep the view model in step, change the view model's collection (or its property), not the table.


Pass a `DataTable` through a `DataView`.

- For `ItemsSource` in WPF, pass `DataTable.DefaultView`. `ItemsSource` is of type `IEnumerable`, so you cannot pass the `DataTable` itself.
- For `DataSource` in WinForms, you can pass the `DataTable` as it is (it uses `DefaultView` internally).
- What happens when you pass a `DataView` in Avalonia has not been checked yet.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/BindingFeatureWindow.cs#datatable)]

- When you do not specify columns, columns are created from the `DataTable` columns. This works even with 0 rows.
- Empty values (`DBNull`) are treated as no value (null) in the table. They are shown as empty.
- When you clear a value in the table, `DBNull` goes into the `DataTable`.
- Values entered in the table are converted to the column type before they go into the `DataTable` (for example, the text `"7"` in an `int` column becomes `7`).
- When you add a row in the table, it creates a row in the `DataTable` with `DataView.AddNew` and copies the values. After that, the table row's data (`Row.Data`) is the new `DataRowView`.

In WinForms, you can also pass it through a `BindingSource`.
The result filtered with the `BindingSource`'s `Filter` is shown in the table.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.WinForms/Features/BindingFeatureForm.cs#bindingsource)]

### Threading rules

When you change data from another thread, these rules apply.

- **Changes to item properties** can be made from any thread.
  The table collects the changes and redraws each row once on the UI thread.
- **Adding, removing, moving and replacing items in the collection** must be done on the UI thread.
  If you do it on another thread, that code gets an `InvalidOperationException`.
  The message starts with "The data shown in the grid was changed from a thread other than the UI thread." It then names the method to use in each UI (WPF: `Dispatcher.Invoke`, WinForms: `Control.Invoke`, Avalonia: `Dispatcher.UIThread.Post`).
  After the exception, the table matches the current contents of the collection again on the UI thread.

Do slow loading on another thread, and add to the collection after you are back on the UI thread.
After `await` you are back on the UI thread, so you can add directly.
When adding from code on another thread, hand the work to the UI thread.

WPF (`Dispatcher.Invoke`):

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/BindingFeatureWindow.cs#thread)]

WinForms (`Control.Invoke`):

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.WinForms/Features/BindingFeatureForm.cs#thread)]

Avalonia (`Dispatcher.UIThread.Post`):

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Features/BindingFeatureWindow.cs#thread)]

### While off screen

- **WPF**: While the `GridControl` is out of the window (after `Unloaded`, for example when you switch tabs), it does not follow changes to the collection.
  When it is shown again (`Loaded`), it matches the current contents of the collection.
- **Avalonia**: While it is out of the visual tree, it does not follow changes either. It matches again when it is reattached.
- **WinForms**: It keeps following until you replace the table or `Dispose` the control.

While it is not following, the table has no handlers registered on the collection or the items.
So a long-lived collection does not keep an off-screen table in memory.

### Turning binding off

Set `ReactiveData` to `false` to turn it off.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/BindingExamples.cs#off)]

- Adding items to the collection does not show them in the table.
- Adding or deleting rows in the table does not change the collection.
- Cell values are read from the item objects, so when you change an item's value, the new value appears the next time the table is redrawn. It is not redrawn right away.

This is the output after adding 1 item to the collection and then deleting 1 row in the table.

[!code-text[](output/binding-reactive-off.txt)]

| `TableOptions` setting | Meaning | Default |
|---|---|---|
| `ReactiveData` | Whether to keep the collection and table in sync | `true` |
| `Data` | The data to show. If `ItemsSource` (`DataSource` in WinForms) is set, that is used instead | None |

## Notes

- Always add to and remove from the collection on the UI thread. Doing it on another thread throws an exception.
- When item values change, the sort and filter are not run again. To re-sort, set the sort again from code.
- `List<T>` and arrays stay as they were when the table was created. Items added later do not appear in the table.
- When you call `SetData` or `ReplaceData` from code, the table switches to the new data and stops following the previous collection. `ItemsSource` (`DataSource` in WinForms) changes to the new data.
  `ClearData` empties a collection that the table can change, and keeps following it.
  (See [Replacing the data from code](#replacing-the-data-from-code) and [Adding, deleting and updating rows](rows.md).)
- When you set another collection to `ItemsSource` (`DataSource` in WinForms), the table switches to that collection.
- Changes to item values appear in the table only for classes that implement `INotifyPropertyChanged` (or for `DataView`).
- If you set something to the WinForms `DataSource` that is neither a list nor a list source (`IListSource`), an `ArgumentException` is thrown.
