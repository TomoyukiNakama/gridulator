# Sorting

## What you can do

- Click a header to sort by that column. Click it again to reverse the order.
- Hold the Shift or Ctrl key and click another header to sort by several columns.
- Set the order when the table is created.
- Sort from code, and stop sorting from code.
- For each column, choose how to sort (as numbers, text, dates and so on), or use a comparison you write yourself.

Sorting works without any settings.

## Minimal code

Set the order when the table is created with `InitialSort`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/SortingExamples.cs#initial)]

The first argument of `SortSpec` is the column's field name (the second argument of `ColumnDefinition`). The second is the direction.
`SortDirection.Asc` is from small to large (ascending), and `SortDirection.Desc` is from large to small (descending).

When you write several columns, **later columns take priority**.
In this example, rows are sorted by category first, and rows with the same category are sorted by price.

## Result

![A table sorted by category in ascending order, and by price from high to low within each category](../images/features/sorting-initial.png)

The header of a sorted column shows a triangle for the direction.

## Common settings

### Sorting from code

Sorting operations are in `Sort` of `GridTable`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/SortingExamples.cs#code)]

| Method | Meaning |
|---|---|
| `SetSort(field, direction)` | Sorts by one column. Any previous sort is removed |
| `SetSort(list of SortSpec)` | Sorts by several columns. Later entries take priority |
| `GetSorters()` | Returns the current sort. Later entries take priority |
| `ClearSort()` | Stops sorting and returns to the original order of the data |

### Knowing when the table is sorted

Each time the table is sorted, the `DataSorted` event is raised.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/SortingExamples.cs#event)]

This is the output when the two pieces of code above run.
After `ClearSort()`, the event is also raised, with no sort.

[!code-text[](output/sorting-code.txt)]

### Column settings

[!code-csharp[](../../../samples/Docs/En/Shared/Features/SortingExamples.cs#columns)]

| `ColumnDefinition` setting | Meaning | Default |
|---|---|---|
| `HeaderSort` | Whether clicking the header sorts | `true` |
| `HeaderSortStartingDir` | The direction of the first click | `SortDirection.Asc` |
| `HeaderSortTristate` | Whether the third click stops sorting | `false` |
| `Sorter` | The name of the sort method (see the table below) | None (decided from the value in the first row) |
| `SorterParams` | Settings passed to the sort method | None |
| `SorterFunction` | A comparison you write yourself. It takes priority over `Sorter` | None |

![A table with sort settings for each column. The Code column shows no triangle](../images/features/sorting-columns.png)

Even with `HeaderSort = false`, you can sort from code.

These are the names you can use for `Sorter`.

| Name | How it sorts | Main `SorterParams` |
|---|---|---|
| `"number"` | As numbers | `thousandSeparator`, `decimalSeparator` (separators for numbers in strings) |
| `"string"` | As text. Upper and lower case are not distinguished | `locale` (the language for sorting) |
| `"alphanum"` | Values that mix letters and digits, with the digit parts as numbers (`A2` comes before `A10`) | |
| `"boolean"` | true and false | |
| `"exists"` | Whether there is a value | |
| `"date"` | Dates | `format` (the format of dates in strings; the default is `dd/MM/yyyy`) |
| `"time"` | Times | `format` (the default is `HH:mm`) |
| `"datetime"` | Dates and times | `format` (the default is `dd/MM/yyyy HH:mm:ss`; `"iso"` can also be used) |
| `"array"` | Arrays | |

When `Sorter` is not set, the sort method is decided from the value in the first row.
It is `"number"` for numbers, `"boolean"` for true or false, and `"string"` or `"alphanum"` for anything else.
It is `"datetime"` for `DateTime` and `DateTimeOffset` values, and `"number"` for `TimeSpan` values.
So date columns sort correctly without `Sorter`.
When dates are stored as strings, write `Sorter = "datetime"` (or `"date"`) and the string format in `format`.

### Where rows without a value go

Rows without a value (null or an empty string) come first in ascending order and last in descending order.
You can change this with `alignEmptyValues` in `SorterParams`.

- `"top"`: always put them first, whatever the direction.
- `"bottom"`: always put them last, whatever the direction.

### Writing your own comparison

In `SorterFunction`, write a function that compares two values.
Return a negative number if `a` comes first, a positive number if `b` comes first, and 0 if they are equal.
Write it for ascending order. For descending order, Gridulator reverses it.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/SortingExamples.cs#function)]

![A table with the categories sorted in a fixed order](../images/features/sorting-function.png)

### Table settings

| `TableOptions` setting | Meaning | Default |
|---|---|---|
| `InitialSort` | The sort when the table is created | None |
| `ColumnHeaderSortMulti` | Whether a click while holding the Shift or Ctrl key sorts by several columns | `true` |
| `SortOrderReverse` | Reverses the priority of several columns (earlier entries take priority) | `false` |

## Notes

- When sorting by several columns, `InitialSort`, `SetSort` and `GetSorters` all give **priority to later entries**.
- If you write a `Sorter` name that does not exist, no exception is thrown. The column is sorted as if `Sorter` were not set (the sorter is chosen from the first row's value).
  A warning is written with `System.Diagnostics.Trace` when the column is created. You can see it in the Output window of the Visual Studio debugger.
- If a row value changes after sorting, the table is not sorted again. The row is redrawn where it is.
- Sorting only changes the order of rows in the table. The order of the `ItemsSource` or `DataSource` collection does not change.
- Clicking a header sorts only when you click outside the area for changing the column width (the right edge of the header).
