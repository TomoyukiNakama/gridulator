# Formatters

## What you can do

- Show cell values in an easier-to-read form instead of as they are. This is called a formatter.
- Built-in formatters can, for example, show money as `$1,200`, set the date and time format, or show true and false as marks.
- Some formatters show values as shapes, such as a number as a bar or as a number of stars.
- Write a function to decide the text and color for each cell.

A formatter changes only the display. The values in the row data do not change. Sorting and filtering use the original values.

## Minimal code

Write the formatter name in the column's `Formatter`. Write the formatter settings in `FormatterParams`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FormattersExamples.cs#basic)]

`FormatterParams` is a `ParamBag`. A `ParamBag` is a dictionary of name and value pairs.
`With(name, value)` adds a pair, and you can chain the calls.

## Result

![A table where Price is shown like $360, Release date like 2020/02/17, and Discontinued as a green check mark or a red cross](../images/features/formatters-basic.png)

## Common settings

### Column settings

| `ColumnDefinition` setting | Meaning | Default |
|---|---|---|
| `Formatter` | The formatter name (see the tables below) | None (same as `"plaintext"`) |
| `FormatterParams` | Settings passed to the formatter | None |
| `FormatterFunction` | A formatter you write yourself. It takes priority over `Formatter` | None |

### Text formatters

| Name | Display | Main `FormatterParams` |
|---|---|---|
| `"plaintext"` | Shows the value as text. This is also used when `Formatter` is not set | |
| `"money"` | Shows the value as money. Values that are not numbers are shown as they are | `symbol` (the currency symbol), `symbolAfter` (true puts the symbol after the number), `precision` (the number of decimal places; the default is 2), `thousand` (the thousands separator; the default is `","`; false means no separator), `decimal` (the decimal point; the default is `"."`), `negativeSign` (the sign for negative numbers; the default is `"-"`; true puts the number in parentheses) |
| `"datetime"` | Shows a date and time in the format you choose | `outputFormat` (the format to show; the default is `dd/MM/yyyy HH:mm:ss`), `inputFormat` (the format when the value is a string; the default is `yyyy-MM-dd HH:mm:ss`; `"iso"` can also be used), `invalidPlaceholder` (the text to show when the value cannot be read as a date and time) |
| `"datetimediff"` | Shows the difference from a base date and time (value − base, with decimals cut off) | `date` (the base date and time; the default is now), `unit` (`"days"`, `"hours"` and so on; the default is `"days"`), `suffix` (true adds the unit name after the number), `inputFormat` |
| `"lookup"` | Replaces the value with text written in `FormatterParams`. Values not listed become empty | Pairs of a value (as text) and the text to show |
| `"link"` | Shows the value as an underlined link | `urlPrefix` (added before the value to make the URL), `url` (a fixed URL), `urlField` (the field name to read the URL from), `label` (fixed text), `labelField` (the field name to read the text to show from) |
| `"textarea"` | Wraps the text at the cell width | |
| `"html"` | Removes HTML tags and shows only the text. Entities such as `&amp;` are turned back into characters | |
| `"array"` | Joins the elements of an array or list | `delimiter` (the separator; the default is `","`), `valueMap` (the field name inside each element to show) |
| `"json"` | Shows the value as JSON | `multiline` (the default is true, which uses several lines), `indent` (the indent; the default is a tab) |
| `"rownum"` | Shows the row number. The value is not used. It counts from 1 in display order | |
| `"adaptable"` | In the current version, the same as `"plaintext"` | |

`outputFormat` and `inputFormat` use the same notation as .NET date and time formats (such as `yyyy/MM/dd`).
When the value is a `DateTime` or `DateTimeOffset`, `inputFormat` is not needed.

The next example uses `link`, `lookup`, `array` and `rownum`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FormattersExamples.cs#text)]

![A table with 1 to 3 in the No. column, blue underlined links in the Site column, Received, In progress and Done in the Status column, and values like "New / Urgent" in the Tags column](../images/features/formatters-text.png)

When a link is clicked, Gridulator does not open a browser.
Instead, the `LinkClicked` event of the control (`GridControl` in WinForms / WPF / Avalonia) is raised.
The second argument of the event is the URL text. Your app decides whether to open it.

### Shape formatters

