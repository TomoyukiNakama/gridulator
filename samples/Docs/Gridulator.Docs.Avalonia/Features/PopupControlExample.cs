using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Gridulator.Docs.Avalonia.Features;

/// <summary>機能ガイド「メニューとポップアップ」: Avalonia のコントロールを出すポップアップ。</summary>
public static class PopupControlExample
{
    public static void Configure(TableOptions options)
    {
        // <popupcontrol>
        options.RowClickPopupFunction = c =>
        {
            var product = (Product)c.Row!.Data;
            var add = new Button { Content = "在庫を 10 個増やす", Margin = new Thickness(0, 6, 0, 0) };
            add.Click += (_, _) => product.Stock += 10;

            // UI のコントロールを返すと、そのままポップアップに出る
            return new StackPanel
            {
                Children = { new TextBlock { Text = product.Name, FontWeight = FontWeight.Bold }, add },
            };
        };
        // </popupcontrol>
    }
}
