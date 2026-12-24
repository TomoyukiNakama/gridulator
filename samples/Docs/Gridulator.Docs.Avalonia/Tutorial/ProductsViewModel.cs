using System.Collections.ObjectModel;

namespace Gridulator.Docs.Avalonia.Tutorial;

// <viewmodel>
/// <summary>画面に渡すデータ。グリッドは Products を表示する。</summary>
public class ProductsViewModel
{
    public ObservableCollection<Product> Products { get; } = ProductCatalog.Create();
}
// </viewmodel>
