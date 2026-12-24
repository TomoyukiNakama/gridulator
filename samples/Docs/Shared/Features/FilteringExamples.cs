using Gridulator.Data;
using Gridulator.Modules;

namespace Gridulator.Docs.Features;

/// <summary>絞り込み: 最初から絞り込んでおく。</summary>
public sealed class FilteringInitial : DocExample
{
    public override string Name => "filtering-initial";

    public override TableOptions CreateOptions()
    {
        // <initial>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 分類が「果物」の行だけを表示する
            InitialFilter = new List<FilterSpec>
            {
                new("Category", "=", "果物"),
            },
        };
        // </initial>
        return options;
    }
}

/// <summary>絞り込み: コードから絞り込む。DataFiltered で結果を受け取る。</summary>
public sealed class FilteringCode : DocExample
{
    public override string Name => "filtering-code";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <event>
        table.DataFiltered += (_, e) =>
        {
            // e.Filters は今の絞り込み（見出しの絞り込みを含む）、e.Rows は残った行
            Log($"絞り込み: [{string.Join(", ", e.Filters)}] / 残りは {e.Rows.Count} 件");
        };
        // </event>

        // <code>
        // 価格が 200 より安い商品だけにする（それまでの絞り込みは消える）
        table.Filter.SetFilter("Price", "<", 200);

        // 条件を足す。在庫が 0 より多い、も満たす行だけが残る
        table.Filter.AddFilter("Stock", ">", 0);

        // 今の絞り込みを取り出す
        foreach (var filter in table.Filter.GetFilters())
        {
            Log($"{filter.Field} {filter.Type} {filter.Value}");
        }

        // 条件を 1 つ外す。項目名、比べ方、値が同じものが外れる
        table.Filter.RemoveFilter("Stock", ">", 0);

        // 絞り込みをすべて外す
        table.Filter.ClearFilter();

        // 表は絞り込まずに、条件に合う行のデータだけを取り出す
        var sweets = table.Filter.SearchData("Category", "=", "菓子");
        Log($"菓子は {sweets.Count} 件");
        // </code>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>絞り込み: OR の組み合わせ。</summary>
public sealed class FilteringOr : DocExample
{
    public override string Name => "filtering-or";

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <or>
        table.Filter.SetFilter(new[]
        {
            // 「分類が菓子」または「在庫が 0」
            FilterSpec.Or(
                new FilterSpec("Category", "=", "菓子"),
                new FilterSpec("Stock", "=", 0)),

            // かつ「価格が 200 より安い」
            new FilterSpec("Price", "<", 200),
        });
        // </or>
    }
}

/// <summary>絞り込み: 関数で絞り込む。</summary>
public sealed class FilteringFunction : DocExample
{
    public override string Name => "filtering-function";

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <function>
        // 在庫の金額（価格 × 在庫）が、指定した額以上の商品だけにする
        table.Filter.SetFilter(
            (data, parameters) =>
            {
                var product = (Product)data;
                return product.Price * product.Stock >= parameters.Get<decimal>("min");
            },
            new ParamBag().With("min", 10000m));
        // </function>
    }
}

/// <summary>絞り込み: 名前を付けて比べ方を登録する。</summary>
public sealed class FilteringRegister : DocExample
{
    public override string Name => "filtering-register";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <register>
        // 「値で割り切れる」という比べ方を "multipleOf" という名前で登録する。
        // 登録はアプリ全体で共通なので、起動時に 1 回だけ行う
        FilterModule.Filters["multipleOf"] = (filterValue, rowValue, rowData, parameters) =>
            rowValue is int n && filterValue is int d && d != 0 && n % d == 0;

        // 在庫が 10 で割り切れる商品だけにする
        table.Filter.SetFilter("Stock", "multipleOf", 10);
        // </register>
    }

    public override string? Output(GridTable table) =>
        string.Join("\n", table.GetData(activeOnly: true).Cast<Product>().Select(p => $"{p.Name} {p.Stock}")) + "\n";
}

/// <summary>絞り込み: 見出しの下の入力欄（ヘッダフィルタ）。</summary>
public sealed class FilteringHeader : DocExample
{
    public override string Name => "filtering-header";

    public override int Width => 560;

    public override TableOptions CreateOptions()
    {
        // <header>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("コード", "Code") { Width = 70 },

                // 入力した文字を含む行が残る
                new ColumnDefinition("商品名", "Name")
                {
                    Width = 130,
                    HeaderFilter = "input",
                    HeaderFilterPlaceholder = "名前の一部",
                },

                // 列にある値の一覧から選ぶ
                new ColumnDefinition("分類", "Category") { HeaderFilter = "list" },

                // 入力した数より多い行が残る（比べ方を ">" に変える）
                new ColumnDefinition("在庫", "Stock")
                {
                    HozAlign = HorizontalAlign.Right,
                    HeaderFilter = "number",
                    HeaderFilterFunc = ">",
                    HeaderFilterPlaceholder = "より多い",
                },

                // true / false を選ぶ
                new ColumnDefinition("販売終了", "Discontinued")
                {
                    HozAlign = HorizontalAlign.Center,
                    Formatter = "tickCross",
                    HeaderFilter = "tickCross",
                },
            },

            // 最初から分類を「果物」で絞り込んでおく
            InitialHeaderFilter = new Dictionary<string, object?>
            {
                ["Category"] = "果物",
            },
        };
        // </header>
        return options;
    }

    public override void Prepare(GridTable table)
    {
        table.Filter.SetHeaderFilterValue(table.GetColumn("Stock")!, "10");
    }
}

/// <summary>絞り込み: 見出しの絞り込みをコードから扱う。</summary>
public sealed class FilteringHeaderCode : DocExample
{
    public override string Name => "filtering-headercode";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns =
        {
            new ColumnDefinition("商品名", "Name") { HeaderFilter = "input" },
            new ColumnDefinition("分類", "Category") { HeaderFilter = "list" },
        },
    };

    public override void AfterLoad(GridTable table)
    {
        // <headercode>
        var name = table.GetColumn("Name")!;

        // 入力欄に「ん」と入れたのと同じ
        table.Filter.SetHeaderFilterValue(name, "ん");
        _log.Add($"入力欄の値: {table.Filter.GetHeaderFilterValue(name)}");

        // 見出しの絞り込みを、SetFilter と同じ形で取り出す
        foreach (var filter in table.Filter.GetHeaderFilters())
        {
            _log.Add($"{filter.Field} {filter.Type} {filter.Value}");
        }

        // 見出しの絞り込みだけをすべて外す
        table.Filter.ClearHeaderFilter();
        // </headercode>
        _log.Add($"外した後の件数: {table.GetDataCount(activeOnly: true)}");
    }

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
