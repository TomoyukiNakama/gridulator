using System.Windows.Forms;
using Gridulator.Rendering;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Features;

/// <summary>WinForms example for the "Appearance (themes)" feature guide.</summary>
public class ThemeForm : Form
{
    public ThemeForm()
    {
        // <code>
        var grid = new GridControl { Dock = DockStyle.Fill };
        Controls.Add(grid);
        var table = grid.Load(new TableOptions { Data = ProductCatalog.Create(), AutoColumns = true });

        // The cell colors and fonts are set by the table's Theme
        table.Theme = GridTheme.Midnight;
        // </code>
    }

    /// <summary>Call at the start of Main (before Application.Run).</summary>
    public static void ConfigureHighDpi()
    {
        // <highdpi>
#if NET
        // .NET 8 and later: draw for the DPI of each monitor
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
#endif
        // On .NET Framework, set it in App.config and app.manifest
        Application.EnableVisualStyles();
        // </highdpi>
    }
}
