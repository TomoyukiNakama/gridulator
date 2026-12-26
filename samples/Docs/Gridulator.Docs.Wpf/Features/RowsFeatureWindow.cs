using System.Windows;
using Gridulator.Rendering;
using Gridulator.Wpf;

namespace Gridulator.Docs.Wpf.Features;

/// <summary>機能ガイド「行の追加・削除・更新」の、コントロールを使う例。</summary>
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
        // WinForms / WPF / Avalonia で共通
        GridTable table = _grid.Load(options);
        // </load>
        return table;
    }

    public void AddAndShow(Product product)
    {
        // <scroll>
        var row = _grid.Table!.AddRow(product);

        // 足した行が見える所までスクロールする。ScrollPosition.Center は、行を真ん中に出す
        _grid.ScrollToRow(row, ScrollPosition.Center);
        // </scroll>
    }
}
