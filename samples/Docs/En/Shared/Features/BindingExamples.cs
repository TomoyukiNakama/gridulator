using System.Collections.ObjectModel;

namespace Gridulator.Docs.Features;

/// <summary>Data binding: change the collection passed to TableOptions.Data.</summary>
public sealed class BindingData : DocExample
{
    public override string Name => "binding-data";

    // The English column titles are wider, so the image is wider than the default 440 to show the Stock column.
    public override int Width => 480;

    public override int Height => 260;

    // <data>
    private readonly ObservableCollection<Product> _products = ProductCatalog.Create();

    public override TableOptions CreateOptions() => new()
    {
        // Passing it straight to TableOptions.Data, without ItemsSource or DataSource, also keeps them in sync
        Data = _products,
        Columns = ProductColumns(),
    };
    // </data>

    public override void AfterLoad(GridTable table)
    {
        // <changes>
        // Insert at the start -> a row appears at the top of the table
        _products.Insert(0, new Product { Code = "N-001", Name = "New product", Category = "Fruit", Price = 100 });

        // Remove -> the row disappears from the table too (Mandarin)
        _products.RemoveAt(2);

        // Change a property -> that cell is redrawn (the price of Apple)
        _products[1].Price = 9800;
        // </changes>
    }
}

/// <summary>Data binding: when ReactiveData = false.</summary>
public sealed class BindingReactiveOff : DocExample
{
    public override string Name => "binding-reactive-off";

    public override bool HasImage => false;

    private readonly ObservableCollection<Product> _products = ProductCatalog.Create();

    public override TableOptions CreateOptions() => new()
    {
        Data = _products,
        Columns = ProductColumns(),
        Index = "Code",

        // <off>
        // Do not follow changes to the collection, and do not write table changes back
        ReactiveData = false,
        // </off>
    };

    public override string? Output(GridTable table)
    {
        _products.Add(new Product { Code = "N-001", Name = "New product" });
        var afterAdd = table.GetDataCount();
        table.GetRow("P-001")!.Delete();
        return $"Table after adding to the collection: {afterAdd} rows\nCollection after deleting in the table: {_products.Count} items\n";
    }
}
