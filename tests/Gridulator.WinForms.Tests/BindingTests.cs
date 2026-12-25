using System.ComponentModel;
using System.Data;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using Gridulator.WinForms;

namespace Gridulator.WinForms.Tests;

/// <summary>DataSource: DataTable, BindingSource and BindingList, as with DataGridView.</summary>
public class BindingTests
{
    private static DataTable Products()
    {
        var dt = new DataTable();
        dt.Columns.Add("Code", typeof(string));
        dt.Columns.Add("Price", typeof(decimal));
        dt.Rows.Add("A-1", 10m);
        dt.Rows.Add("B-2", 20m);
        return dt;
    }

    [Fact]
    public void DataTable_is_shown_and_followed()
    {
        var dt = Products();
        using var grid = new GridControl { Size = new System.Drawing.Size(600, 300), DataSource = dt };
        Assert.Equal(new[] { "Code", "Price" }, grid.Table!.GetColumns().Select(c => c.Field));

        dt.Rows.Add("C-3", 30m);
        Application.DoEvents();
        Assert.Equal(3, grid.View!.Rows.Count);

        grid.Table.UpdateRow(grid.Table.GetRows()[0], new Dictionary<string, object?> { ["Price"] = "15" });
        Assert.Equal(15m, dt.Rows[0]["Price"]);
    }

    [Fact]
    public void BindingSource_filter_and_list_changes_are_followed()
    {
        var dt = Products();
        var source = new BindingSource { DataSource = dt };
        using var grid = new GridControl { DataSource = source };
        source.Filter = "Price > 15";
        Application.DoEvents();
        Assert.Equal(new object[] { "B-2" }, grid.Table!.GetRows().Select(r => r.GetValue("Code")));
    }

    [Fact]
    public void ClearData_empties_the_bound_table_and_keeps_DataSource()
    {
        // Issue #46: ClearData used to switch the grid to no data and silently stop following the DataTable.
        var dt = Products();
        using var grid = new GridControl { DataSource = dt };
        grid.Table!.ClearData();
        Assert.Empty(dt.DefaultView);
        Assert.Same(dt, grid.DataSource);
        dt.Rows.Add("C-3", 30m);
        Application.DoEvents();
        Assert.Equal(1, grid.Table.GetDataCount());
    }

    [Fact]
    public void SetData_switches_DataSource()
    {
        var dt = Products();
        using var grid = new GridControl { DataSource = dt };
        var other = new BindingList<Item> { new() { Name = "x" } };
        grid.Table!.SetData(other);
        Assert.Same(other, grid.DataSource);
        grid.Table.SetData(dt.DefaultView); // the DataTable's own list: DataSource names the list now
        Assert.Same(dt.DefaultView, grid.DataSource);
    }

    [Fact]
    public void ClearData_on_a_plain_list_clears_DataSource()
    {
        var list = new List<Item> { new() { Name = "x" } };
        using var grid = new GridControl { DataSource = list };
        grid.Table!.ClearData();
        Assert.Single(list); // a list without change notification is never changed by the grid
        Assert.Null(grid.DataSource);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference CreateAndDispose(BindingList<Item> items)
    {
        var grid = new GridControl { DataSource = items };
        grid.Dispose();
        return new WeakReference(grid);
    }

    public sealed class Item : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;

        public string Name { get; set; } = string.Empty;

        public void Touch() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Name)));
    }

    [Fact]
    public void Disposed_control_is_not_kept_alive_by_a_long_lived_list()
    {
        var items = new BindingList<Item> { new() { Name = "a" } };
        var reference = CreateAndDispose(items);
        for (var i = 0; i < 5 && reference.IsAlive; i++)
        {
            Application.DoEvents();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        Assert.False(reference.IsAlive);
        items.Add(new Item()); // nothing listens any more
        GC.KeepAlive(items);
    }

    [Fact]
    public void DataSource_rejects_objects_that_are_not_lists() =>
        Assert.Throws<ArgumentException>(() => new GridControl().DataSource = 42);
}
