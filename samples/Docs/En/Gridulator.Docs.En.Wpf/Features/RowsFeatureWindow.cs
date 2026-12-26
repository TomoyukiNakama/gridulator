using System.Windows;
using Gridulator.Rendering;
using Gridulator.Wpf;

namespace Gridulator.Docs.Wpf.Features;

/// <summary>Example for the "Adding, deleting and updating rows" feature guide that uses the control.</summary>
public class RowsFeatureWindow : Window
{
    private readonly GridControl _grid = new();

    public RowsFeatureWindow()
    {
        Content = _grid;
        _grid.Load(new TableOptions { Data = ProductCatalog.Create(), AutoColumns = true });
    }

    public GridTable LoadOptions(TableOptions options)
    {
        // <load>
        // The same in WinForms, WPF and Avalonia
        GridTable table = _grid.Load(options);
        // </load>
        return table;
    }

    public void AddAndShow(Product product)
    {
        // <scroll>
        var row = _grid.Table!.AddRow(product);

        // Scroll until the added row is visible. ScrollPosition.Center puts the row in the middle
        _grid.ScrollToRow(row, ScrollPosition.Center);
        // </scroll>
    }
}
