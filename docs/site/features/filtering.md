# Filtering

## What you can do

- Show only the rows that match conditions. Rows that do not match are only hidden. They are not removed.
- Set the filter used when the table is created.
- Add and remove conditions from code.
- Write a condition as a set of "field, filter type, value". You can also filter with your own function.
- Combine conditions with "A or B".
- Show input boxes under the headers (header filters) so that users can filter.

## Minimal code

Set the filter used when the table is created with `InitialFilter`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FilteringExamples.cs#initial)]

The first argument of `FilterSpec` is the field of the column (the second argument of `ColumnDefinition`).
The second is the filter type, and the third is the value to compare with.
The filter types are listed in the table in "[Filter types](#filter-types)" below.

If you write more than one condition, only **rows that match all conditions** remain (an "and" combination).

## Result

![A table that shows only the rows whose category is Fruit](../images/features/filtering-initial.png)

## Common settings

### Filter from code

Filter operations are in `Filter` of `GridTable`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FilteringExamples.cs#code)]

| Method | Meaning |
|---|---|
| `SetFilter(field, type, value)` | Filters with one condition. Any earlier filter set from code is removed |
| `SetFilter(list of FilterSpec)` | Filters with several conditions. Rows that match all conditions remain |
| `SetFilter(function)` | Filters with a function (see "[Filter with a function](#filter-with-a-function)" below) |
| `AddFilter(field, type, value)` | Adds a condition to the current filter |
| `RemoveFilter(field, type, value)` | Removes the condition where all three are the same |
| `GetFilters()` | Returns the current filter set from code. `GetFilters(true)` also includes header filters |
| `ClearFilter()` | Removes the filter set from code. Header filters remain |
| `ClearFilter(true)` | Removes both the filter set from code and the header filters |
| `Refresh()` | Filters again with the current conditions |
| `SearchRows(field, type, value)` | Returns the matching rows (`Row`) without changing the table |
| `SearchData(field, type, value)` | Returns the data of the matching rows without changing the table |

The value you write in `SetFilter`, `AddFilter` and `InitialFilter` does not need to have the same type as the field.
If you write the text `"200"` for a number column, it is compared as a number.

### Know when the table is filtered

Each time the table is filtered, the `DataFiltered` event is raised.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FilteringExamples.cs#event)]

This is the output when you run the two pieces of code above.
`SearchData` does not raise the event.

[!code-text[](output/filtering-code.txt)]

`DataFiltered` is also raised in these cases:

- When rows are added (`AddRow` and so on) and when the data is replaced (`SetData`)
- When no condition changed (for example, when you call `RemoveFilter` for a condition that does not exist)

This is the same as Tabulator.

It is not raised when the table is sorted or when a cell value changes.

### Filter types

Write the filter type as a name (text).

| Name | Rows that remain | Example |
|---|---|---|
| `"="` | The value is equal | `("Category", "=", "Fruit")` |
| `"!="` | The value is not equal | `("Category", "!=", "Fruit")` |
| `"<"` | Less than the value | `("Price", "<", 200)` |
| `"<="` | Less than or equal to the value | `("Price", "<=", 200)` |
| `">"` | Greater than the value | `("Price", ">", 400)` |
| `">="` | Greater than or equal to the value | `("Price", ">=", 400)` |
| `"like"` | Contains the text of the value. Not case-sensitive | `("Name", "like", "an")` |
| `"starts"` | Starts with the text of the value. Not case-sensitive | `("Code", "starts", "P-01")` |
| `"ends"` | Ends with the text of the value. Not case-sensitive | `("Code", "ends", "0")` |
| `"keywords"` | Contains any of the words separated by spaces | `("Name", "keywords", "Apple Banana")` |
| `"in"` | Equal to one of the values in the array | `("Category", "in", new[] { "Drinks", "Snacks" })` |
| `"regex"` | Matches the regular expression | `("Name", "regex", "^[A-Za-z]+$")` |
| `"smart"` | A syntax for input boxes (explained below) | `("Price", "smart", ">400")` |
| `"smarter"` | `"smart"` joined with `AND` and `OR` | `("Name", "smarter", "Apple OR Banana")` |

For `"keywords"`, you can pass these settings in the fourth argument (`ParamBag`):

- `separator`: The separator between words. The default is a space.
- `matchAll`: If true, only rows that contain all the words remain.

With `"smart"`, the comparison depends on how you write the value.

| Value | Rows that remain |
|---|---|
| `.` | Have a value |
| `!` | Have no value (null or empty text) |
| `<100`, `<=100`, `>100`, `>=100` | Match the condition when compared as numbers |
| `=Fruit` | Are equal |
| `an ge` (separated by spaces) | Contain all the words |
| Anything else | Contain the text (same as `"like"`) |

Write `AND` and `OR` of `"smarter"` in capital letters. They are combined from left to right.

### Filter with a function

If you pass a function to `SetFilter`, it is called for each row.
Rows for which it returns true remain.
The first argument is the row data. The second is the settings (`ParamBag`) passed as the second argument of `SetFilter`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FilteringExamples.cs#function)]

![A table that shows only the products whose stock value is 10,000 or more](../images/features/filtering-function.png)

To use a function condition together with other conditions, make a `FilterSpec` with `FilterSpec.FromFunction(function)`.

### Combine with "or"

