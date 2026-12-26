# Appearance (themes)

## What you can do

- Change the table's colors, fonts and padding.
- Use a dark theme (`GridTheme.Midnight`).
- In WPF and Avalonia, change the border and scroll bars around the table with a template.

The look of the inside of the table (cells, headers, rows) is set with `GridTheme`.
`GridTheme` is shared by the 3 UIs. The same theme looks the same in WinForms, WPF and Avalonia.

## Minimal code

Set a theme on the `Theme` of the table (`GridTable`) that `Load` returns.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ThemeExamples.cs#midnight)]

## Result

![A dark table. The headers are dark gray, and the rows alternate between shades of gray](../images/features/theme-midnight.png)

## Common settings

### Changing some colors or fonts

`GridTheme.Default` returns a copy of the default theme.
Start from it, change only the properties you want, and set it on `Theme`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/ThemeExamples.cs#custom)]

![A table with blue headers and slightly taller rows](../images/features/theme-custom.png)

Colors are `GridColor` values.

- `GridColor.Parse("#2f5597")`: reads the forms `#rgb`, `#rrggbb`, `#aarrggbb` and `rgb(r, g, b)`, and some color names (`white`, `black`, `red`, `gray` and so on). Text it cannot read throws a `FormatException`.
- `GridColor.FromRgb(255, 255, 255)`: red, green and blue from 0 to 255.
- `new GridColor(a, r, g, b)`: also sets the opacity (a).

Fonts are `GridFont` values:
`new GridFont(fontName, size, bold: isBold, italic: isItalic)`.

### Units of size

Sizes in `GridTheme` (font size, padding, heights) are in units of 1/96 inch.
This is the same unit as WPF and Avalonia sizes.
At 150% display scaling, they are drawn with 1.5 times as many pixels.

Font size uses the same unit. It is not in points.
The default 14 is 10.5 points.

### GridTheme properties

Color properties:

| Property | What it colors | Default |
|---|---|---|
| `Background` | The table background (where there are no rows) | `#888888` |
| `Border` | The outer border of the table | `#999999` |
| `HeaderBackground` | Header background | `#e6e6e6` |
| `HeaderText` | Header text | `#555555` |
| `HeaderBorder` | Lines between headers | `#aaaaaa` |
| `HeaderSeparator` | The line below the headers | `#999999` |
| `SortArrowActive` | The triangle of a sorted column | `#666666` |
| `SortArrowInactive` | The triangle of an unsorted column | `#bbbbbb` |
| `RowBackground` | Row background | `#ffffff` |
| `RowAltBackground` | Background of every other row (when `StripedRows` is `true`) | `#efefef` |
| `RowBorder` | Lines between rows and cells | `#aaaaaa` |
| `RowText` | Row text | `#333333` |
| `RowHoverBackground` | Background of the row under the mouse | `#bbbbbb` |
| `RowSelectedBackground` | Background of selected rows | `#9abcea` |
| `RowSelectedBackgroundHover` | Background of a selected row under the mouse | `#769bcc` |
| `FocusBorder` | The border of the selected cell | `#2975dd` |
| `EditBox` | The border of the cell being edited | `#1d68cd` |
| `Error` | The border of a cell that fails input checks (`Validators`) | `#dd0000` |
| `GroupBackground` | Background of group header rows | `#cccccc` |
| `GroupText` | Text of group header rows | `#333333` |
| `CalcBackground` | Background of calculation rows | `#e6e6e6` |
| `FooterBackground` | Background of the pagination bar | `#e6e6e6` |
| `FooterText` | Text of the pagination bar | `#555555` |
| `FooterBorder` | Lines of the pagination bar | `#aaaaaa` |
| `FooterActive` | Text of the current page button | `#dd0000` |
| `PlaceholderText` | Text shown when there are no rows (`TableOptions.Placeholder`) | `#cccccc` |
| `Link` | Link text | `#1d68cd` |
| `Tick` | Tick marks (`tickCross` formatter) | `#2dc214` |
| `Cross` | Cross marks (`tickCross` formatter) | `#ce1515` |
| `Star` | Stars (`star` formatter) | `#ffea00` |
| `StarEmpty` | Outline of empty stars | `#999999` |

Font and size properties:

| Property | Meaning | Default |
|---|---|---|
| `CellFont` | Cell font | `Segoe UI`, 14 |
| `HeaderFont` | Header font | `Segoe UI`, 14, bold |
| `CellPaddingX` | Left and right padding of cells | 4 |
| `CellPaddingY` | Top and bottom padding of cells | 4 |
| `HeaderPadding` | Header padding | 4 |
| `SortArrowWidth` | Width left in the header for the sort triangle | 18 |
| `HeaderFilterHeight` | Height of the filter input box below the header | 26 |
| `FooterHeight` | Height of the pagination bar | 34 |
| `ResizeHandleWidth` | Width of the area at the edge of a header where you can resize the column | 6 |
| `GroupIndent` | Indent for each group level | 20 |
| `StripedRows` | Whether to change the background color of every other row | `true` |
| `HoverHighlight` | Whether to change the color of the row under the mouse | `true` |

