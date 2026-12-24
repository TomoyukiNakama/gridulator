using Avalonia.Controls;
using Gridulator.Rendering;

namespace Gridulator.Docs.Avalonia.Features;

/// <summary>機能ガイド「見た目（テーマ）」の Avalonia の例。</summary>
public partial class ThemeWindow : Window
{
    public ThemeWindow()
    {
        InitializeComponent();

        // <code>
        var table = Grid.Load(new TableOptions { Data = ProductCatalog.Create(), AutoColumns = true });

        // セルの色と文字は、表の Theme で決める
        table.Theme = GridTheme.Midnight;
        // </code>
    }
}
