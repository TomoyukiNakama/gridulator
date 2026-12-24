# Grouping

## What you can do

- Put rows that have the same value into a group. Each group starts with a header row.
- Click a header row to close or open the group.
- Nest groups in two, three or more levels.
- Use a function instead of a value to decide the groups.
- Choose the header text yourself.
- Change the grouping and open or close groups from code.

## Minimal code

Write the name of the field to group by in `GroupBy`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/GroupingExamples.cs#basic)]

## Result

![A grid grouped by category](../images/features/grouping-basic.png)

The header row shows the group value and the number of rows.
The triangle on the left shows whether the group is open or closed.

The word "items" in the header changes with the display language. With `Locale = "ja"` it is shown in Japanese (see [Localization](localization.md)).

## Common settings

### Header text, and starting with groups closed

[!code-csharp[](../../../samples/Docs/En/Shared/Features/GroupingExamples.cs#header)]

![A grid that started with all groups closed, with only the Vegetables group opened](../images/features/grouping-header.png)

This image shows the grid after clicking the "Vegetables" header.

`GroupHeader` takes one function per level. The first one is for the outermost level.
If there are fewer functions than levels, the first function is used for the missing levels.

| `GroupHeaderFunc` parameter | Meaning |
|---|---|
| `value` | The group value |
| `count` | The number of rows in the group (including rows in inner groups) |
| `data` | The data of the rows in the group |
| `group` | The group (`GroupRow`) |

### Grouping with functions, and in several levels

`GroupByFunctions` takes functions that receive the row data and return the value to group by.
With two functions, rows are grouped in two levels. `GroupBy` works the same way: two field names make two levels.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/GroupingExamples.cs#functions)]

![A grid where each category is grouped again by price range](../images/features/grouping-functions.png)

This image shows the grid with every category except "Fruit" closed.

### Working from code

The grouping operations are on `GridTable.Groups` and on the group (`GroupRow`).

[!code-csharp[](../../../samples/Docs/En/Shared/Features/GroupingExamples.cs#code)]

The `GroupVisibilityChanged` event is raised every time a group is opened or closed.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/GroupingExamples.cs#event)]

This is the output of the two pieces of code above:

[!code-text[](output/grouping-code.txt)]

| `Groups` member | Meaning |
|---|---|
| `SetGroupBy(field, ...)` | Groups again by field names. Pass an empty array (`Array.Empty<string>()`) to stop grouping |
| `SetGroupBy(function, ...)` | Groups again with functions |
| `Groups` | The outermost groups |
| `AllGroups()` | The groups of all levels (from the outside in, depth first) |
| `IsEnabled` | Whether the grid is grouped |
| `SetGroupVisible(group, visible)` | Opens or closes a group |

| `GroupRow` member | Meaning |
|---|---|
| `Key` | The group value |
| `Level` | The level. The outermost level is 0 |
| `Parent` | The group one level out. `null` for the outermost level |
| `SubGroups` | The groups one level in |
| `Rows` | The rows in the group. Empty when the group has inner groups |
| `AllRows` | All rows, including those in inner groups |
| `HeaderText` | The header text |
| `IsVisible` | Whether the group is open |
| `Show()`, `Hide()`, `Toggle()` | Open, close, toggle |

`Group` on a row (`Row`) tells you the innermost group that the row is in.

### Table settings

| `TableOptions` setting | Meaning | Default |
|---|---|---|
| `GroupBy` | The field names to group by, from the outermost level | None |
| `GroupByFunctions` | Functions that return the value to group by. They take priority over `GroupBy` | None |
| `GroupStartOpen` | Whether groups start open | `true` |
| `GroupHeader` | Functions that build the header text, one per level | None (value and number of rows) |
| `GroupToggleOnHeaderClick` | Whether clicking a header row opens or closes the group | `true` |

To change the color of header rows and the indent of each level, set `GroupBackground`, `GroupText` and `GroupIndent` in `GridTable.Theme`.

## Notes

- Groups are in the order in which their first row appears. Sorting also changes the order of groups. To put groups in value order, sort by the same field (see [Sorting](sorting.md)).
- Rows whose value is `null` go into a group with the header "null".
- Whether a group is open or closed is remembered for each group value. It stays the same after sorting or filtering, and after grouping again with `SetGroupBy`.
- `Show()` and `Hide()` raise `GroupVisibilityChanged` even when the open/closed state does not change.
- `SetGroupBy()` with no arguments is a compile error (ambiguous call). To stop grouping, write `SetGroupBy(Array.Empty<string>())`.
- Changing a row's value does not move the row to another group right away. Rows are grouped again the next time you sort or filter.
- Group header rows are not included in the rows returned by `GetRows`.
- With pagination, a header row counts as one row (see [Pagination](pagination.md)).
- The header text can only be plain text. You cannot change the color or weight of parts of it.
- For calculations per group, see [Calculation rows](calculations.md).
