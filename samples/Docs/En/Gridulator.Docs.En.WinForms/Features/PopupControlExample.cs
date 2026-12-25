using System.Drawing;

namespace Gridulator.Docs.WinForms.Features;

/// <summary>Feature guide "Menus and popups": a popup that shows WinForms controls.</summary>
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
            var add = new Button { Text = "Add 10 to stock", AutoSize = true };
            add.Click += (_, _) => product.Stock += 10;
            panel.Controls.Add(add);

            // A control of the UI is shown in the popup as it is
            return panel;
        };
        // </popupcontrol>
    }
}
