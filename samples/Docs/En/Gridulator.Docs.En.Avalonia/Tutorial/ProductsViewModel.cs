using System.Collections.ObjectModel;

namespace Gridulator.Docs.Avalonia.Tutorial;

// <viewmodel>
/// <summary>The data given to the window. The grid shows Products.</summary>
public class ProductsViewModel
{
    public ObservableCollection<Product> Products { get; } = ProductCatalog.Create();
}
// </viewmodel>
