namespace Gridulator.Docs.Features;

/// <summary>グループ化: 1 つの項目でまとめる。</summary>
public sealed class GroupingBasic : DocExample
{
    public override string Name => "grouping-basic";

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 分類の値ごとに行をまとめる
            GroupBy = new List<string> { "Category" },
        };
        // </basic>
        return options;
    }
}

/// <summary>グループ化: 見出しの文字を決め、閉じた状態で始める。</summary>
public sealed class GroupingHeader : DocExample
{
    public override string Name => "grouping-header";

    public override int Height => 240;

    public override TableOptions CreateOptions()
    {
        // <header>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),
            GroupBy = new List<string> { "Category" },

            // 最初はすべてのグループを閉じておく
            GroupStartOpen = false,

            // 見出しの文字を作る。value はグループの値、count は行の数、data は行のデータ
            GroupHeader = new List<GroupHeaderFunc>
            {
                (value, count, data, group) =>
                    $"{value}：{count} 品、在庫の合計 {data.Cast<Product>().Sum(p => p.Stock)}",
            },
        };
        // </header>
        return options;
    }

    public override void Prepare(GridTable table)
    {
        // 画像のために、2 つ目のグループの見出しをクリックして開いた状態にする
        table.Groups.Groups[1].Show();
    }
}

/// <summary>グループ化: 関数で 2 段にまとめる。</summary>
public sealed class GroupingFunctions : DocExample
{
    public override string Name => "grouping-functions";

    public override int Height => 360;

    public override TableOptions CreateOptions()
    {
        // <functions>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 1 段目は分類、2 段目は価格の帯でまとめる。関数には行のデータが渡される
            GroupByFunctions = new List<Func<object, object?>>
            {
                data => ((Product)data).Category,
                data => ((Product)data).Price < 300 ? "300 円未満" : "300 円以上",
            },
        };
        // </functions>
        return options;
    }

    public override void Prepare(GridTable table)
    {
        // 画像のために、2 つ目以降の分類を閉じる
        foreach (var group in table.Groups.Groups.Skip(1)) group.Hide();
    }
}

/// <summary>グループ化: コードからまとめ方を変え、開閉する。</summary>
public sealed class GroupingCode : DocExample
{
    public override string Name => "grouping-code";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <event>
        table.GroupVisibilityChanged += (_, e) =>
        {
            Log($"{e.Group.Key} を{(e.Group.IsVisible ? "開いた" : "閉じた")}");
        };
        // </event>

        // <code>
        // 分類でまとめる
        table.Groups.SetGroupBy("Category");

        // 一番外側のグループを順に見る
        foreach (var group in table.Groups.Groups)
        {
            Log($"{group.Key}: {group.Rows.Count} 行");
        }

        // 「野菜」のグループを閉じて、また開く
        var vegetables = table.Groups.Groups.First(g => Equals(g.Key, "野菜"));
        vegetables.Hide();
        vegetables.Show();

        // グループ化をやめる
        table.Groups.SetGroupBy(Array.Empty<string>());
        // </code>
        Log($"グループ化しているか: {table.Groups.IsEnabled}");
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
