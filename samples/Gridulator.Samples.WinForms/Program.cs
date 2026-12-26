using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Gridulator.Samples.WinForms;

internal static class Program
{
    /// <summary>
    /// Starts the demo. <c>--snapshot &lt;file.png&gt; [scenario]</c> renders the grid to a PNG and exits
    /// (used to check rendering without a person looking at the screen).
    /// </summary>
    [STAThread]
    private static int Main(string[] args)
    {
#if NET
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
#endif
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        if (args.Length >= 2 && args[0] == "--snapshot")
        {
            using var form = new MainForm();
            form.Show();
            Snapshot.Apply(form, args.Length >= 3 ? args[2] : "default");
            Application.DoEvents();
            using var bitmap = form.GridControl.RenderToBitmap();
            bitmap.Save(args[1], ImageFormat.Png);
            form.Close();
            return 0;
        }

        Application.Run(new MainForm());
        return 0;
    }
}

internal static class Snapshot
{
    public static void Apply(MainForm form, string scenario)
    {
        var grid = form.Grid;
        switch (scenario)
        {
            case "group":
                grid.Groups.SetGroupBy("gender");
                break;
            case "page":
                grid.Pages.SetEnabled(true);
                break;
            case "frozen":
                grid.Pages.SetEnabled(true);
                DemoData.SetTopRowsFrozen(grid, true);
                break;
            case "notes":
                DemoData.SetNotesVisible(grid, true);
                break;
            case "staredit":
                grid.Edit.BeginEdit(grid.GetRows(RowRange.Display)[1].GetCell("rating")!);
                break;
            case "rangeedit":
                DemoData.SetProgressSlider(grid, true);
                grid.Edit.BeginEdit(grid.GetRows(RowRange.Display)[1].GetCell("progress")!);
                break;
            case "progressedit":
                grid.Edit.BeginEdit(grid.GetRows(RowRange.Display)[1].GetCell("progress")!);
                break;
            case "dateedit":
                grid.Edit.BeginEdit(grid.GetRows(RowRange.Display)[1].GetCell("dob")!);
                break;
            case "fitdata":
                DemoData.SetFitDataTable(grid, true);
                break;
            case "midnight":
                grid.Theme = Rendering.GridTheme.Midnight;
                break;
            case "tree":
                form.GridControl.DataSource = null; // the tree has its own rows, not the bound list
                var tree = form.GridControl.Load(DemoData.CreateTreeOptions());
                tree.GetRows()[0].TreeChildren[1].TreeCollapse();
                break;
            case "moverows":
                DemoData.SetMovableRows(grid, true);
                break;
            case "responsive":
                form.Width = 700;
                DemoData.SetResponsive(grid, true);
                break;
            case "ranges":
                DemoData.ShowRangeExample(grid);
                break;
            case "select":
                grid.Selection.SelectRows(grid.GetRows(RowRange.Display).Take(3));
                grid.Filter.SetHeaderFilterValue(grid.GetColumn("name")!, "a");
                break;
        }
    }
}
