using System.Windows.Controls;
using Gridulator.Wpf;

namespace Gridulator.Docs.Wpf.Features;

/// <summary>Feature guide "Events": a context menu, the cell under the mouse and the focused cell (WPF).</summary>
public static class MouseExample
{
    public static void Attach(GridControl grid, TextBlock status)
    {
        // <contextmenu>
        var menu = new ContextMenu { PlacementTarget = grid };
        var deleteItem = new MenuItem { Header = "Delete row" };
        menu.Items.Add(deleteItem);
        Row? target = null;
        deleteItem.Click += (_, _) =>
        {
            if (target is not null) grid.Table!.DeleteRow(target);
        };

        grid.Table!.RowContextMenu += (_, e) =>
        {
            target = e.Row;
            menu.IsOpen = true; // opens at the mouse position
        };
        // </contextmenu>

        // <hittest>
        grid.MouseMove += (_, e) =>
        {
            // Pass the position relative to the control
            var cell = grid.GetCellAt(e.GetPosition(grid));
            status.Text = cell is null ? string.Empty : $"{cell.Column.Title}: {cell.Value}";
        };
        // </hittest>

        // <focus>
        // Focus the Name cell of the first row (and scroll it into view)
        var first = grid.Table.GetRows(RowRange.Display)[0];
        grid.FocusedCell = first.GetCell("Name");

        // null when no cell has the focus
        Cell? focused = grid.FocusedCell;
        // </focus>
    }
}
