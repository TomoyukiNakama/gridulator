using System.Drawing;

namespace Gridulator.Docs.WinForms.Features;

/// <summary>機能ガイド「メニューとポップアップ」: WinForms のコントロールを出すポップアップ。</summary>
public static class PopupControlExample
{
    public static void Configure(TableOptions options)
    {
        // <popupcontrol>
        options.RowClickPopupFunction = c =>
        {
            var product = (Product)c.Row!.Data;
            var panel = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Padding = new Padding(6) };
            panel.Controls.Add(new Label { Text = product.Name, AutoSize = true, Font = new Font(panel.Font, FontStyle.Bold) });
            var add = new Button { Text = "在庫を 10 個増やす", AutoSize = true };
            add.Click += (_, _) => product.Stock += 10;
            panel.Controls.Add(add);

            // UI のコントロールを返すと、そのままポップアップに出る
            return panel;
        };
        // </popupcontrol>
    }
}
