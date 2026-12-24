using System.Reflection;
using Gridulator.Data;

namespace Gridulator.Docs.Features;

/// <summary>
/// 機能ガイド（docs/site/features）の 1 つの例。文書には各クラスの <c>// &lt;name&gt;</c> の部分を取り込む。
/// UI に依存しないので、3 つの UI の文書用プロジェクトすべてでコンパイルされる。
/// 画像と出力は Gridulator.Docs.Wpf の <c>--features</c> で作る。
/// </summary>
public abstract class DocExample
{
    /// <summary>画像と出力のファイル名（拡張子なし）。例: "sorting-basic"。</summary>
    public abstract string Name { get; }

    /// <summary>画像の幅（DIP）。</summary>
    public virtual int Width => 440;

    /// <summary>画像の高さ（DIP）。</summary>
    public virtual int Height => 330;

    /// <summary>画像を撮るか。出力だけの例では false にする。</summary>
    public virtual bool HasImage => true;

    /// <summary>表の設定。コントロールの <c>Load</c> に渡される。</summary>
    public abstract TableOptions CreateOptions();

    /// <summary>表を作った後に、コードから行う操作（文書に載せる操作）。</summary>
    public virtual void AfterLoad(GridTable table)
    {
    }

    /// <summary>画像のために、利用者の操作の後の状態を作る（文書には載せない）。</summary>
    public virtual void Prepare(GridTable table)
    {
    }

    /// <summary>文書に載せる文字の出力（CSV など）。なければ null。</summary>
    public virtual string? Output(GridTable table) => null;

    /// <summary>このアセンブリにあるすべての例。</summary>
    public static IReadOnlyList<DocExample> All() =>
        typeof(DocExample).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(DocExample).IsAssignableFrom(t))
            .Select(t => (DocExample)Activator.CreateInstance(t)!)
            .OrderBy(e => e.Name, StringComparer.Ordinal)
            .ToList();

    /// <summary>商品の列（機能ガイドの例で共通に使う）。</summary>
    // <columns>
    protected static List<ColumnDefinition> ProductColumns() => new()
    {
        new ColumnDefinition("コード", "Code") { Width = 80 },
        new ColumnDefinition("商品名", "Name") { Width = 150 },
        new ColumnDefinition("分類", "Category"),
        new ColumnDefinition("価格", "Price") { HozAlign = HorizontalAlign.Right },
        new ColumnDefinition("在庫", "Stock") { HozAlign = HorizontalAlign.Right },
    };
    // </columns>
}