Row height is decided by the height of `CellFont` and `CellPaddingY`. A row with wrapped text or an image is made taller to fit it.
For a fixed height for every row, use `TableOptions.RowHeight`.

`GridTheme.Midnight` is a theme with dark colors for `Background`, `Border`, the headers, rows, groups, calculations, pagination bar, sort triangles, `PlaceholderText` and `Link`.
Fonts and sizes are the same as the default.

### WPF: border and template

The WPF `GridControl` is a control with a template (`Control`).
The default template puts the part that draws the table and the scroll bars inside a border (`Border`).

You can change the border color and thickness with the control's properties.
`BorderBrush`, `BorderThickness`, `Padding` and `Background` are passed to the template.

[!code-xml[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/ThemeWindow.xaml#grid)]

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/ThemeWindow.xaml.cs#code)]

To change the shape of the border or the scroll bars, replace the template with a style.

[!code-xml[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/GridControlStyle.xaml#style)]

| Template part name | Type | Required |
|---|---|---|
| `PART_Surface` | `Gridulator.Wpf.Primitives.GridSurface` | Required. The table is drawn here |
| `PART_VerticalScrollBar` | `ScrollBar` | Optional |
| `PART_HorizontalScrollBar` | `ScrollBar` | Optional |

The scroll bars are shown only when needed (`GridControl` switches their `Visibility`).
The part names are also available as constants, such as `GridControl.SurfacePartName`.

### Avalonia: border and control theme

The Avalonia `GridControl` is a control with a template (`TemplatedControl`).
Its default look is `GridControl.DefaultTheme` (a `ControlTheme`).

You can change the border color, thickness and corner radius with the control's properties.
`BorderBrush`, `BorderThickness`, `CornerRadius`, `Padding` and `Background` are passed to the template.

[!code-xml[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Features/ThemeWindow.axaml#grid)]

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Features/ThemeWindow.axaml.cs#code)]

To replace the template, put a `ControlTheme` keyed by the `GridControl` type in the app or window resources.
If you put it in `Application.Resources` in `App.axaml`, it applies to every `GridControl`.

[!code-xml[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Features/GridControlTheme.axaml#theme)]

The part names and their roles are the same as in WPF (the type of `PART_Surface` is `Gridulator.Avalonia.Primitives.GridSurface`).
If you set a `ControlTheme` directly on the control's `Theme` property, that one is used.

In Avalonia, be careful: there are two kinds of "theme".

- `GridControl.Theme`: the Avalonia `ControlTheme` (border and template)
- `GridTable.Theme`: the Gridulator `GridTheme` (colors and fonts inside the table)

### WinForms

The WinForms `GridControl` has no template.
Its look is set with `GridTable.Theme`.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.WinForms/Features/ThemeForm.cs#code)]

`BackColor` is used only before a table is loaded with `Load`. After the table is shown, it is painted with `GridTheme.Background`.
The text of the input box shown while editing follows `CellFont`.

### High DPI (display scaling)

WPF and Avalonia need no settings, because the UI draws for the scaling.

In WinForms, when the app is made DPI-aware, `GridControl` draws for the scaling.
It also redraws when you move the window to a monitor with different scaling.

On .NET 8 and later, set it at the start of `Main`.

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.WinForms/Features/ThemeForm.cs#highdpi)]

On .NET Framework 4.7.2, set it in `App.config` and `app.manifest`.

[!code-xml[](../../../samples/Docs/En/Gridulator.Docs.En.WinForms/App.config)]

[!code-xml[](../../../samples/Docs/En/Gridulator.Docs.En.WinForms/app.manifest)]

Set `app.manifest` with the project's `ApplicationManifest`.

## Notes

- If you change properties of a theme after it has been set on a table, the table is not redrawn right away. Row heights are not recalculated either.
  After changing a theme, set it on `Theme` again. Setting `Theme` recalculates row heights and column widths and redraws.
- `GridTheme.Default` and `GridTheme.Midnight` return a new copy each time. Changing it does not affect other tables.
- Each table has its own theme. There is no setting to change the default theme for the whole app. Set `Theme` each time you create a table.
- `TableOptions` has no theme setting. Set `GridTable.Theme` after `Load`.
- WPF `Style` and Avalonia `ControlTheme` cannot change cell colors or fonts. Use `GridTheme`.
- On a PC that does not have the specified font, another font is used.
- There are no images for the WPF template, the Avalonia `ControlTheme`, or the WinForms example on this page. The inside of the table looks the same as in the images above.
