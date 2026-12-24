using System.Collections.ObjectModel;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Gridulator.Avalonia;

namespace Gridulator.Docs.Avalonia.Features;

/// <summary>Avalonia example for the "Data binding" feature guide (a window built in code only).</summary>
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

    // <thread>
    public async void OnLoadInBackground(object? sender, RoutedEventArgs e)
    {
        // Do slow loading on another thread
        var loaded = await Task.Run(() => ProductCatalog.Create().ToList());

        // Add to the collection on the UI thread.
        // After await you are back on the UI thread, so you can call Add directly
        foreach (var product in loaded) _products.Add(product);
    }

    public void AddFromWorkerThread(Product product)
    {
        // When adding from code on another thread, hand it to the UI thread with Dispatcher.UIThread
        Dispatcher.UIThread.Post(() => _products.Add(product));
    }
    // </thread>
}
