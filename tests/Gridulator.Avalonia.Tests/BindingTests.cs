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
