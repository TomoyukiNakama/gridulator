using System.Windows;
using Gridulator.Rendering;

namespace Gridulator.Docs.Wpf.Features;

/// <summary>WPF example for the "Appearance (themes)" feature guide.</summary>
public partial class ThemeWindow : Window
{
    public ThemeWindow()
    {
        InitializeComponent();

        // <code>
        var table = Grid.Load(new TableOptions { Data = ProductCatalog.Create(), AutoColumns = true });

        // The cell colors and fonts are set by the table's Theme
        table.Theme = GridTheme.Midnight;
        // </code>
    }
}
