using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Tutorial;

// <code>
public class DisplayForm : Form
{
    public DisplayForm()
    {
        Text = "商品一覧";
        ClientSize = new Size(900, 450);

        var grid = new GridControl { Dock = DockStyle.Fill };
        Controls.Add(grid);

        // BindingList は、追加や削除を知らせてくれるリスト
        grid.DataSource = new BindingList<Product>(ProductCatalog.Create().ToList());
    }
}
// </code>
