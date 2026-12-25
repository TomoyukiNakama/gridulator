using System.Windows;
using System.Windows.Controls;

namespace Gridulator.Docs.Wpf.Features;

/// <summary>Feature guide "Menus and popups": a popup that shows WPF controls.</summary>
public static class PopupControlExample
{
    public static void Configure(TableOptions options)
    {
        // <popupcontrol>
        options.RowClickPopupFunction = c =>
        {
            var product = (Product)c.Row!.Data;
            var add = new Button { Content = "Add 10 to stock", Margin = new Thickness(0, 6, 0, 0) };
            add.Click += (_, _) => product.Stock += 10;

            // A control of the UI is shown in the popup as it is
            return new StackPanel
            {
                Children = { new TextBlock { Text = product.Name, FontWeight = FontWeights.Bold }, add },
            };
        };
        // </popupcontrol>
    }
}
