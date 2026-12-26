# How-to

Short answers to common "I want to..." questions. See the feature guide page at the end of each item for details.

In the code, `table` is the table (`GridTable`). You get it from the control's `Load` method or its `Table` property.
`grid` and `_grid` are the control on the screen (`GridControl`).
The example data is a list of products (`Product`: Code, Name, Category, Price, Stock, Discontinued, ReleaseDate).

## Add a row and scroll to it

[!code-csharp[](../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/RowsFeatureWindow.cs#scroll)]

This is the WPF example. WinForms and Avalonia use the same code. → [Adding, deleting and updating rows](features/rows.md)

## Get the data of the selected rows

[!code-csharp[](../../samples/Docs/En/Shared/Features/HowToExamples.cs#selected)]

→ [Row selection](features/selection.md)

## Delete the selected rows

[!code-csharp[](../../samples/Docs/En/Shared/Features/HowToExamples.cs#delete-selected)]

When a collection is passed to `ItemsSource` (`DataSource` in WinForms), the items are removed from the collection too. → [Adding, deleting and updating rows](features/rows.md)

## Show amounts as "¥1,234"

[!code-csharp[](../../samples/Docs/En/Shared/Features/HowToExamples.cs#yen)]

→ [Formatters](features/formatters.md)

## Change the text color by a condition

[!code-csharp[](../../samples/Docs/En/Shared/Features/HowToExamples.cs#color)]

→ [Formatters](features/formatters.md) ("Writing your own formatter")

## Make some columns editable, or stop editing on some rows

[!code-csharp[](../../samples/Docs/En/Shared/Features/HowToExamples.cs#editable)]

→ [Editing](features/editing.md) ("Decide whether a cell can be edited")

## Accept only integers of 0 or more

[!code-csharp[](../../samples/Docs/En/Shared/Features/HowToExamples.cs#validate)]

→ [Validation](features/validation.md)

## Show the number of rows after filtering

[!code-csharp[](../../samples/Docs/En/Shared/Features/HowToExamples.cs#count)]

Pass something that shows the text, such as in a status bar, as `show`. → [Filtering](features/filtering.md)

## Restore the column order, widths and sorting at the next start

[!code-csharp[](../../samples/Docs/En/Shared/Features/HowToExamples.cs#persist)]

→ [Saving and restoring state](features/persistence.md)

## Show and edit a DataTable

[!code-csharp[](../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/BindingFeatureWindow.cs#datatable)]

This is the WPF example. In WinForms, you can pass the `DataTable` itself to `DataSource`. → [Data binding](features/binding.md)

## Show data loaded on another thread

[!code-csharp[](../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/BindingFeatureWindow.cs#thread)]

This is the WPF example. Add and remove items of the collection on the UI thread. → [Data binding](features/binding.md) ("Threading rules")

## Hide a column at first and show it later

[!code-csharp[](../../samples/Docs/En/Shared/Features/HowToExamples.cs#hidden)]

→ [Columns](features/columns.md)

## Open a details window on a double click

[!code-csharp[](../../samples/Docs/En/Shared/Features/HowToExamples.cs#double-click)]

Pass something that opens the details window as `open`. → [Events (clicks and more)](features/events.md)

## Show a total row

[!code-csharp[](../../samples/Docs/En/Shared/Features/HowToExamples.cs#total)]

→ [Column calculations](features/calculations.md)
