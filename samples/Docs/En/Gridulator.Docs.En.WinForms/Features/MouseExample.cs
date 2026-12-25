using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Features;

/// <summary>Feature guide "Events": a context menu, the cell under the mouse and the focused cell (WinForms).</summary>
public static class MouseExample
{
    public static void Attach(GridControl grid, Label status)
    {
        // <contextmenu>
        var menu = new ContextMenuStrip();
        Row? target = null;
        menu.Items.Add("Delete row", null, (_, _) =>
        {
            if (target is not null) grid.Table!.DeleteRow(target);
        });

        grid.Table!.RowContextMenu += (_, e) =>
        {
            target = e.Row;
            menu.Show(Cursor.Position);
        };
        // </contextmenu>

        // <hittest>
        grid.MouseMove += (_, e) =>
        {
            // e.Location is in the control's coordinates (pixels)
            var cell = grid.GetCellAt(e.Location);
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