| Name | Display | Main `FormatterParams` |
|---|---|---|
| `"tickCross"` | Shows true as a green check mark, and anything else as a red cross. `"true"`, `"1"` and `1` are also treated as true | `allowEmpty` (true shows nothing for null and empty strings), `allowTruthy` (true treats every value that is not 0 or empty as true), `trueValue` (treat only this value as true), `crossElement` (false shows no cross) |
| `"star"` | Shows a number as a number of stars | `stars` (the number of stars; the default is 5) |
| `"progress"` | Shows a number as the length of a horizontal bar | `min` (the default is 0), `max` (the default is 100), `color` (the bar color), `legend` (true writes the value on the bar; a string writes that string), `legendColor`, `legendAlign` (`"left"`, `"center"`, `"right"`) |
| `"traffic"` | Shows a number as a colored circle. Null shows nothing | `min` (the default is 0), `max` (the default is 100), `color` (the default is `"red"`, `"orange"`, `"green"` from small to large values) |
| `"toggle"` | Shows the value as a switch. It is display only; clicking does not change the value | `onValue` (the value treated as on; the default is true), `onTruthy` (true treats every value that is not 0 or empty as on), `onColor`, `offColor` |
| `"color"` | Fills the cell with the value as a color | |
| `"image"` | Shows an image, using the value as a file path or URL | `urlPrefix`, `urlSuffix` (text added before and after the value), `width`, `height` |
| `"buttonTick"` | Always shows a check mark. The value is not used | |
| `"buttonCross"` | Always shows a cross. The value is not used | |
| `"handle"` | Shows a three-line mark. The value is not used. Use it for the column rows are dragged by ([Moving rows](move-rows.md)) | |
| `"responsiveCollapse"` | Shows a round button (+/-) that opens and closes the list of hidden columns. The value is not used ([Column width and layout](layout.md#hiding-columns-that-do-not-fit)) | |
| `"rowSelection"` | Shows a check box to select the row. When `TableOptions.SelectableRows = true`, clicking it selects the row | |

Write colors as a name like `"red"`, as `"#rrggbb"`, or as `"rgb(r, g, b)"`.
If you write an array of colors in `color` of `progress` and `traffic`, the range from `min` to `max` is split equally by the number of colors, and the color at the value's position is used.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FormattersExamples.cs#shapes)]

![A table with progress bars, rating stars, colored risk circles, active switches, and cells filled with colors](../images/features/formatters-shapes.png)

### Writing your own formatter

In `FormatterFunction`, write a function that takes a cell and returns what to show.
The function's arguments are the cell (`Cell`) and the `FormatterParams` settings (`ParamBag`).
Read the cell value with `cell.Value`, and other values of the same row with `cell.Row.GetValue(field)`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FormattersExamples.cs#function)]

![A table where rows with 0 stock show "Sold out" in red bold text](../images/features/formatters-function.png)

The function returns a `CellContent` that describes what to show, not an HTML string.
To show text, use `CellContent.FromText(text)` or `TextContent`.

| `TextContent` setting | Meaning |
|---|---|
| `Foreground` | The text color (`GridColor`) |
| `Bold` / `Italic` / `Underline` | Bold / italic / underline |
| `Wrap` | Wrap at the cell width |
| `Url` | Make it a link. Clicking raises `LinkClicked` |
| `Background` | The cell background color. Every kind of `CellContent` has it |

Create colors with `GridColor.Parse("#d32f2f")` or `GridColor.FromRgb(211, 47, 47)`.
To show shapes, you can return the same `CellContent` that the formatters in the table above return (`TickCrossContent`, `StarContent`, `ProgressContent` and so on, in the `Gridulator.Rendering` namespace).

### Registering a formatter by name

If you add a function to `FormatModule.Formatters`, you can use it by name, like a built-in formatter.
This is useful when many columns or tables use the same formatter.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/FormattersExamples.cs#register)]

This is the text shown with this formatter for a row with the value `0.1234` and a row with null.

[!code-text[](output/formatters-register.txt)]

If you register a formatter with the same name as a built-in one, it replaces the built-in one.

## Notes

- HTML cannot be used. Formatters that return HTML (such as Tabulator formatters) do not work as they are. Rewrite them to return `CellContent`.
- Writing a `Formatter` name that does not exist does not cause an error. The display is the same as `"plaintext"`.
  A warning is written with `System.Diagnostics.Trace` when the column is created. You can see it in the Output window of the Visual Studio debugger.
- A row grows to fit text wrapped by `"textarea"` or multiline `"json"`, and images from `"image"`. Other rows keep the normal height.
  When `TableOptions.RowHeight` is set, every row has that height, and only the part that fits is visible.
- `"image"` reads these sources: a file path on the PC (a relative path starts from the current directory), a `file://` URI, an `http://` or `https://` URL, and a `data:` URI with base64 content.
  - Images from `http://` and `https://` are downloaded in the background. The cell is empty until the download ends, and then the image appears.
  - When the image cannot be read, the source text is shown in gray.
  - Each image is read once per table. When the file or the image at the URL changes, it is not read again.
- `width` and `height` of `"image"` are numbers (pixels). With only one of them, the other follows the shape of the image. With neither, the image is shown at its own size.
  The row grows to fit the image. When `TableOptions.RowHeight` is set, an image that does not fit in the cell is made smaller, keeping its shape.
- In `outputFormat` of `"datetime"`, `a` is replaced with AM/PM (`tt` in .NET). To show the letter `a`, put it in `'` quotes, like `'a'`.
- With `"datetime"`, values that cannot be read as a date and time become empty (when `invalidPlaceholder` is not set).
- The `"rownum"` number follows display order, so it changes when you sort or filter.
- In editable cells, a click starts editing, so clicking a link does not raise `LinkClicked`.
- `"handle"` only shows a mark. To let rows be dragged, also set `RowHandle = true` on the column ([Moving rows](move-rows.md)).
- When the column width is fitted to the values, the width of the text after the formatter is measured. Shape formatters are measured with a fixed width (16 per star, and so on).
- Formatter functions are called every time the table is drawn. Do not do heavy work in them.
- `FormatModule.Formatters` is shared by the whole app. Register formatters before you create tables.
