using System.Drawing;
using System.Drawing.Imaging;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Gridulator.Docs.WinForms.Tutorial;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms;

/// <summary>
/// Usage: <c>Gridulator.Docs.En.WinForms [step] [--snapshot image.png]</c>.
/// Steps: display / columns / sortfilter / edit / binding / datatable.
/// --snapshot takes an image for the documentation: it shows the form off-screen without taking focus, saves it as PNG and exits.
/// </summary>
internal static class Program
{
    private static readonly Dictionary<string, Func<Form>> Steps = new()
    {
        ["display"] = () => new DisplayForm(),
        ["columns"] = () => new ColumnsForm(),
        ["sortfilter"] = () => new SortFilterForm(),
        ["edit"] = () => new EditForm(),
        ["binding"] = () => new BindingForm(),
        ["datatable"] = () => new DataTableForm(),
    };

    [STAThread]
    private static void Main(string[] args)
    {
#if NET
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
#endif
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        var step = args.FirstOrDefault(Steps.ContainsKey) ?? "display";
        var i = Array.IndexOf(args, "--snapshot");
        if (i < 0 || i + 1 >= args.Length)
        {
            Application.Run(Steps[step]());
            return;
        }

        using var form = Steps[step]();
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-32000, -32000);
        form.ShowInTaskbar = false;
        ShowWindow(form.Handle, 4); // SW_SHOWNOACTIVATE: show without taking focus
        form.Visible = true;
        Application.DoEvents();
        Prepare(step, form);
        for (var n = 0; n < 5; n++) Application.DoEvents();
        // Form.DrawToBitmap also draws the window frame, so draw the child controls of the client area one by one
        using (var client = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
        {
            using (var g = Graphics.FromImage(client))
            {
                g.Clear(form.BackColor);
                foreach (Control c in form.Controls.Cast<Control>().Reverse())
                {
                    using var part = new Bitmap(Math.Max(1, c.Width), Math.Max(1, c.Height));
                    c.DrawToBitmap(part, new Rectangle(Point.Empty, c.Size));
                    g.DrawImage(part, c.Location);
                }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(args[i + 1]))!);
            client.Save(args[i + 1], ImageFormat.Png);
        }

        form.Close();
    }

    /// <summary>Sets up the state after user actions, for the images (not tutorial code).</summary>
    private static void Prepare(string step, Form form)
    {
        var grid = form.Controls.OfType<GridControl>().First();
        var table = grid.Table!;
        switch (step)
        {
            case "sortfilter":
                table.Filter.SetHeaderFilterValue(table.GetColumn("Category")!, "Fruit");
                break;
            case "edit":
                table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("Price")!);
                break;
            case "binding":
                form.GetType().GetMethod("OnAdd", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(form, new object?[] { null, EventArgs.Empty });
                Application.DoEvents();
                var display = table.GetRows(RowRange.Display);
                var added = display[display.Count - 1];
                grid.ScrollToRow(added);
                table.Edit.BeginEdit(added.GetCell("Price")!);
                table.Edit.Commit("150");
                break;
        }
    }

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}
