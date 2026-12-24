namespace Gridulator.Docs.Features;

/// <summary>ページ分け: 決まった行数ごとにページに分ける。</summary>
public sealed class PaginationBasic : DocExample
{
    public override string Name => "pagination-basic";

    public override int Width => 560;

    public override int Height => 300;

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 8 行ずつページに分ける
            Pagination = true,
            PaginationSize = 8,

            // 下の左側に「何行目から何行目か」を出す
            PaginationCounter = "rows",
        };
        // </basic>
        return options;
    }

    public override void Prepare(GridTable table)
    {
        // 画像のために、「Next」ボタンをクリックした状態にする
        table.Pages.NextPage();
    }
}

/// <summary>ページ分け: コードからページを動かす。PageLoaded で結果を受け取る。</summary>
public sealed class PaginationCode : DocExample
{
    public override string Name => "pagination-code";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns = ProductColumns(),
        Pagination = true,
        PaginationSize = 8,
    };

    public override void AfterLoad(GridTable table)
    {
        // <event>
        table.PageLoaded += (_, _) =>
        {
            var pages = table.Pages;
            var first = (Product)table.GetRows(RowRange.Display)[0].Data;
            Log($"{pages.Page} / {pages.MaxPage} ページ（先頭は {first.Name}）");
        };
        // </event>

        // <code>
        var pages = table.Pages;

        // 3 ページ目に移る。範囲の外なら false が返り、ページは変わらない
        pages.SetPage(3);
        Log($"10 ページ目に移れたか: {pages.SetPage(10)}");

        // 前のページ、次のページ
        pages.PreviousPage();
        pages.NextPage();

        // 1 ページの行数を 5 にする
        pages.SetPageSize(5);

        // 「緑茶」の行があるページに移る
        var row = table.GetRows().First(r => ((Product)r.Data).Name == "緑茶");
        pages.SetPageToRow(row);
        // </code>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
