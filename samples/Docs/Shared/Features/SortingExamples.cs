using Gridulator.Data;

namespace Gridulator.Docs.Features;

/// <summary>並べ替え: 最初の並び順を決める。</summary>
public sealed class SortingInitial : DocExample
{
    public override string Name => "sorting-initial";

    public override TableOptions CreateOptions()
    {
        // <initial>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 分類の昇順に並べ、同じ分類の中は価格の高い順に並べる。
            // 後に書いたものほど優先される
            InitialSort = new List<SortSpec>
            {
                new("Price", SortDirection.Desc),
                new("Category", SortDirection.Asc),
            },
        };
        // </initial>
        return options;
    }
}

/// <summary>並べ替え: コードから並べ替える。DataSorted で結果を受け取る。</summary>
public sealed class SortingCode : DocExample
{
    public override string Name => "sorting-code";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <event>
        table.DataSorted += (_, e) =>
        {
            // e.Sorters は今の並べ替え、e.Rows は並べ替えた後の行
            var first = (Product)e.Rows[0].Data;
            Log($"並べ替え: {string.Join(", ", e.Sorters)} / 先頭は {first.Name}");
        };
        // </event>

        // <code>
        // 在庫の少ない順に並べる
        table.Sort.SetSort("Stock", SortDirection.Asc);

        // 今の並べ替えを取り出す
        foreach (var sorter in table.Sort.GetSorters())
        {
            Log($"{sorter.Field} {sorter.Dir}");
        }

        // 並べ替えをやめて、元の順に戻す
        table.Sort.ClearSort();
        // </code>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>並べ替え: 列ごとの並べ替え方を決める。</summary>
public sealed class SortingColumns : DocExample
{
    public override string Name => "sorting-columns";

    public override TableOptions CreateOptions()
    {
        // <columns>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // 見出しをクリックしても並べ替えない
                new ColumnDefinition("コード", "Code") { Width = 80, HeaderSort = false },

                // 3 回目のクリックで並べ替えをやめる
                new ColumnDefinition("商品名", "Name") { Width = 150, HeaderSortTristate = true },
                new ColumnDefinition("分類", "Category"),

                // 最初のクリックで高い順に並べる
                new ColumnDefinition("価格", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    HeaderSortStartingDir = SortDirection.Desc,
                },

                // 数値として並べ、値のない行は常に下に置く
                new ColumnDefinition("在庫", "Stock")
                {
                    HozAlign = HorizontalAlign.Right,
                    Sorter = "number",
                    SorterParams = new ParamBag().With("alignEmptyValues", "bottom"),
                },
            },
        };
        // </columns>
        return options;
    }
}

/// <summary>並べ替え: 独自の並べ替え方を関数で書く。</summary>
public sealed class SortingFunction : DocExample
{
    public override string Name => "sorting-function";

    public override TableOptions CreateOptions()
    {
        // <function>
        // 分類を、五十音順ではなく決めた順に並べる
        var order = new[] { "野菜", "果物", "飲料", "菓子" };
        var category = new ColumnDefinition("分類", "Category")
        {
            SorterFunction = (a, b, aRow, bRow, column, dir, parameters) =>
                Array.IndexOf(order, a as string).CompareTo(Array.IndexOf(order, b as string)),
        };
        // </function>
        var columns = ProductColumns();
        columns[2] = category;
        return new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = columns,
            InitialSort = new List<SortSpec> { new("Category", SortDirection.Asc) },
        };
    }
}

/// <summary>並べ替え: 値のない行の位置を確かめる（文書の説明の裏付け）。</summary>
public sealed class SortingEmpty : DocExample
{
    public override string Name => "sorting-empty";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new()
    {
        Data = new List<Dictionary<string, object?>>
        {
            new() { ["Name"] = "A", ["Price"] = 300 },
            new() { ["Name"] = "B", ["Price"] = null },
            new() { ["Name"] = "C", ["Price"] = 100 },
        },
        Columns = { new ColumnDefinition("名前", "Name"), new ColumnDefinition("価格", "Price") { Sorter = "number" } },
    };

    public override string? Output(GridTable table)
    {
        string Names() => string.Join(", ", table.GetData(activeOnly: true).Select(d => ((IDictionary<string, object?>)d)["Name"]));
        table.Sort.SetSort("Price", SortDirection.Asc);
        var asc = Names();
        table.Sort.SetSort("Price", SortDirection.Desc);
        return $"昇順: {asc}\n降順: {Names()}\n";
    }
}
