# Calculation rows

## What you can do

- Show the total, average, maximum and so on of a column's values in a calculation row (a row that shows calculation results).
- Show calculation rows at the top of the grid (just below the headers) and at the bottom. Neither moves when you scroll vertically.
- Write your own calculation as a function.
- Format the results, for example as an amount of money.
- In a grouped grid, also calculate per group.
- When values change through filtering or editing, the results are calculated again.

## Minimal code

Set `TopCalc` on a column (`ColumnDefinition`) to show a result in the top calculation row, or `BottomCalc` for the bottom row.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/CalculationsExamples.cs#basic)]

## Result

![A grid with the average price at the top, and the number of products, the maximum price and the total stock at the bottom](../images/features/calculations-basic.png)

Cells of columns without a calculation are empty.

## Common settings

### Built-in calculations

You can write these names in `TopCalc` and `BottomCalc`.

| Name | Result |
|---|---|
| `"avg"` | Average. Returns text rounded to 2 decimal places |
| `"max"` | Maximum |
| `"min"` | Minimum |
| `"sum"` | Total |
| `"count"` | Number of rows that have a value (`null` and empty strings are not counted) |
| `"unique"` | Number of different values |
| `"concat"` | The values joined into one string |

`"avg"`, `"max"`, `"min"` and `"sum"` treat the values as numbers. **Rows whose value is `null` count as 0.**
This is the result for 4 rows with the values 100, 250, 250 and `null`:

[!code-text[](output/calculations-builtin.txt)]

The average is 600 ÷ 4, and the minimum treats `null` as 0.
To leave out rows without a value, write your own function as shown in "Writing your own calculation function" below.

Use `precision` in `TopCalcParams` or `BottomCalcParams` to set the number of decimal places.

| Name | Default `precision` | When you set `precision` |
|---|---|---|
| `"avg"` | 2 | Rounds to that many places. 0 gives a whole number |
| `"max"`, `"min"`, `"sum"` | None (no rounding) | Returns text with that many places (for example, 1 gives `468.0`) |

The example in "Registering a calculation by name" below rounds the average to a whole number.

### Writing your own calculation function

Write a calculation function in `TopCalcFunction` or `BottomCalcFunction`.
It takes priority over the name (`TopCalc`, `BottomCalc`).

