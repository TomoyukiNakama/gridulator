using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Gridulator.Samples.Wpf;

public partial class App : Application
{
    /// <summary>
    /// Normal start shows the demo. <c>--snapshot &lt;file.png&gt; [scenario]</c> renders the grid to a PNG and exits.
    /// </summary>
    private void OnStartup(object sender, StartupEventArgs e)
    {
        var window = new MainWindow();
        if (e.Args.Length >= 2 && e.Args[0] == "--snapshot")
        {
            window.ShowActivated = false;
            window.Show();
            var table = window.Table;
            switch (e.Args.Length >= 3 ? e.Args[2] : "default")
            {
                case "group":
                    table.Groups.SetGroupBy("gender");
                    break;
                case "page":
                    table.Pages.SetEnabled(true);
                    break;
                case "frozen":
                    table.Pages.SetEnabled(true);
                    DemoData.SetTopRowsFrozen(table, true);
                    break;
                case "notes":
                    DemoData.SetNotesVisible(table, true);
                    break;
                case "staredit":
                    table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("rating")!);
                    break;
                case "rangeedit":
                    DemoData.SetProgressSlider(table, true);
                    table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("progress")!);
                    break;
                case "progressedit":
                    table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("progress")!);
                    break;
                case "dateedit":
                    table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("dob")!);
                    break;
                case "fitdata":
                    DemoData.SetFitDataTable(table, true);
                    break;
                case "midnight":
                    table.Theme = Rendering.GridTheme.Midnight;
                    break;
                case "moverows":
                    DemoData.SetMovableRows(table, true);
                    break;
                case "responsive":
                    DemoData.SetResponsive(table, true);
                    break;
                case "ranges":
                    DemoData.ShowRangeExample(table);
                    break;
                case "select":
                    table.Selection.SelectRows(table.GetRows(RowRange.Display).Take(3));
                    table.Filter.SetHeaderFilterValue(table.GetColumn("name")!, "a");
                    break;
            }

            window.UpdateLayout();
            Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Render);
            var grid = window.Grid;
            var dpi = VisualTreeHelper.GetDpi(grid);
            var bitmap = new RenderTargetBitmap((int)Math.Ceiling(grid.ActualWidth * dpi.DpiScaleX), (int)Math.Ceiling(grid.ActualHeight * dpi.DpiScaleY),
                dpi.PixelsPerInchX, dpi.PixelsPerInchY, PixelFormats.Pbgra32);
            // RenderTargetBitmap applies the element's offset inside its parent; draw it through a VisualBrush at (0,0) instead.
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(new VisualBrush(grid), null, new Rect(0, 0, grid.ActualWidth, grid.ActualHeight));
            }

            bitmap.Render(visual);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var stream = File.Create(e.Args[1])) encoder.Save(stream);
            Shutdown(0);
            return;
        }

        window.Show();
    }
}