A condition made with `FilterSpec.Or(...)` is met when **any one** of the conditions inside it matches.
When you list it with other conditions, they are combined with "and".

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FilteringExamples.cs#or)]

![A table that shows products that are Snacks or have stock 0, and cost less than 200](../images/features/filtering-or.png)

### Register a filter type by name

If you add a function to `FilterModule.Filters`, you can use your own filter type by name.
The arguments of the function are, in order: the condition value, the row value, the row data and the settings (`ParamBag`).

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FilteringExamples.cs#register)]

[!code-text[](output/filtering-register.txt)]

### Filter with input boxes under the headers (header filters)

If you set `HeaderFilter` on a column, an input box appears under the header.
Users type in it or choose from a list to filter.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FilteringExamples.cs#header)]

The image below shows the table after choosing "Fruit" for the category and typing "10" for the stock.

![A table with input boxes under the headers](../images/features/filtering-header.png)

These are the names you can use for `HeaderFilter`.

| Name | Input box | Filter type (when `HeaderFilterFunc` is not set) |
|---|---|---|
| `"input"` | Text box | `"like"` (contains) |
| `"textarea"` | Text box | `"like"` (contains) |
| `"number"` | Text box | `"="` (equal) |
| `"list"` | Choose from a list of values | `"="` (equal) |
| `"tickCross"` | Choose from ✔ (true) and ✘ (false). The empty choice at the top removes the filter | `"="` (equal) |

`"select"` and `"autocomplete"` are the same as `"list"`.
The `"number"` input box also accepts characters other than digits.

The `"list"` list normally shows all the values in the column.
To decide the list yourself, write an array in `values` of `HeaderFilterParams`.
If you choose the empty item at the top of the list, the filter on that column is removed.

| `ColumnDefinition` setting | Meaning | Default |
|---|---|---|
| `HeaderFilter` | The kind of input box (table above) | None (no input box) |
| `HeaderFilterPlaceholder` | Text shown while the input box is empty | `"filter column..."` (the Japanese text when `TableOptions.Locale` is `"ja"`) |
| `HeaderFilterParams` | Settings passed to the input box. `values` (the list values) | None |
| `HeaderFilterFunc` | The name of the filter type (table in "[Filter types](#filter-types)") | As in the table above |
| `HeaderFilterFunction` | Your own comparison function. It takes priority over `HeaderFilterFunc` | None |
| `HeaderFilterFuncParams` | Settings passed to the filter type | None |
| `HeaderFilterEmptyCheck` | A function that decides whether the input box value counts as "empty". If empty, the filter on that column is removed | null, empty text and false are empty. For `"tickCross"`, anything other than true and false is empty |

What users do:

- Click the input box to start typing.
- In a text box, the table is filtered `HeaderFilterLiveFilterDelay` (300 milliseconds by default) after typing stops.
- The Enter key or a click outside the input box closes the input box and filters at once.
- The Esc key closes the input box and cancels the input. The filter goes back to the value it had before you opened the box, even if the typed text was already used.
- In a list input box (also for `"tickCross"`), the table is filtered as soon as you choose. The Esc key closes the list and the filter goes back to the value it had before you opened the box, even after you chose a value.

### Work with header filters from code

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FilteringExamples.cs#headercode)]

[!code-text[](output/filtering-headercode.txt)]

| Method | Meaning |
|---|---|
| `SetHeaderFilterValue(column, value)` | Filters as if the value were typed in the input box. null or empty text removes it |
| `GetHeaderFilterValue(column)` | Returns the current value of the input box |
| `GetHeaderFilters()` | Returns the header filters as `FilterSpec` |
| `ClearHeaderFilter()` | Removes all header filters |

Get a column with `table.GetColumn("field")`.

### Table settings

| `TableOptions` setting | Meaning | Default |
|---|---|---|
| `InitialFilter` | The filter used when the table is created | None |
| `InitialHeaderFilter` | The values of the header input boxes when the table is created. The keys are fields | None |
| `HeaderFilterLiveFilterDelay` | In a text box, the time from when typing stops until the table is filtered (milliseconds) | `300` |

## Notes

- If a row value changes after filtering, the table is not filtered again. A row that no longer matches stays visible.
  To filter again, call `table.Filter.Refresh()`.
- `ClearFilter()` does not remove header filters. To remove both, use `ClearFilter(true)`.
- If you write a filter type name that does not exist, `SetFilter` and `AddFilter` throw `ArgumentException`.
  The current conditions and the display do not change.
- Names in settings do not throw. A warning is written with `System.Diagnostics.Trace` (you can see it in the Output window of the Visual Studio debugger).
  - An unknown `HeaderFilter` name gives no input box.
  - An unknown `HeaderFilterFunc` name uses the filter type from the table in [header filters](#filter-with-input-boxes-under-the-headers-header-filters).
  - A condition in `InitialFilter` with an unknown filter type is left out.
- Write an array for the value of `"in"`. If you write text such as `"Drinks|Snacks"`, no rows remain, and a warning is written with `System.Diagnostics.Trace`.
- `"in"` compares numbers by value, whatever their type: `new[] { 100, 200 }` (`int`) matches `100m` in a `decimal` column. Text and numbers are different: `new[] { "100" }` does not match the number `100`.
- If you write a field that does not exist, no exception is thrown. It is compared as if there were no value.
- Filtering only hides rows in the table. The contents of the `ItemsSource` or `DataSource` collection do not change.
