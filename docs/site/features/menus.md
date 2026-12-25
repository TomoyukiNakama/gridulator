# Menus and popups

## What you can do

- Show a menu when a row, a cell, a column header or a group header is right-clicked, clicked or double-clicked.
- Show a menu button in a column header. Clicking it opens the column's menu.
- Use separators, greyed-out (disabled) items and submenus.
- Make the menu for each row or cell with a function, or show no menu for some of them.
- Show a popup (a small window that closes when you click elsewhere) with text, or with your own controls.

The menu is the context menu of each UI: `ContextMenuStrip` in WinForms, `ContextMenu` in WPF and Avalonia.
You set it up in the table options, so the code is the same in WinForms, WPF and Avalonia.
Nothing is shown unless you set a menu or popup option.

## Minimal code

Show a menu when a row is right-clicked.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/MenusExamples.cs#row)]

A menu is a list of `GridMenuItem`. `new GridMenuItem(label, action)` makes an item that runs `action` when it is chosen.
The action receives a `GridComponent`: the part of the table the menu was opened for.
For a row menu, `c.Row` is the row and `c.Cell` is the cell under the mouse.
`Status` is a text property of the example class. Replace it with a label on your own screen or similar.

## Result

Menus are separate windows that open on mouse actions, so they do not appear in the images of this guide.
The image below shows the menu buttons that `HeaderMenu` draws in the headers (see "[The header menu button](#the-header-menu-button)").

![A table with a menu button at the left of the Name and Category headers](../images/features/menus-header.png)

## Common settings

### Where menus open

Each place has a list setting and a function setting (the same name followed by `Function`).
The function makes the menu each time it opens. If both are set, the function is used.

`TableOptions` settings:

| Setting | When the menu opens | `c.Kind` |
|---|---|---|
| `RowContextMenu` | A data row is right-clicked | `Row` |
| `RowClickMenu` | A data row is clicked | `Row` |
| `RowDblClickMenu` | A data row is double-clicked | `Row` |
| `GroupContextMenu` | A group header is right-clicked ([Grouping](grouping.md)) | `Group` |
| `GroupClickMenu` | A group header is clicked | `Group` |
| `GroupDblClickMenu` | A group header is double-clicked | `Group` |

`ColumnDefinition` settings:

| Setting | When the menu opens | `c.Kind` |
|---|---|---|
| `HeaderMenu` | The menu button in the header is clicked | `Column` |
| `HeaderContextMenu` | The header is right-clicked | `Column` |
| `HeaderClickMenu` | The header is clicked | `Column` |
| `HeaderDblClickMenu` | The header is double-clicked | `Column` |
| `ContextMenu` | A cell of the column is right-clicked | `Cell` |
| `ClickMenu` | A cell of the column is clicked | `Cell` |
| `DblClickMenu` | A cell of the column is double-clicked | `Cell` |

The defaults are all `null` (no menu).
The menu opens at the mouse position. A right-click opens it when the button is released over the same place it was pressed.

### What the action receives

| `GridComponent` property | Value |
|---|---|
| `Kind` | `Cell`, `Row`, `Column` or `Group` |
| `Table` | The table (`GridTable`) |
| `Cell` | The cell. For a row menu, the cell under the mouse |
| `Row` | The data row (for `Cell` and `Row`) |
| `Column` | The column (for `Column` and `Cell`) |
| `Group` | The group (for `Group`) |

### Menu items

| `GridMenuItem` member | Meaning | Default |
|---|---|---|
| `Label` | The text of the item. Shown as plain text | `null` (empty) |
| `LabelFunction` | Makes the text from the `GridComponent`. Used instead of `Label` | `null` |
| `Action` | Runs when the item is chosen | `null` (nothing runs) |
| `Disabled` | `true` shows the item greyed out. Choosing it does nothing | `false` |
| `DisabledFunction` | Decides `Disabled` from the `GridComponent` | `null` |
| `Menu` | The items of a submenu. An item with a submenu opens it and does not run `Action` | `null` |
| `Separator` | `true` makes the item a separator line. `GridMenuItem.CreateSeparator()` makes one | `false` |

