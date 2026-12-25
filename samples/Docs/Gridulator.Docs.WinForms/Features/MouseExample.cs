using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Features;

/// <summary>機能ガイド「イベント」: コンテキストメニュー、マウスの下のセル、フォーカスのあるセル（WinForms）。</summary>
public static class MouseExample
{
    public static void Attach(GridControl grid, Label status)
    {
        // <contextmenu>
        var menu = new ContextMenuStrip();
        Row? target = null;
        menu.Items.Add("行を削除", null, (_, _) =>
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
            // e.Location はコントロールの座標（ピクセル）
            var cell = grid.GetCellAt(e.Location);
            status.Text = cell is null ? string.Empty : $"{cell.Column.Title}: {cell.Value}";
        };
        // </hittest>

        // <focus>
        // 先頭の行の商品名のセルにフォーカスを移す（見える所までスクロールする）
        var first = grid.Table.GetRows(RowRange.Display)[0];
        grid.FocusedCell = first.GetCell("Name");

        // フォーカスのあるセルがないときは null
        Cell? focused = grid.FocusedCell;
        // </focus>
    }
}
