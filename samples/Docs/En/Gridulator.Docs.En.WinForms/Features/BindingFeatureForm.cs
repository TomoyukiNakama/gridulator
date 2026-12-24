using System.ComponentModel;
using System.Data;
using System.Windows.Forms;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Features;

/// <summary>WinForms example for the "Data binding" feature guide.</summary>
public class BindingFeatureForm : Form
{
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };

    // <bindinglist>
    // BindingList reports adds, removes and changes to item properties
    private readonly BindingList<Product> _products = new(ProductCatalog.Create().ToList());
    // </bindinglist>

    public BindingFeatureForm()
    {
        Controls.Add(_grid);

        // <code>
        _grid.DataSource = _products;
        // </code>
    }

    public void ShowBindingSource()
    {
        // <bindingsource>
        var table = new DataTable();
        table.Columns.Add("Code", typeof(string));
        table.Columns.Add("Price", typeof(decimal));
        table.Rows.Add("P-001", 360m);
        table.Rows.Add("P-002", 180m);

        // When passed through a BindingSource, the BindingSource's Filter also applies to the table
        var source = new BindingSource { DataSource = table };
        _grid.DataSource = source;
        source.Filter = "Price > 200";
        // </bindingsource>
    }

    // <thread>
    public async void OnLoadInBackground(object? sender, EventArgs e)
    {
        // Do slow loading on another thread
        var loaded = await Task.Run(() => ProductCatalog.Create().ToList());

        // Add to the list on the UI thread.
        // After await you are back on the UI thread, so you can call Add directly
        foreach (var product in loaded) _products.Add(product);
    }

    public void AddFromWorkerThread(Product product)
    {
        // When adding from code on another thread, hand it to the UI thread with Invoke
        Invoke(new Action(() => _products.Add(product)));
    }
    // </thread>
}
