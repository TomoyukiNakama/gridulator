using System.Data;
using System.Drawing;
using System.Windows.Forms;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Tutorial;

public class DataTableForm : Form
{
    public DataTableForm()
    {
        Text = "Products (DataTable)";
        ClientSize = new Size(600, 300);
        var grid = new GridControl { Dock = DockStyle.Fill };
        Controls.Add(grid);

        // <datatable>
        var table = new DataTable();
        table.Columns.Add("Code", typeof(string));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Price", typeof(decimal));
        table.Rows.Add("P-001", "Apple", 360m);
        table.Rows.Add("P-002", "Mandarin", 180m);
        table.Rows.Add("P-003", "Banana", DBNull.Value);

        // You can pass a DataTable as is. The grid columns are made from the DataTable columns
        grid.DataSource = table;
        // </datatable>
    }
}
