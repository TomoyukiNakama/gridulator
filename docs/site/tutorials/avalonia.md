# Avalonia tutorial: show a product list

On this page, you put a Gridulator grid in an Avalonia app and show a list of products.
Then you add column settings, sorting and filtering, editing, and data binding, one step at a time.
Getting to the first screen takes about 15 minutes.

## What you can do

When you finish this tutorial, you will be able to:

- Show a collection of your own class as a grid
- Set the column titles, widths, text alignment and display format
- Sort by clicking a column header, and filter with an input box under the header
- Edit cells and check the values that are entered
- Show additions, removals and value changes in the collection in the grid right away

This is the finished screen.

![Product list with editing and data binding](../images/avalonia/tutorial-binding.png)

## Minimal code

### 1. Get ready

You need:

- .NET 10 SDK
- An Avalonia 12 app project (`net10.0`. Gridulator also has a build for `net8.0`)

The Avalonia version works on .NET 8 or later. It does not work on .NET Framework.
For .NET Framework apps, use the WinForms or WPF version.

Add the NuGet package `Gridulator.Avalonia` to your project.
Only preview versions are available for now, so `--prerelease` is needed.

```powershell
dotnet add package Gridulator.Avalonia --prerelease
```

In Visual Studio, turn on "Include prerelease" in the NuGet package manager and search for `Gridulator.Avalonia`.

You only need to add `Gridulator.Avalonia`.
`Gridulator.Core`, which does the grid's calculations, is installed with it.

### 2. Prepare the data to show

Create a class that represents a product.
It implements `INotifyPropertyChanged` so that it can tell the grid when a value changes.
This is used in step 7, "Bind to your data". If you only want to show the data, plain properties are fine.

