# Data tree

## What you can do

- Show data that has child rows as a tree. Child rows appear indented just below their parent row.
- Child rows can have child rows of their own, to any depth.
- Rows that have children show an expand/collapse button (⊞ and ⊟). Click it to show or hide the child rows.
- Choose which rows start expanded.
- Expand and collapse rows, and add or delete child rows, from code.

## Minimal code

Put the child rows in one property of the data (one key for a dictionary) as a collection.
This example uses the class below. Category rows and product rows use the same class.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/DataTreeExamples.cs#item)]

This is the data. "Other" has no children.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/DataTreeExamples.cs#data)]

Set `DataTree` to `true`, and write the name of the property that holds the child rows in `DataTreeChildField`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/DataTreeExamples.cs#basic)]

## Result

![A grid with products indented under each category, and two more varieties indented under Grapes](../images/features/data-tree-basic.png)

The expand/collapse button and the indent appear in the leftmost column.
A line that shows the link to the parent (a branch line) appears in front of each child row.

## Common settings

### Look, and which rows start expanded

[!code-csharp[](../../../samples/Docs/En/Shared/Features/DataTreeExamples.cs#options)]

![A grid with only the top level expanded, a larger indent, and no branch lines](../images/features/data-tree-options.png)

`DataTreeStartExpandedFunction` takes a function that receives the row (`Row`) and its level (the top level is 0), and returns `true` if the row should start expanded.
This example expands only the top level, so "Grapes" stays collapsed.

### Table settings

| `TableOptions` setting | Meaning | Default |
|---|---|---|
| `DataTree` | Whether to show the data as a tree | `false` |
| `DataTreeChildField` | Name of the property (the key for a dictionary) that holds the child rows | `"_children"` |
| `DataTreeStartExpanded` | Whether all rows that have children start expanded | `false` |
| `DataTreeStartExpandedFunction` | A function that decides, row by row, whether the row starts expanded. Takes priority over `DataTreeStartExpanded` | None |
| `DataTreeChildIndent` | The indent width per level | `9` |
| `DataTreeBranchElement` | Whether to draw a branch line in front of child rows | `true` |
| `DataTreeElementColumn` | Field name of the column that shows the expand/collapse button and the indent | None (the leftmost column) |
| `DataTreeFilter` | Whether to filter child rows too | `true` |
| `DataTreeSort` | Whether to sort child rows too | `true` |
| `DataTreeSelectPropagate` | Whether selecting a row selects all rows under it (and deselecting deselects them) | `false` |
| `DataTreeChildColumnCalcs` | Whether the child rows that are shown are included in [calculation rows](calculations.md) | `false` |
| `DataTreeExpandElement` | Text drawn instead of the button of a collapsed row (such as `"▶"`) | None (a box with a plus) |
| `DataTreeCollapseElement` | Text drawn instead of the button of an expanded row (such as `"▼"`) | None (a box with a minus) |

The value of the child property is handled like this:

- If it is a collection (`List<T>`, `ObservableCollection<T>`, an array and so on), each element becomes one child row.
- If it is an object that is not a collection, it becomes one child row.
- If it is `null`, there are no children.
- **An empty collection still shows the expand/collapse button.** Use `null` for rows without children.

### Selecting and calculating child rows together

[!code-csharp[](../../../samples/Docs/En/Shared/Features/DataTreeExamples.cs#select)]

![Fruit and all rows under it are selected, the buttons are drawn as the ▶ and ▼ characters, and the stock total is 48](../images/features/data-tree-select.png)

- With `DataTreeSelectPropagate`, rows under a collapsed row are selected too. In the image, the two rows under Grapes are also selected (they are collapsed, so you cannot see them).
- With `DataTreeChildColumnCalcs`, only the child rows that are shown are calculated. Rows under a collapsed row and rows hidden by a filter are not. The total of 48 in the image does not include the two kinds of grapes.
- `DataTreeExpandElement` and `DataTreeCollapseElement` take text only. Images cannot be drawn.

### Working from code

[!code-csharp[](../../../samples/Docs/En/Shared/Features/DataTreeExamples.cs#code)]

The `RowExpanded` and `RowCollapsed` events of `DataTree` are raised every time a row is expanded or collapsed.
They are events of `GridTable.DataTree`, not of `GridTable`.

[!code-csharp[](../../../samples/Docs/En/Shared/Features/DataTreeExamples.cs#event)]

This is the output of the two pieces of code above.
"Melon" was added and then deleted, so at the end there are 3 children again.

[!code-text[](output/data-tree-code.txt)]

| Row (`Row`) member | Meaning |
|---|---|
| `TreeExpand()`, `TreeCollapse()`, `TreeToggle()` | Expand, collapse, toggle |
| `IsTreeExpanded` | Whether the row is expanded |
| `HasTreeChildren` | Whether the row has children |
| `TreeChildren` | The child rows |
| `TreeLevel` | The level. The top level is 0 |
| `TreeParent` | The parent row. `null` for the top level |
| `Delete()` | Deletes the row. For a child row, it is also removed from the parent data's collection |

| `DataTree` member | Meaning |
|---|---|
| `AddChild(parent row, data, top)` | Adds a child row and returns the new row. If `top` is `true`, the row is added at the start; if `false` (default), at the end. It is also added to the parent data's collection |
| `Expand(row)`, `Collapse(row)`, `Toggle(row)` | Expand, collapse, toggle |
| `GetChildren(row)` | The child rows |
| `HasChildren(row)` | Whether the row has children |
| `RowExpanded`, `RowCollapsed` | Events raised when a row is expanded or collapsed |

## Notes

- Clicking the expand/collapse button does not select the row. It does not start editing either.
- `GetRows()` and `GetRows(RowRange.Active)` return only the top-level rows. To get child rows, follow `TreeChildren`, or use `GetRows(RowRange.Display)` (the rows displayed now).
- Filtering decides for each row by that row's own values. When a parent row is hidden by a filter, its child rows are hidden too. A child row that matches the filter is not shown if its parent does not match.
- When `DataTreeFilter` is `true`, child rows are filtered with the same condition. If you filter on a parent row's value, child rows that do not match are hidden.
- Sorting happens among the child rows that have the same parent.
- `AddChild` does not expand the parent row. If the parent is collapsed, the new row is not visible.
- When all child rows are deleted, the parent's property becomes `null` (for a dictionary, the key is removed), and the parent row is collapsed.
- When the child collection is an `ObservableCollection<T>` or a `BindingList<T>`, adding, removing or replacing items in it changes the child rows right away. Changes of a child item's properties (`INotifyPropertyChanged`) are shown right away too, like for the top-level collection.
  Setting the child property to another collection (with `INotifyPropertyChanged`) also changes the child rows.
  The rows of the children that stay keep their expanded state and selection.
  This needs `TableOptions.ReactiveData` (on by default) and a top-level collection that the grid follows (see [data binding](binding.md)).
- Changing a `List<T>` or an array directly does not change the grid's rows. To add a child row, use `AddChild`; to delete one, use `Delete()`.
- The number of displayed rows changes with the expanded state and the number of child rows. In [pagination](pagination.md), child rows count as one row each.
- Child rows are not included in [calculation rows](calculations.md) unless `DataTreeChildColumnCalcs` is `true`.
- `Selection.SelectAll()` and Ctrl + A select only the top-level rows. Child rows can be selected by clicking.
- When the child property is `null`, `AddChild` creates a new collection of the property's type and puts it in the property.
  For `ObservableCollection<T>` and other classes, it creates that class. For `IList<T>`, `ICollection<T>` and `IEnumerable<T>`, it creates `List<T>`.
  For an array (`T[]`), it creates a new array. Adding to or deleting from an array replaces it with a new array.
- The expand/collapse button cannot be changed to an image. Only text is supported.
