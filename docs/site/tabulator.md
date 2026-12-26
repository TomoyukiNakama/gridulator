# Differences from Tabulator

Gridulator brings the design and behavior of the JavaScript grid [Tabulator](https://tabulator.info/) (MIT license) to C#.
This page is for people who have used Tabulator. It lists how names map and the main differences.
If you do not know Tabulator, you can skip this page.

The full list of differences is in [docs/DIFFERENCES.md](https://github.com/TomoyukiNakama/gridulator/blob/main/docs/DIFFERENCES.md) in the repository (in Japanese).

## How names map

| Tabulator | Gridulator |
|---|---|
| `new Tabulator("#table", { ... })` | Place the control and call `grid.Load(new TableOptions { ... })`. The returned `GridTable` is the table |
| The options object | Properties of `TableOptions` (table) and `ColumnDefinition` (column). Names are in Pascal case (`headerFilter` → `HeaderFilter`) |
| `columns: [{ title, field }]` | `Columns = new List<ColumnDefinition> { new("Title", "Field") }` |
| `layout: "fitColumns"` | `Layout = LayoutMode.FitColumns` |
| Names such as `formatter: "money"` and `sorter: "number"` | The same names as strings (`Formatter = "money"`) |
| `formatter: function(cell){ return "<b>...</b>"; }` | `FormatterFunction`. It returns what to draw (`CellContent`), not HTML |
| `*Params` such as `formatterParams: { ... }` | `ParamBag` (`new ParamBag().With("symbol", "$")`). The keys are the same |
| `table.on("cellClick", fn)` | .NET events (`table.CellClick += ...`) |
| `table.setFilter(...)`, `table.setSort(...)` | Methods of a property per feature (`table.Filter.SetFilter(...)`, `table.Sort.SetSort(...)`) |
| `RowComponent`, `CellComponent`, `ColumnComponent` | `Row`, `Cell`, `Column` |
| Functions that return a Promise | Methods that return a `Task` |
| CSS themes | `GridTheme` (colors, fonts, padding) |

## Main differences

- **Drawing:** No HTML elements are created; the control draws the table itself. Only the visible rows are drawn.
- **No HTML.** Formatters return `CellContent` (text, shapes, images and so on). The contents of menus and popups are text or a control of each UI.
- **Row data:** Both dictionaries (`IDictionary<string, object?>`) and objects of ordinary classes can be used.
- **Data binding (ReactiveData) is on by default.** When you pass an `ObservableCollection<T>` or similar, changes to the collection show in the table. Rows added and deleted in the table go back to the collection.
- **The clipboard is on by default** (off in Tabulator).
- **Types:** A value that cannot be converted to the type of the field (such as `"abc"` for an `int` field) cannot be committed when editing.
- **Files:** Export returns text or bytes, and import takes the text that was read. Opening and saving files is up to the application.

## Features not available yet

- Loading from a server (Ajax), printing, importing from HTML tables, Spreadsheet
- PDF export (you can get the table to export and pass it to the library of your choice)
- Touch events, and detailed mouse events such as mouseMove on cells and rows
- Moving rows to another table
- Two display languages, English and Japanese (the texts can be replaced)

Some other features are only partly ported. See section 4 (features not ported yet) of [docs/DIFFERENCES.md](https://github.com/TomoyukiNakama/gridulator/blob/main/docs/DIFFERENCES.md).
