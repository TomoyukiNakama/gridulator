using System.Collections.ObjectModel;

namespace Gridulator.Docs;

/// <summary>Product data used by the documentation examples (always the same).</summary>
public static class ProductCatalog
{
    private static readonly (string Category, string[] Names)[] Groups =
    {
        ("Fruit", new[] { "Apple", "Mandarin", "Banana", "Grapes", "Peach", "Strawberry", "Kiwi", "Melon" }),
        ("Vegetables", new[] { "Cabbage", "Carrot", "Onion", "Tomato", "Cucumber", "Eggplant", "Green pepper" }),
        ("Drinks", new[] { "Green tea", "Barley tea", "Coffee", "Orange juice", "Sparkling water", "Milk" }),
        ("Snacks", new[] { "Rice crackers", "Chocolate", "Cookies", "Potato chips", "Pretzels" }),
    };

    /// <summary>Creates 26 products.</summary>
    public static ObservableCollection<Product> Create()
    {
        var products = new ObservableCollection<Product>();
        var n = 0;
        foreach (var (category, names) in Groups)
        {
            foreach (var name in names)
            {
                n++;
                products.Add(new Product
                {
                    Code = $"P-{n:000}",
                    Name = name,
                    Category = category,
                    Price = 80 + (n * 37 % 23 * 20),
                    Stock = n % 5 == 0 ? 0 : n * 13 % 40,
                    Discontinued = n % 9 == 0,
                    ReleaseDate = new DateTime(2020, 1, 1).AddDays(n * 47),
                });
            }
        }

        return products;
    }
}
