# Pagination

## What you can do

- Split rows into pages of a fixed number of rows, and show one page at a time.
- Buttons for moving between pages appear below the grid.
- Show which rows are displayed below the grid.
- Let the user choose the number of rows per page from a list below the grid.
- Move between pages and change the number of rows per page from code.

Pagination only splits the data already loaded into the grid. There is no feature for loading data from a server page by page.

## Minimal code

[!code-csharp[](../../../samples/Docs/En/Shared/Features/PaginationExamples.cs#basic)]

## Result

![Page 2 of a grid split into pages of 8 rows. Page buttons and "Showing 9-16 of 26 rows" appear at the bottom](../images/features/pagination-basic.png)

This image shows the grid after clicking the "Next" button once.

The buttons for moving between pages are at the bottom right of the grid.

| Button | Action |
|---|---|
| First | Goes to the first page |
| Prev | Goes to the previous page |
| Numbers | Go to that page. The current page is shown in red |
| Next | Goes to the next page |
| Last | Goes to the last page |

Buttons that cannot be used (such as First and Prev on the first page) are dimmed and cannot be clicked.
The button text changes with the display language (see [Localization](localization.md)).

## Common settings

### Table settings

| `TableOptions` setting | Meaning | Default |
|---|---|---|
| `Pagination` | Whether to split rows into pages | `false` |
| `PaginationSize` | Number of rows per page | `10` |
| `PaginationInitialPage` | The page shown first. If it is larger than the number of pages, the last page is shown | `1` |
| `PaginationButtonCount` | The maximum number of number buttons. They are placed so that the current page is in the middle | `5` |
| `PaginationCounter` | Text shown at the bottom left of the grid. `"rows"` shows "Showing 9-16 of 26 rows", `"pages"` shows "Showing 2 of 4 pages". Any other name shows nothing and writes a warning with `System.Diagnostics.Trace` | `null` (not shown) |
| `PaginationSizeSelector` | The choices for the number of rows per page that the user can pick from (see below) | `null` (not shown) |

### Letting the user choose the number of rows per page

With `PaginationSizeSelector`, a "Page Size" list appears to the left of the page buttons.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/PaginationExamples.cs#sizeselector)]

![A grid split into pages of 8 rows. "Page Size" and a box showing 8 appear before the First button](../images/features/pagination-sizeselector.png)

Click the box to open the list of choices above it. Click a choice, or move with the Up and Down keys and press Enter.
Esc, or a click outside the list, closes it without changing anything.
When the user picks a choice, the grid goes to page 1 and the `PageLoaded` event is raised.

- 0 in the list is shown as "All". It shows all rows on one page.
- If `PaginationSize` is not in the list, it is added at the start of the list.
- An empty list (`new List<int>()`) shows `PaginationSize` and 2, 3 and 4 times it. For example, 8, 16, 24 and 32.
- The text "Page Size" and "All" changes with the display language (see [Localization](localization.md)).

### Moving between pages from code

The page operations are on `GridTable.Pages`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/PaginationExamples.cs#code)]

The `PageLoaded` event is raised every time the page changes.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/PaginationExamples.cs#event)]

This is the output of the two pieces of code above:

[!code-text[](output/pagination-code.txt)]

| `Pages` member | Meaning |
|---|---|
| `Page` | The current page. The first page is 1 |
| `MaxPage` | The number of pages |
| `Size` | Number of rows per page. 0 means all rows |
| `SetPage(page)` | Goes to that page. If the page is out of range, returns `false` and the page does not change |
| `NextPage()`, `PreviousPage()` | Go to the next or previous page. Return `false` if they cannot move |
| `SetPageSize(rows)` | Changes the number of rows per page and goes to page 1. 0 shows all rows on one page |
| `SetPageToRow(row)` | Goes to the page that has the row. Returns `false` if the row is hidden by a filter |
| `SetEnabled(true or false)` | Turns pagination on or off later. Turning it on goes to page 1 |
| `IsEnabled` | Whether pagination is on |

## Notes

- The number of rows per page also counts [group](grouping.md) header rows, group [calculation rows](calculations.md) and [data tree](data-tree.md) child rows as one row each.
  Because of this, a page of a grouped grid has fewer data rows than `PaginationSize`.
- Sorting and filtering keep the current page. If the number of pages goes down and the current page no longer exists, the last page is shown. `PageLoaded` is not raised in this case.
- Changing the number of rows with `SetPageSize` (or with the "Page Size" list) goes to page 1 and raises `PageLoaded`.
- Loading new data with `SetData`, or changing the grouping with `table.Groups.SetGroupBy`, goes to page 1. `PageLoaded` is not raised in these cases. `ReplaceData` keeps the page.
- `PageLoaded` is not raised when the table is created. It is raised when `SetPage` is called with the current page.
- The calculation rows at the top and bottom of the grid use the rows of all pages, not only the current page.
- `GetRows(RowRange.Display)` returns only the rows of the current page. To get all rows, use `GetRows(RowRange.Active)` (rows after filtering) or `GetRows()`.
