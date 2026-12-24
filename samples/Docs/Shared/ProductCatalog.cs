using System.Collections.ObjectModel;

namespace Gridulator.Docs;

/// <summary>文書の例で使う商品データ（毎回同じ内容）。</summary>
public static class ProductCatalog
{
    private static readonly (string Category, string[] Names)[] Groups =
    {
        ("果物", new[] { "りんご", "みかん", "バナナ", "ぶどう", "もも", "いちご", "キウイ", "メロン" }),
        ("野菜", new[] { "キャベツ", "にんじん", "たまねぎ", "トマト", "きゅうり", "なす", "ピーマン" }),
        ("飲料", new[] { "緑茶", "麦茶", "コーヒー", "オレンジジュース", "炭酸水", "牛乳" }),
        ("菓子", new[] { "せんべい", "チョコレート", "クッキー", "ポテトチップス", "羊かん" }),
    };

    /// <summary>26 件の商品を作る。</summary>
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
