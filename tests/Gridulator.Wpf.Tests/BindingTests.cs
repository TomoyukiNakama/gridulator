using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Data;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using Gridulator.Wpf;

namespace Gridulator.Wpf.Tests;

/// <summary>ItemsSource with change notification, hosted in an invisible HwndSource so Loaded/Unloaded happen.</summary>
public class BindingTests
{
    public sealed class Product : INotifyPropertyChanged
    {
        private int _stock;

        public event PropertyChangedEventHandler? PropertyChanged;

        public string Name { get; set; } = string.Empty;

        public int Stock
        {
            get => _stock;
            set
            {
                _stock = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Stock)));
            }
        }

        public int Subscribers => PropertyChanged?.GetInvocationList().Length ?? 0;
    }

    private static void Sta(Action action)
    {
        ExceptionDispatchInfo? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                error = ExceptionDispatchInfo.Capture(ex);
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        error?.Throw();
    }

    private static void Flush() => Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(() => { }));

    private static HwndSource Host(UIElement content)
    {
        var source = new HwndSource(new HwndSourceParameters("GridulatorBindingTest") { Width = 800, Height = 400, WindowStyle = 0 })
        {
            RootVisual = new Border { Width = 800, Height = 400, Child = content },
        };
        Flush();
        return source;
    }

    private static ObservableCollection<Product> Products() => new()
    {
        new Product { Name = "Apple", Stock = 3 },
        new Product { Name = "Banana", Stock = 5 },
    };

    [Fact]
    public void ItemsSource_creates_columns_and_follows_the_collection() => Sta(() =>
    {
        var products = Products();
        var grid = new GridControl { ItemsSource = products };
        using var host = Host(grid);

        Assert.Equal(new[] { "Name", "Stock", "Subscribers" }, grid.Table!.GetColumns().Select(c => c.Field));
        products.Add(new Product { Name = "Cherry" });
        Flush();
        Assert.Equal(3, grid.View!.Rows.Count); // what the control draws
        products.RemoveAt(0);
        Flush();
        Assert.Equal(new object[] { "Banana", "Cherry" }, grid.View!.Rows.OfType<Row>().Select(r => r.GetValue("Name")));
    });

    [Fact]
    public void Grid_edits_reach_the_bound_items() => Sta(() =>
    {
        var products = Products();
        var grid = new GridControl();
        grid.Load(new TableOptions { Columns = { new ColumnDefinition("Name", "Name") { Editor = "input" }, new ColumnDefinition("Stock", "Stock") { Editor = "number" } } });
        grid.ItemsSource = products;
        using var host = Host(grid);

        var cell = grid.Table!.GetRows()[0].GetCell("Stock")!;
        grid.Controller!.BeginEdit(cell, null);
        Children(grid).OfType<TextBox>().Single().Text = "42";
        Assert.True(((Gridulator.Input.IGridHost)grid.Surface!).CommitActiveEditor());
        Assert.Equal(42, products[0].Stock);

        grid.Table.DeleteRow(grid.Table.GetRows()[1]);
        Assert.Single(products);
    });

    [Fact]
    public void DataTable_view_can_be_bound() => Sta(() =>
    {
        var dt = new DataTable();
        dt.Columns.Add("Code", typeof(string));
        dt.Columns.Add("Price", typeof(decimal));
        dt.Rows.Add("A-1", 10m);
        var grid = new GridControl { ItemsSource = dt.DefaultView };
        using var host = Host(grid);

        Assert.Equal(new[] { "Code", "Price" }, grid.Table!.GetColumns().Select(c => c.Field));
        dt.Rows.Add("B-2", 20m);
        Flush();
        Assert.Equal(2, grid.View!.Rows.Count);
    });

    [Fact]
    public void Collection_change_from_a_worker_thread_throws() => Sta(() =>
    {
        var products = Products();
        var grid = new GridControl { ItemsSource = products };
        using var host = Host(grid);

        Exception? error = null;
        var worker = new Thread(() =>
        {
            try
            {
                products.Add(new Product { Name = "x" });
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        worker.Start();
        worker.Join();
        var ex = Assert.IsType<InvalidOperationException>(error);
        Assert.Contains("Make the change on the UI thread", ex.Message, StringComparison.Ordinal);
        Flush();
        Assert.Equal(3, grid.View!.Rows.Count); // caught up on the UI thread
    });

    [Fact]
    public void Property_change_from_a_worker_thread_is_shown_after_dispatch() => Sta(() =>
    {
        var products = Products();
        var grid = new GridControl { ItemsSource = products };
        using var host = Host(grid);
        var updated = 0;
        grid.Table!.RowUpdated += (_, _) => updated++;

        var worker = new Thread(() =>
        {
            products[0].Stock = 10;
            products[0].Stock = 11;
        });
        worker.Start();
        worker.Join();
        Assert.Equal(0, updated);
        Flush();
        Assert.Equal(1, updated);
    });

    [Fact]
    public void Unloading_releases_the_source_and_loading_again_catches_up() => Sta(() =>
    {
        var products = Products();
        var grid = new GridControl { ItemsSource = products };
        var host = Host(grid);
        var border = (Border)host.RootVisual;
        Assert.Equal(1, products[0].Subscribers);

        border.Child = null;
        Flush();
        Assert.Equal(0, products[0].Subscribers);
        products.Add(new Product { Name = "later" });

        border.Child = grid;
        Flush();
        Assert.Equal(3, grid.Table!.GetDataCount());
        host.Dispose();
    });

    public sealed class ViewModel
    {
        public ObservableCollection<Product> Items { get; set; } = Products();
    }

    [Fact]
    public void ClearData_empties_the_bound_collection_and_keeps_the_binding() => Sta(() =>
    {
        // Issue #46: ClearData used to switch the grid to no data and silently stop following the view model.
        var vm = new ViewModel();
        var grid = new GridControl { DataContext = vm };
        grid.SetBinding(GridControl.ItemsSourceProperty, new System.Windows.Data.Binding(nameof(ViewModel.Items)));
        using var host = Host(grid);

        grid.Table!.ClearData();
        Assert.Empty(vm.Items);
        Assert.Same(vm.Items, grid.ItemsSource);
        vm.Items.Add(new Product { Name = "Cherry" });
        Flush();
        Assert.Equal(1, grid.Table.GetDataCount());
    });

    [Fact]
    public void SetData_switches_ItemsSource_and_keeps_the_binding() => Sta(() =>
    {
        var vm = new ViewModel();
        var grid = new GridControl { DataContext = vm };
        grid.SetBinding(GridControl.ItemsSourceProperty, new System.Windows.Data.Binding(nameof(ViewModel.Items)));
        using var host = Host(grid);

        var other = new ObservableCollection<Product> { new() { Name = "Other" } };
        grid.Table!.SetData(other);
        Assert.Same(other, grid.ItemsSource); // ItemsSource names what the grid shows
        Assert.NotNull(System.Windows.Data.BindingOperations.GetBindingExpression(grid, GridControl.ItemsSourceProperty));
        other.Add(new Product { Name = "More" });
        Flush();
        Assert.Equal(2, grid.Table.GetDataCount());

        // The binding still works: a new collection from the view model is shown again.
        grid.DataContext = new ViewModel();
        Flush();
        Assert.Equal(new object[] { "Apple", "Banana" }, grid.Table.GetRows().Select(r => r.GetValue("Name")));
    });

    [Fact]
    public void ItemsSource_is_left_alone_when_the_table_is_used_without_it() => Sta(() =>
    {
        var grid = new GridControl();
        grid.Load(new TableOptions { AutoColumns = true });
        using var host = Host(grid);
        grid.Table!.SetData(Products());
        Assert.Null(grid.ItemsSource);
    });

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference ShowAndRemove(ObservableCollection<Product> products, Border root)
    {
        var grid = new GridControl { ItemsSource = products };
        root.Child = grid;
        Flush();
        root.Child = null;
        Flush();
        return new WeakReference(grid);
    }

    [Fact]
    public void Removed_control_is_not_kept_alive_by_a_long_lived_collection() => Sta(() =>
    {
        var products = Products();
        var root = new Border();
        using var host = Host(root);
        var reference = ShowAndRemove(products, root);
        for (var i = 0; i < 5 && reference.IsAlive; i++)
        {
            Flush();
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
        }

        Assert.False(reference.IsAlive);
        GC.KeepAlive(products);
    });

    private static IEnumerable<DependencyObject> Children(DependencyObject parent)
    {
        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            yield return child;
            foreach (var d in Children(child)) yield return d;
        }
    }
}
