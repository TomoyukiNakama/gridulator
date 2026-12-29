using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Gridulator.Docs.Tracker.WinForms;

/// <summary>
/// 起動: <c>Gridulator.Docs.Tracker.WinForms [--snapshot 画像.png 場面]</c>。
/// --snapshot は文書の画像を撮るためのもので、一時ファイルのデータベースを使い、画面の外で撮って終了する。
/// </summary>
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
#if NET
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
#endif
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        var i = Array.IndexOf(args, "--snapshot");
        if (i < 0 || i + 2 >= args.Length)
        {
            // <start>
            // データベースのファイルは、実行ファイルと同じフォルダーに置く
            Application.Run(new MainForm(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tracker.db")));
            // </start>
            return;
        }

        using var form = new MainForm(Scenes.CreateTemporaryDatabase());
        form.StartPosition = FormStartPosition.Manual;
        form.Location = new Point(-32000, -32000);
        form.ShowInTaskbar = false;
        ShowWindow(form.Handle, 4); // SW_SHOWNOACTIVATE
        form.Visible = true;
        Application.DoEvents();
        form.PrepareScene(args[i + 2]);
        for (var n = 0; n < 5; n++) Application.DoEvents();

        // Form.DrawToBitmap は枠も含めて描くので、クライアント領域の子コントロールを 1 つずつ描く
        using (var client = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
        {
            using (var g = Graphics.FromImage(client))
            {
                g.Clear(form.BackColor);
                foreach (var c in form.Controls.Cast<Control>().Reverse())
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

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
}
