using System.Windows.Forms;
using Gridulator.Rendering;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Features;

/// <summary>機能ガイド「見た目（テーマ）」の WinForms の例。</summary>
public class ThemeForm : Form
{
    public ThemeForm()
    {
        // <code>
        var grid = new GridControl { Dock = DockStyle.Fill };
        Controls.Add(grid);
        var table = grid.Load(new TableOptions { Data = ProductCatalog.Create(), AutoColumns = true });

        // セルの色と文字は、表の Theme で決める
        table.Theme = GridTheme.Midnight;
        // </code>
    }

    /// <summary>Main の最初に呼ぶ（Application.Run より前）。</summary>
    public static void ConfigureHighDpi()
    {
        // <highdpi>
#if NET
        // .NET 8 以降: モニターごとの DPI に合わせて描く
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
#endif
        // .NET Framework では、App.config と app.manifest で設定する
        Application.EnableVisualStyles();
        // </highdpi>
    }
}
