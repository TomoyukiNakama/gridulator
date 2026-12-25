using Avalonia.Controls;
using Gridulator.Avalonia;

namespace Gridulator.Docs.Avalonia.Features;

/// <summary>機能ガイド「イベント」: コンテキストメニュー、マウスの下のセル、フォーカスのあるセル（Avalonia）。</summary>
public static class MouseExample
{
    public static void Attach(GridControl grid, TextBlock status)
    {
        // <contextmenu>
        var menu = new ContextMenu();
        var deleteItem = new MenuItem { Header = "行を削除" };
        menu.Items.Add(deleteItem);
        Row? target = null;
        deleteItem.Click += (_, _) =>
        {
            if (target is not null) grid.Table!.DeleteRow(target);
        };

        grid.Table!.RowContextMenu += (_, e) =>
        {
            target = e.Row;
            menu.Open(grid); // マウスの位置に開く
        };
        // </contextmenu>

        // <hittest>
        grid.PointerMoved += (_, e) =>
        {
            // コントロールから見た位置を渡す
            var cell = grid.GetCellAt(e.GetPosition(grid));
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
