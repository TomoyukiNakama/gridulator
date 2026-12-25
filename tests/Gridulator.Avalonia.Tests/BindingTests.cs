using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Controls;
using Avalonia.Threading;
using Gridulator.Avalonia;

namespace Gridulator.Avalonia.Tests;

/// <summary>ItemsSource with change notification on the headless UI thread.</summary>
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

    private static void Ui(Action action) => GridControlTests.RunOnUi(action);

    private static ObservableCollection<Product> Products() => new()
    {
        new Product { Name = "Apple", Stock = 3 },
        new Product { Name = "Banana", Stock = 5 },
    };

    [Fact]
    public void ItemsSource_creates_columns_and_follows_the_collection() => Ui(() =>
    {
        var products = Products();
        var grid = new GridControl { ItemsSource = products };
        var window = new Window { Width = 800, Height = 400, Content = grid };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        Assert.Equal(new[] { "Name", "Stock", "Subscribers" }, grid.Table!.GetColumns().Select(c => c.Field));
        products.Insert(0, new Product { Name = "Cherry" });
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new object[] { "Cherry", "Apple", "Banana" }, grid.View!.Rows.OfType<Row>().Select(r => r.GetValue("Name")));

        grid.Table.DeleteRow(grid.Table.GetRows()[0]);
        Assert.Equal(2, products.Count);
        window.Close();
    });

    [Fact]
    public void Property_change_from_a_worker_thread_is_shown_after_dispatch() => Ui(() =>
    {
        var products = Products();
        var grid = new GridControl { ItemsSource = products };
        var window = new Window { Content = grid };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        var updated = 0;
        grid.Table!.RowUpdated += (_, _) => updated++;

        var worker = new Thread(() => products[1].Stock = 9);
        worker.Start();
        worker.Join();
        Assert.Equal(0, updated);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, updated);

        Exception? error = null;
        worker = new Thread(() =>
        {
            try
            {
                products.Add(new Product());
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        worker.Start();
        worker.Join();
        Assert.Contains("Make the change on the UI thread", Assert.IsType<InvalidOperationException>(error).Message, StringComparison.Ordinal);
        window.Close();
    });

    [Fact]
    public void Detaching_releases_the_source_and_attaching_again_catches_up() => Ui(() =>
    {
        var products = Products();
        var grid = new GridControl { ItemsSource = products };
        var window = new Window { Content = grid };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, products[0].Subscribers);

        window.Content = null;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, products[0].Subscribers);
        products.Add(new Product { Name = "later" });

        window.Content = grid;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(3, grid.Table!.GetDataCount());
        window.Close();
    });

    public sealed class ViewModel
    {
        public ObservableCollection<Product> Items { get; set; } = Products();
    }

    [Fact]
    public void ClearData_empties_the_bound_collection_and_keeps_the_binding() => Ui(() =>
    {
        // Issue #46: ClearData used to switch the grid to no data and silently stop following the view model.
        var vm = new ViewModel();
        var grid = new GridControl { DataContext = vm };
        grid.Bind(GridControl.ItemsSourceProperty, new global::Avalonia.Data.Binding(nameof(ViewModel.Items)));
        var window = new Window { Content = grid };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        grid.Table!.ClearData();
        Assert.Empty(vm.Items);
        Assert.Same(vm.Items, grid.ItemsSource);
        vm.Items.Add(new Product { Name = "Cherry" });
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, grid.Table.GetDataCount());
        window.Close();
    });

    [Fact]
    public void SetData_switches_ItemsSource_and_keeps_the_binding() => Ui(() =>
    {
        var vm = new ViewModel();
        var grid = new GridControl { DataContext = vm };
        grid.Bind(GridControl.ItemsSourceProperty, new global::Avalonia.Data.Binding(nameof(ViewModel.Items)));
        var window = new Window { Content = grid };
        window.Show();
        Dispatcher.UIThread.RunJobs();

        var other = new ObservableCollection<Product> { new() { Name = "Other" } };
        grid.Table!.SetData(other);
        Assert.Same(other, grid.ItemsSource);
        other.Add(new Product { Name = "More" });
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, grid.Table.GetDataCount());

        // The binding still works: a new collection from the view model is shown again.
        grid.DataContext = new ViewModel();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(new object[] { "Apple", "Banana" }, grid.Table.GetRows().Select(r => r.GetValue("Name")));
        window.Close();
    });

    private static int CollectionSubscribers<T>(ObservableCollection<T> collection) =>
        (typeof(ObservableCollection<T>).GetField("CollectionChanged", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(collection) as Delegate)?.GetInvocationList().Length ?? 0;

    /// <summary>
    /// Avalonia's headless platform keeps closed windows (even a plain Border) reachable for a while, so a GC check
    /// here would test Avalonia, not the grid. What the grid controls is that the source no longer references it;
    /// that a table without references is collected is tested in Core (ReactiveDataTests).
    /// </summary>
    [Fact]
    public void Closed_window_leaves_no_handlers_on_the_collection_or_its_items() => Ui(() =>
    {
        var products = Products();
        var grid = new GridControl { ItemsSource = products };
        var window = new Window { Content = grid };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(1, CollectionSubscribers(products));

        window.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(0, CollectionSubscribers(products));
        Assert.All(products, p => Assert.Equal(0, p.Subscribers));
    });
}
