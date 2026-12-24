using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Tutorial;

public class DataTableForm : Form
{
    public DataTableForm()
    {
        Text = "商品一覧（DataTable）";
        ClientSize = new Size(600, 300);
        var grid = new GridControl { Dock = DockStyle.Fill };
        Controls.Add(grid);

        // <datatable>
        var table = new DataTable();
        table.Columns.Add("Code", typeof(string));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Price", typeof(decimal));
        table.Rows.Add("P-001", "りんご", 360m);
        table.Rows.Add("P-002", "みかん", 180m);
        table.Rows.Add("P-003", "バナナ", DBNull.Value);

        // DataTable をそのまま渡せる。列は DataTable の列から作られる
        grid.DataSource = table;
        // </datatable>
    }
}
