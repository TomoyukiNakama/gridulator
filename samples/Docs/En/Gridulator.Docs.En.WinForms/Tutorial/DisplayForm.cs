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
        Text = "Products";
        ClientSize = new Size(900, 450);

        var grid = new GridControl { Dock = DockStyle.Fill };
        Controls.Add(grid);

        // BindingList is a list that reports when items are added or removed
        grid.DataSource = new BindingList<Product>(ProductCatalog.Create().ToList());
    }
}
// </code>