[!code-csharp[](../../../samples/Docs/En/Shared/Product.cs#product)]

Create a container for the data you give to the window (a view model).
`ObservableCollection` is a collection that reports when items are added or removed.
`ProductCatalog.Create()` is a method that creates the example data. Replace it with your own data.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/ProductsViewModel.cs#viewmodel)]

### 3. Add the grid

Put a `GridControl` in the window and bind its `ItemsSource` to the product collection.
`GridControl` is Gridulator's control for Avalonia.
`xmlns:g="using:Gridulator.Avalonia"` maps the `g:` prefix to the namespace of the Gridulator controls.

[!code-xml[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/DisplayWindow.axaml#window)]

`x:DataType` is the type that the bindings use as their source.
The example project is set to check bindings at compile time (`AvaloniaUseCompiledBindingsByDefault`), so it is required.

In the code-behind, set the view model as the `DataContext`.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/DisplayWindow.axaml.cs#code)]

## Result

When you start the app, the products are shown in a grid.

![Product list with columns created automatically](../images/avalonia/tutorial-display.png)

No columns are specified.
In this case, columns are created automatically from the public properties of `Product`.
The headers are the property names, and the release date is shown in the raw date-time format (ISO 8601).
You fix this in the next step, "Set up the columns".

Even with many rows, the grid stays fast, because it only draws the rows you can see on the screen.

## Common settings

### 4. Set up the columns

To choose the columns yourself, call `Load` in the code-behind.
`Load` creates the grid's model (`GridTable`) and shows it in the control.
`GridTable` holds the column definitions, the data, and the sort and filter state.

In AXAML, give the control a name so that you can use it from code.

[!code-xml[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/ColumnsWindow.axaml#grid)]

Put settings for the whole grid in `TableOptions`, and settings for each column in `ColumnDefinition`.
In `new ColumnDefinition("Price", "Price")`, the first argument is the column title and the second is the name of the property that holds the value.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/ColumnsWindow.axaml.cs#columns)]

![Product list with column settings](../images/avalonia/tutorial-columns.png)

These are the settings used here.

| Setting | Meaning | Default |
|---|---|---|
| `TableOptions.Layout` | How column widths are decided. `FitColumns` stretches the columns to fill the grid's width | `FitData` (width fits the content) |
| `ColumnDefinition.Width` | Column width (pixels) | None (automatic) |
| `ColumnDefinition.HozAlign` | Text alignment in the cells | `Left` |
| `ColumnDefinition.Formatter` | Name of the display format | None (the value is shown as text) |
| `ColumnDefinition.FormatterParams` | Settings passed to the format | None |

Examples of formats:

- `money`: Shows a number with thousands separators. `symbol` sets the currency symbol, and `precision` sets the number of decimal places.
- `tickCross`: Shows true as a check mark. If you set `crossElement` to false, nothing is shown for false.
- `datetime`: Shows a date and time in the `outputFormat` format.

You can call `Load` and set `DataContext` in either order.
The data already in `ItemsSource` is also given to the newly created grid.

### 5. Sorting and filtering

Sorting works without any settings.

- Click a column header to sort by that column. Click it again to reverse the order.
- Hold down Shift and click another header to sort by more than one column.

To sort from the start, use `InitialSort`.
When you list more than one column, **columns listed later take priority**.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/SortFilterWindow.axaml.cs#initialsort)]

To show a filter input box under a column header, set `HeaderFilter` on the column.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/SortFilterWindow.axaml.cs#headerfilter)]

- `"input"`: A text box. Only rows that contain the typed text remain. Upper and lower case are not distinguished.
- `"list"`: You choose from the list of values in that column. Only rows with the chosen value remain.

The input box filter runs when typing stops for 300 milliseconds (`TableOptions.HeaderFilterLiveFilterDelay`).

You can also filter from code.
In the next example, one button shows "only products with stock greater than 0", and another button removes the filter.

[!code-xml[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/SortFilterWindow.axaml#layout)]

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/SortFilterWindow.axaml.cs#filter)]

`Grid.Table` is the grid created by `Load`.

- `SetFilter(field, comparison, value)` replaces any filter set from code before. Comparisons include `"="`, `"!="`, `"<"`, `"<="`, `">"`, `">="` and `"like"` (contains).
- `ClearFilter()` removes the filter set from code. The header input box filters stay. To remove both, use `ClearFilter(true)`.

The next image shows the list filtered to the "Fruit" category, sorted by category (ascending) and by price (highest first).

![Product list filtered by category](../images/avalonia/tutorial-sortfilter.png)

### 6. Editing

When you set `Editor` on a column, the cells in that column can be edited.
In `Validators`, write the rules for the values that can be entered.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/EditWindow.axaml.cs#editors)]

| `Editor` | How to edit |
|---|---|
| `"input"` | Type text |
| `"number"` | Type a number |
| `"list"` | Choose from a list. Write the values to choose from in `values` in `EditorParams` |
| `"tickCross"` | Click, or press Space, to switch between true and false |

Keyboard and mouse:

- Click an editable cell to start editing.
- You can also start editing by pressing F2 or typing a character while a cell is selected.
  However, typing a character does not start editing in `"list"` and `"tickCross"` columns.
- Press Enter to confirm, and Esc to cancel.
- Press Tab to confirm and move to the next editable cell on the right. Shift+Tab moves to the left.

Examples of `Validators`:

- `"required"`: Cannot be empty
- `"min:0"`: 0 or more
- `"integer"`: A whole number

If you try to confirm a value that breaks a rule, the editor does not close.
Enter a correct value, or press Esc to cancel.

You can get the result of an edit with events.
In this example, it is shown in the text at the bottom of the window.

[!code-xml[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/EditWindow.axaml#layout)]

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/EditWindow.axaml.cs#events)]

- `CellEdited`: Raised when an edit changes a value. The old value is `OldValue`, and the new value is `NewValue`.
- `ValidationFailed`: Raised when you try to confirm a value that breaks a `Validators` rule.

The next image shows a price cell being edited.

![Product list with a price being edited](../images/avalonia/tutorial-edit.png)

### 7. Bind to your data

The grid so far is already bound to the collection in `ItemsSource`.
No special settings are needed.

- When you add a product to the collection, a row is added to the grid. When you remove it, the row is removed too.
- When you change a product's property, that cell is redrawn.
- Values edited in the grid go into the products in the collection. Rows deleted in the grid are also removed from the collection.

In the next example, buttons change the collection and the products.

[!code-xml[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/BindingWindow.axaml#layout)]

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/BindingWindow.axaml.cs#changes)]

You can check with `CellEdited` that values edited in the grid go into the collection.
`e.Cell.Row.Data` is the row's product (`Product`) object itself.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Tutorial/BindingWindow.axaml.cs#writeback)]

The next image shows a product that was added and then had its price changed to 150 in the grid.
The values of the product in the collection are shown at the bottom of the window.

![Product list bound to the collection](../images/avalonia/tutorial-binding.png)

When you change data from another thread, these rules apply:

- **Changing a product's property** is fine from any thread. The grid redraws on the UI thread.
- **Adding, removing or reordering items in the collection** must be done on the UI thread.
  If you do it on another thread, an `InvalidOperationException` is thrown.
  The message tells you how to fix it ("Make the change on the UI thread").
  In Avalonia, use `Dispatcher.UIThread.Post` to make the change on the UI thread.

## Notes

- The NuGet package is a preview version. The public API may change between preview versions.
- The Avalonia version requires .NET 8 or later.
- Binding works with collections that report additions and removals (`INotifyCollectionChanged`), such as `ObservableCollection`, and with `BindingList`.
  With `List<T>` or arrays, items added or removed later do not appear in the grid (changes to item properties are shown).
- Value changes appear in the grid only for classes that implement `INotifyPropertyChanged`.
- When a product's values change, sorting and filtering are not run again. The row is redrawn where it is.
  To sort again, click a header, or set the sort again from code.
- While the grid is not in the window (for example, when you switch tabs), it does not follow changes to the collection.
  It applies them all at once when the grid is shown again.
- When columns are created automatically, dates and times are shown as they are (in ISO 8601 format). To make them easier to read, set up the column and use the `datetime` format.
- To turn off binding, set `TableOptions.ReactiveData` to false.

## Read next

- [Build a task tracker](tracker-display.md): a screen with three grids, connected to an SQLite database.
- [WPF tutorial](wpf.md)
- [WinForms tutorial](winforms.md)
- The [feature guide](../features/index.md) explains each feature.
