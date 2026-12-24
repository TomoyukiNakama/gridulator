using System.Collections.ObjectModel;

namespace Gridulator.Docs.Features;

/// <summary>データ連動: TableOptions.Data に渡したコレクションを変える。</summary>
public sealed class BindingData : DocExample
{
    public override string Name => "binding-data";

    public override int Height => 260;

    // <data>
    private readonly ObservableCollection<Product> _products = ProductCatalog.Create();

    public override TableOptions CreateOptions() => new()
    {
        // ItemsSource や DataSource を使わず、TableOptions.Data に直接渡しても連動する
        Data = _products,
        Columns = ProductColumns(),
    };
    // </data>

    public override void AfterLoad(GridTable table)
    {
        // <changes>
        // 先頭に足す → 表の先頭に行が増える
        _products.Insert(0, new Product { Code = "N-001", Name = "新しい商品", Category = "果物", Price = 100 });

        // 消す → 表からも消える（みかん）
        _products.RemoveAt(2);

        // プロパティを変える → そのセルが描き直される（りんごの価格）
        _products[1].Price = 9800;
        // </changes>
    }
}

/// <summary>データ連動: ReactiveData = false のとき。</summary>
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
        // コレクションの変更を追いかけず、表の変更も書き戻さない
        ReactiveData = false,
        // </off>
    };

    public override string? Output(GridTable table)
    {
        _products.Add(new Product { Code = "N-001", Name = "新しい商品" });
        var afterAdd = table.GetDataCount();
        table.GetRow("P-001")!.Delete();
        return $"コレクションに足した後の表: {afterAdd} 行\n表で消した後のコレクション: {_products.Count} 件\n";
    }
}