### A menu for each cell

With a function, you can change the items for each row or cell, or return `null` (or an empty list) to show no menu.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/MenusExamples.cs#cell)]

When a cell of the Stock column is right-clicked, the column's menu opens instead of the row menu.
If the column's function returns `null`, the row menu (`RowContextMenu`) opens if there is one.

### The header menu button

`HeaderMenu` draws a menu button (three dots) at the left of the header title.
Clicking the button opens the menu. It does not sort the column and does not raise `HeaderClick`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/MenusExamples.cs#header)]

Set `HeaderMenuIcon` to show your own text on the button instead of the three dots.
The column becomes wider by the width of the button when the width is decided by its contents.

### Opening from the keyboard

The context menu key, or Shift+F10, opens the menu of the focused cell (the cell with the focus frame) as if it were right-clicked.
The menu opens below the cell.

### Menu events

`GridTable` raises `MenuOpened` when a menu opens and `MenuClosed` when it closes (an item was chosen, or the menu was closed without choosing).
`e.Component` is the `GridComponent` the menu is for.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/MenusExamples.cs#events)]

### Popups

A popup shows content in a small window at the mouse position. It closes when you click elsewhere.
The settings have the same names as the menu settings, with `Popup` instead of `Menu`:
`RowContextPopup`, `RowClickPopup`, `RowDblClickPopup`, `GroupContextPopup`, `GroupClickPopup`, `GroupDblClickPopup` in `TableOptions`, and
`HeaderPopup`, `HeaderContextPopup`, `HeaderClickPopup`, `HeaderDblClickPopup`, `ContextPopup`, `ClickPopup`, `DblClickPopup` in `ColumnDefinition`.

The setting without `Function` is fixed text. The `Function` setting makes the content each time.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/MenusExamples.cs#popup)]

The function can also return a control of the UI. It is shown in the popup as it is.

WinForms (a `Control`):

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.WinForms/Features/PopupControlExample.cs#popupcontrol)]

WPF (a `UIElement`):

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/PopupControlExample.cs#popupcontrol)]

Avalonia (a `Control`):

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Features/PopupControlExample.cs#popupcontrol)]

Return `null` or an empty text to show no popup.
`HeaderPopup` also draws the header button (set its text with `HeaderPopupIcon`).
`GridTable` raises `PopupOpened` and `PopupClosed`, like the menu events.

## Notes

- Only one menu or popup opens for one mouse action. The cell's setting comes before the row's, and a menu comes before a popup.
  For example, if both `ContextMenu` of a column and `RowContextMenu` are set, right-clicking a cell of that column opens only the column's menu.
- A click menu (`ClickMenu`, `RowClickMenu`) does not stop row selection or the click events. It does stop editing:
  a click that opens a menu does not start editing the cell. A double-click menu also replaces editing started by a double-click.
- A header click menu opens after the column is sorted. A group header click menu opens after the group is expanded or collapsed.
  Set `TableOptions.GroupToggleOnHeaderClick` to `false` if you do not want the group to change.
- When a cell is being edited, the edit is finished before the menu opens. If validation stops it ([Validation](validation.md)), the menu does not open.
- A right-click does not select the row or move the focus.
- Labels and popup text are plain text. HTML is not supported. `&` (WinForms) and `_` (WPF, Avalonia) are shown as typed, not as access keys.
- If a column has both `HeaderMenu` and `HeaderPopup`, one button is drawn and it opens the menu.
- A control returned for a popup is given back when the popup closes, so you can return the same control again.
- Not supported: icons in menu items, check marks, keyboard shortcuts shown in items, opening a popup from code, and choosing where the menu or popup appears.
- The menu events of the "[Events](events.md)" page (`RowContextMenu`, `CellContextMenu`) are still raised before the menu opens.
