# Column definitions

## What you can do

- Define each column of the table with a `ColumnDefinition`.
- For each column, you can set the header text, the field to read the value from, the width, the text alignment, whether it is visible, and more.
- You can show values from nested data (a property inside a property) in a column.
- You can build headers with two or more rows to group related columns (column groups).
- You can also let the table create the columns from the data, without writing them.

## Minimal code

Put `ColumnDefinition` objects in `TableOptions.Columns`, in the order you want to show them.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ColumnsExamples.cs#basic)]

The first argument of `ColumnDefinition` is the header text (`Title`).
The second argument is the field name (`Field`). The field name is the name used to read the value from the row data.

- When the data is a class, write the property name. It is found even if the upper and lower case are different.
- When the data is a `Dictionary<string, object?>`, write the key.

## Result

![A table with 4 columns: Code, Name, Category and Price. Category is centered and the Stock column is not shown](../images/features/columns-basic.png)

The Stock column has `Visible = false`, so it is not shown.

## Common settings

### Column settings

| `ColumnDefinition` setting | Meaning | Default |
|---|---|---|
| `Title` | The header text. When null, `Field` is shown | None |
| `Field` | The field name to read the value from | None |
| `Visible` | Whether to show the column | `true` |
| `Width` | The column width. A number is in DIPs (a length where 1 is one pixel at 100% screen scaling). A string like `"20%"` is a percentage of the table width | None (fits the header and values) |
| `MinWidth` | The minimum column width | `40` |
| `MaxWidth` | The maximum column width | None |
| `HozAlign` | Horizontal alignment of the values (`Left`, `Center`, `Right`) | `HorizontalAlign.Left` |
| `VertAlign` | Vertical alignment of the values (`Top`, `Middle`, `Bottom`). It has an effect when the row is taller than the text | `VerticalAlign.Middle` |
| `HeaderHozAlign` | Horizontal alignment of the header text | `HorizontalAlign.Left` |
| `Resizable` | Whether the user can change the width by dragging the right edge of the header | `true` |
| `Tag` | A value the app can use freely. The table does not use it | None |

How the width is decided, and changing the width by dragging, are explained in [Column width and layout](layout.md).
Settings for sorting, formatting, tooltips and so on are explained on their own pages.

You can show a hidden column from code. Find the column with `GetColumn` of `GridTable`, and call `Show`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ColumnsExamples.cs#show)]

### Nested fields

If you separate the field name with `.`, you can show the value of a property inside a property.
The next example shows values inside the `Address` property of the `Customer` class.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ColumnsExamples.cs#nested-data)]

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ColumnsExamples.cs#nested)]

![A table with 3 columns: Customer, State and City](../images/features/columns-nested.png)

You can write it the same way for dictionary data. When the value is in a dictionary inside a dictionary, also separate with `.`.
When a value on the way is null, the cell is empty.

You can change the separator with `TableOptions.NestedFieldSeparator` (the default is `"."`).
When it is `null`, field names are not split. Set it to `null` when you use dictionary data with keys that contain `.`.

### Column groups

If you put child columns in `Columns` without writing `Field`, the column becomes a column group.
A column group adds one header row above its child columns and groups them.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ColumnsExamples.cs#groups)]

![A table with two header rows: Product (Code, Name), Category, and Sales (Price, Stock)](../images/features/columns-groups.png)

You can also put a column group inside a column group. The number of header rows is decided by the deepest column.
The header of a column that is not in a group (Category in this example) spans all header rows.
The header text of a column group is aligned to the left, like other headers. To change it, set `HeaderHozAlign` on the column group (Sales in this example is centered).

### Row header column

Give column settings to `TableOptions.RowHeader` to add a **row header** column at the left edge of the table. It is drawn in the background color of the column headers. It is often used with the `"rownum"` formatter, which shows row numbers (see the example in [Range selection](ranges.md#selecting-columns-and-rows-with-the-headers)).

- The row header column is always first. It cannot be dragged, and other columns cannot be moved in front of it.
- `GetColumns()` includes it. Use `Column.IsRowHeader` to tell it apart.
- [Persistence](persistence.md) does not save it.

### Creating columns from the data

If you set `TableOptions.AutoColumns` to `true` and leave `Columns` empty, the columns are created from the data of the first row.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ColumnsExamples.cs#auto)]

![A table with the columns Code, Name, Category, Price, Stock, Discontinued and ReleaseDate](../images/features/columns-auto.png)

The columns are created as follows.

- For a class, each readable public property becomes a column. For a dictionary, each key becomes a column.
- Both the header text and the field name are the property name (or the key).
- Number columns are aligned to the right and sorted as numbers.
- `bool` columns are centered and shown with a check mark or a cross (`tickCross` in [Formatters](formatters.md)).
- `DateTime` and `DateTimeOffset` columns are sorted as dates and times (`"datetime"`). Each value is shown like `2020-02-17`, or like `2020-02-17 13:45:30` when it has a time of day. `TimeSpan` columns are sorted by length (`"number"`).
- Other columns get no special settings.

When you pass data to `ItemsSource` in WPF and Avalonia, or to `DataSource` in WinForms, without creating a table (`GridTable`), the columns are created in the same way.

## Notes

- `AutoColumns` works only when `Columns` is empty. If you write even one column in `Columns`, no columns are created.
- Columns created by `AutoColumns` use the property names as headers. To set the headers and widths, write `Columns`.
- The date format of `DateTime` and `DateTimeOffset` columns created by `AutoColumns` changes only what is shown. Copying to the clipboard and downloading (CSV and JSON) use the value itself (CSV and the clipboard write it like `2020-02-17T00:00:00.0000000`). A `DateTimeOffset` is shown without its offset.
  To show dates in another format, write the column in `Columns` and add `Formatter = "datetime"`. A `DateTime` column that you write in `Columns` without a formatter is shown like `2020-02-17T00:00:00.0000000`.
- Clicking a column group header does not sort. Its width is the sum of its child column widths and cannot be changed directly.
- If you write two columns with the same `Field`, finding a column by field name (with `GetColumn` and so on) finds the first one.
