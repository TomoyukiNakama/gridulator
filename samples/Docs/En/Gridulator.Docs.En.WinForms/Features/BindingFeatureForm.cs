using System.ComponentModel;
using System.Data;
using System.Windows.Forms;
using Gridulator.WinForms;

namespace Gridulator.Docs.WinForms.Features;

/// <summary>機能ガイド「データ連動」の WinForms の例。</summary>
public class BindingFeatureForm : Form
{
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };

    // <bindinglist>
    // BindingList は、追加・削除と、項目のプロパティの変更を知らせる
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

        // BindingSource を通して渡すと、BindingSource の Filter も表に効く
        var source = new BindingSource { DataSource = table };
        _grid.DataSource = source;
        source.Filter = "Price > 200";
        // </bindingsource>
    }

    // <thread>
    public async void OnLoadInBackground(object? sender, EventArgs e)
    {
        // 時間のかかる読み込みは別スレッドで行う
        var loaded = await Task.Run(() => ProductCatalog.Create().ToList());

        // リストへの追加は UI スレッドで行う。
        // await の後は UI スレッドに戻っているので、そのまま Add してよい
        foreach (var product in loaded) _products.Add(product);
    }

    public void AddFromWorkerThread(Product product)
    {
        // 別スレッドのコードから足すときは、Invoke で UI スレッドに渡す
        Invoke(new Action(() => _products.Add(product)));
    }
    // </thread>
}
