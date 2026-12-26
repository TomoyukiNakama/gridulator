# Feature guide

The feature guide explains the features of Gridulator, one feature per page.
If you are new to Gridulator, read the tutorial for your UI first ([WinForms](../tutorials/winforms.md), [WPF](../tutorials/wpf.md), [Avalonia](../tutorials/avalonia.md)).

## Pages

### Columns and display

- [Column definitions](columns.md)
- [Column width and layout](layout.md)
- [Frozen columns](frozen.md)
- [Formatters](formatters.md)
- [Tooltips](tooltips.md)

### Sorting, filtering and editing

- [Sorting](sorting.md)
- [Filtering](filtering.md)
- [Editing](editing.md)
- [Validation](validation.md)
- [Undo and redo](history.md)

### Working with rows

- [Row selection](selection.md)
- [Range selection](ranges.md)
- [Grouping](grouping.md)
- [Calculation rows](calculations.md)
- [Pagination](pagination.md)
- [Data tree](data-tree.md)
- [Frozen rows](frozen-rows.md)

### Data

- [Data binding](binding.md)
- [Adding, deleting and updating rows](rows.md)
- [Moving rows](move-rows.md)
- [Clipboard](clipboard.md)
- [Export](export.md)
- [Import](import.md)
- [Saving and restoring state](persistence.md)

### Appearance and more

- [Theme](theme.md)
- [Localization](localization.md)
- [Events (clicks and more)](events.md)
- [Menus and popups](menus.md)

## How to read the examples

Most examples only create the table settings (`TableOptions`).
You pass the settings to the control's `Load` to create the table.
`Load` returns the table itself (`GridTable`). You sort, filter and do other operations on this `GridTable`.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/RowsFeatureWindow.cs#load)]

Put the data to show in `TableOptions.Data`.
If you use `ItemsSource` in WPF and Avalonia, or `DataSource` in WinForms, you can leave `Data` empty.

The example data is the same product list as in the tutorials (the `Product` class).
The example code is in `samples/Docs/En/Shared/Features`, and it is compiled in the projects for all three UIs.
The images are taken with the WPF version. The WinForms and Avalonia versions show the same table.

## Common column definitions

Many examples use the following columns.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/DocExample.cs#columns)]