[!code-csharp[](../../../samples/Docs/En/Shared/Features/CalculationsExamples.cs#function)]

![A grid showing the value of the stock as a dollar amount and the number of products with 0 stock](../images/features/calculations-function.png)

| `CalcFunc` parameter | Meaning |
|---|---|
| `values` | This column's values in the rows being calculated |
| `data` | The data of the rows being calculated |
| `parameters` | The settings written in `TopCalcParams` or `BottomCalcParams` |

The returned value is shown in the calculation row as text, or through the calculation formatter if you set one (see the next section).

### Formatting calculation results

Calculation rows do not use the column's `Formatter`. Without a calculation formatter, the value is shown as plain text (`2340.5` stays `2340.5` even in a `"money"` column).
To format the result, set `TopCalcFormatter` or `BottomCalcFormatter`. You can use the same names as `Formatter` (see [Formatters](formatters.md)), with settings in `TopCalcFormatterParams` or `BottomCalcFormatterParams`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/CalculationsExamples.cs#formatter)]

![A grid showing the prices and their total in dollars, and the total stock followed by "items"](../images/features/calculations-formatter.png)

- `TopCalcFormatterFunction` and `BottomCalcFormatterFunction` take a formatter function (`FormatterFunc`). It takes priority over the name.
- The function gets a cell of the calculation row: `cell.Value` is the calculation value and `cell.CalcRow` is the calculation row. `cell.CalcRow` is `null` for normal cells, so one function can tell them apart.
- The formatter only changes what is shown. `CalcRow.GetValue` still returns the calculated value.
- The formatter is also used for the cells of columns without a calculation. Their value is `null`.
- The text is bold, like the rest of the calculation row.

### Registering a calculation by name

You can give a function you use often a name and register it in `ColumnCalcsModule.Calculations` (`ColumnCalcsModule` is in the `Gridulator.Modules` namespace).
You can then write the registered name in `TopCalc` or `BottomCalc`, like a built-in calculation.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/CalculationsExamples.cs#register)]

[!code-csharp[](../../../samples/Docs/En/Shared/Features/CalculationsExamples.cs#params)]

These are the values in the bottom calculation row when the code above runs:

[!code-text[](output/calculations-params.txt)]

There is only one `Calculations` for the whole app. A registered name can be used in every table.
If you register a name that a built-in calculation uses, it replaces the built-in calculation.

### Calculations per group

In a [grouped](grouping.md) grid, calculation rows are also shown inside groups.
A group's calculation uses only the rows of that group.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/CalculationsExamples.cs#group)]

![A grid showing the total stock at the end of each category group](../images/features/calculations-group.png)

The `TopCalc` row is shown just below the group header, and the `BottomCalc` row at the end of the group.

`ColumnCalcs` decides where calculation rows are shown.

| `ColumnCalcsMode` | Top and bottom of the grid | Inside groups |
|---|---|---|
| `Both` (default) | Shown | Shown |
| `Table` | Shown | Not shown |
| `Group` | Shown only when the grid is not grouped. They come back when you turn grouping off with `SetGroupBy()` | Shown |
| `None` | Not shown | Not shown |

### Reading calculation values from code

[!code-csharp[](../../../samples/Docs/En/Shared/Features/CalculationsExamples.cs#read)]

This is the output of the code above:

[!code-text[](output/calculations-read.txt)]

| Member | Meaning |
|---|---|
| `Calcs.TopRow`, `Calcs.BottomRow` | The calculation rows at the top and bottom of the grid (`CalcRow`). `null` if there is none |
| `GroupRow.TopCalc`, `GroupRow.BottomCalc` | The calculation rows of a group. `null` if there is none |
| `CalcRow.GetValue(column)` | The calculation value of that column. `null` if the column has no calculation |
| `CalcRow.Values` | Pairs of column and value |
| `Calcs.Recalculate()` | Calculates again |

### Column settings

| `ColumnDefinition` setting | Meaning | Default |
|---|---|---|
| `TopCalc` | Name of the calculation for the top row | None |
| `TopCalcFunction` | Calculation function for the top row. Takes priority over `TopCalc` | None |
| `TopCalcParams` | Settings passed to the top row's calculation | None |
| `BottomCalc` | Name of the calculation for the bottom row | None |
| `BottomCalcFunction` | Calculation function for the bottom row. Takes priority over `BottomCalc` | None |
| `BottomCalcParams` | Settings passed to the bottom row's calculation | None |
| `TopCalcFormatter` | Name of the formatter for the top row, such as `"money"` | None (plain text) |
| `TopCalcFormatterFunction` | Formatter function for the top row. Takes priority over `TopCalcFormatter` | None |
| `TopCalcFormatterParams` | Settings passed to the top row's formatter | None |
| `BottomCalcFormatter` | Name of the formatter for the bottom row | None (plain text) |
| `BottomCalcFormatterFunction` | Formatter function for the bottom row. Takes priority over `BottomCalcFormatter` | None |
| `BottomCalcFormatterParams` | Settings passed to the bottom row's formatter | None |

To change the background color of calculation rows, set `CalcBackground` in `GridTable.Theme`.

## Notes

- The calculations at the top and bottom of the grid use all rows that remain after filtering. With pagination, they use the rows of all pages, not only the current page.
- Values are calculated again when a cell is edited, when data is changed with `UpdateRow` and similar methods, and when a property of a data item changes.
- Calculation rows do not use the column's `Formatter`. Use `TopCalcFormatter` or `BottomCalcFormatter` to format them.
- With the FitData layouts, column widths also fit the calculation text (bold and formatted). With other layouts, or when `Width` is set, make the column wider if the text is cut off.
- If you write a calculation name that does not exist, the cell is empty. No exception is thrown.
  A warning is written with `System.Diagnostics.Trace` when the column is created. You can see it in the Output window of the Visual Studio debugger.
- With groups in several levels, calculation rows are shown only in the innermost groups.
- Calculation rows of closed groups are not shown.
- Child rows of a [data tree](data-tree.md) are not included in calculations.
