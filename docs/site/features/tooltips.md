# Tooltips

## What you can do

- Show a tooltip (a small window with an explanation) when the mouse is over a cell.
- Show the text shown in the cell as it is. This lets the user read all of a text that is cut off because the column is narrow.
- Write a function to show different text for each cell, or no tooltip.
- Set a tooltip for when the mouse is over a header.

Tooltips are not shown unless you set them.

## Minimal code

Write the cell tooltip in `ColumnDefinition.Tooltip`, and the header tooltip in `ColumnDefinition.HeaderTooltip`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/TooltipsExamples.cs#basic)]

For `Tooltip`, write a function that takes the cell (`Cell`) and returns text.
No tooltip is shown for a cell where it returns null or an empty string.

`ColumnDefinition.ValueTooltip` is a ready-made function that returns the text shown in the cell (the text after [formatters](formatters.md) are applied).

## Result

A tooltip is shown only while the mouse is over the cell, so there is no image.
Instead, here is the tooltip text shown for each cell of the first 5 rows with the code above. No tooltip is shown for cells marked "(none)".

[!code-text[](output/tooltips-basic.txt)]

When you put the mouse on the header of the Price column, "Price including tax" is shown.

## Common settings

| `ColumnDefinition` setting | Meaning | Default |
|---|---|---|
| `Tooltip` | A function that returns the tooltip text of a cell. Use `ColumnDefinition.ValueTooltip` to show the text shown in the cell | None (not shown) |
| `HeaderTooltip` | The tooltip text of the header | None (not shown) |

You can also show a tooltip on a column group header, with `HeaderTooltip` of the group's `ColumnDefinition`.

## Notes

- Tooltips use the standard tooltip of WinForms / WPF / Avalonia. The delay before they appear and their look follow the standard of each UI.
- No tooltip is shown while a mouse button is pressed (for example, while dragging).
- With `ValueTooltip`, columns with formatters that draw shapes (stars, bars, checks and so on) show the value text, not the shape. For example, `"star"` shows the number of stars, and `"tickCross"` shows `true` or `false`.
- The `Tooltip` function is called each time the mouse moves. Do not do heavy work in it.
- A header tooltip can only be fixed text. It cannot be decided by a function.
