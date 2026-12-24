using System.Collections.ObjectModel;
using System.Data;
using System.Windows;
using Gridulator.Wpf;

namespace Gridulator.Docs.Wpf.Features;

/// <summary>WPF example for the "Data binding" feature guide (a window built in code only).</summary>
public class BindingFeatureWindow : Window
{
    private readonly GridControl _grid = new();
    private readonly ObservableCollection<Product> _products = ProductCatalog.Create();

    public BindingFeatureWindow()
    {
        Content = _grid;

        // <code>
        // Instead of {Binding} in XAML, you can set ItemsSource in code
        _grid.ItemsSource = _products;
        // </code>
    }

    public void ShowDataTable()
    {
        // <datatable>
        var table = new DataTable();
        table.Columns.Add("Code", typeof(string));
        table.Columns.Add("Name", typeof(string));
        table.Columns.Add("Price", typeof(decimal));
        table.Rows.Add("P-001", "Apple", 360m);
        table.Rows.Add("P-002", "Mandarin", DBNull.Value);

        // Pass a DataView (DefaultView), not the DataTable, to ItemsSource in WPF
        _grid.ItemsSource = table.DefaultView;
        // </datatable>
    }

    // <thread>
    public async void OnLoadInBackground(object sender, RoutedEventArgs e)
    {
        // Do slow loading on another thread
        var loaded = await Task.Run(() => ProductCatalog.Create().ToList());

        // Add to the collection on the UI thread.
        // After await you are back on the UI thread, so you can call Add directly
        foreach (var product in loaded) _products.Add(product);
    }

    public void AddFromWorkerThread(Product product)
    {
        // When adding from code on another thread, hand it to the UI thread with Dispatcher
        Dispatcher.Invoke(() => _products.Add(product));
    }
    // </thread>
}
