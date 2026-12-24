using Gridulator.Modules;

namespace Gridulator.Docs.Features;

/// <summary>表示言語: 表の文言の例で共通に使う設定（ページ分け、グループ、見出しの絞り込み）。</summary>
internal static class LocalizationSample
{
    public static TableOptions Create()
    {
        var columns = ProductColumnsWithFilter();
        return new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = columns,
            GroupBy = new List<string> { "Category" },
            Pagination = true,
            PaginationSize = 6,
            PaginationCounter = "rows",
        };
    }

    private static List<ColumnDefinition> ProductColumnsWithFilter() => new()
    {
        new ColumnDefinition("コード", "Code") { Width = 80 },
        new ColumnDefinition("商品名", "Name") { Width = 150, HeaderFilter = "input" },
        new ColumnDefinition("分類", "Category"),
        new ColumnDefinition("価格", "Price") { HozAlign = HorizontalAlign.Right },
        new ColumnDefinition("在庫", "Stock") { HozAlign = HorizontalAlign.Right },
    };
}

/// <summary>表示言語: 何も指定しないとき（英語）。</summary>
public sealed class LocalizationDefault : DocExample
{
    public override string Name => "localization-default";

    public override int Width => 560;

    public override TableOptions CreateOptions() => LocalizationSample.Create();
}

/// <summary>表示言語: 日本語にする。</summary>
public sealed class LocalizationJa : DocExample
{
    public override string Name => "localization-ja";

    public override int Width => 560;

    public override TableOptions CreateOptions()
    {
        var options = LocalizationSample.Create();

        // <ja>
        // 表の文言を日本語にする
        options.Locale = "ja";
        // </ja>
        return options;
    }
}

/// <summary>表示言語: 文言の一部を自分で決める。</summary>
public sealed class LocalizationCustom : DocExample
{
    public override string Name => "localization-custom";

    public override int Width => 560;

    public override TableOptions CreateOptions()
    {
        // <custom>
        // 日本語の文言を写して、ページ分けのボタンだけを記号に変える。
        // 表を作る前に、一度だけ行う（アプリ全体の表に効く）
        if (!LocalizeModule.Languages.ContainsKey("ja-symbols"))
        {
            var texts = new Dictionary<string, string>(LocalizeModule.Languages["ja"])
            {
                ["pagination|first"] = "≪",
                ["pagination|prev"] = "‹",
                ["pagination|next"] = "›",
                ["pagination|last"] = "≫",
            };
            LocalizeModule.Languages["ja-symbols"] = texts;
        }

        var options = LocalizationSample.Create();
        options.Locale = "ja-symbols";
        // </custom>
        return options;
    }
}
