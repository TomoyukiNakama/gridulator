using Gridulator.Data;

namespace Gridulator.Docs.Features;

/// <summary>行の操作: 行を追加する。</summary>
public sealed class RowsAdd : DocExample
{
    public override string Name => "rows-add";

    public override int Height => 300;

    public override TableOptions CreateOptions()
    {
        // <options>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 行を見分ける項目。GetRow や UpdateData で使う（既定は "id"）
            Index = "Code",
        };
        // </options>
        return options;
    }

    public override void AfterLoad(GridTable table)
    {
        // <add>
        // 末尾に 1 行足す（AddRowPos の既定は Bottom）
        table.AddRow(new Product { Code = "N-001", Name = "新商品A", Category = "果物", Price = 100 });

        // 先頭に 1 行足す
        table.AddRow(new Product { Code = "N-002", Name = "新商品B", Category = "果物", Price = 200 }, top: true);

        // コード P-002 の行のすぐ後に足す
        table.AddRow(new Product { Code = "N-003", Name = "新商品C", Category = "果物", Price = 300 }, relativeTo: table.GetRow("P-002"));

        // まとめて先頭に足す。渡した順のまま並ぶ
        table.AddData(
            new[]
            {
                new Product { Code = "N-004", Name = "新商品D", Category = "野菜", Price = 400 },
                new Product { Code = "N-005", Name = "新商品E", Category = "野菜", Price = 500 },
            },
            top: true);
        // </add>
    }
}

/// <summary>行の操作: 行の値を変える。</summary>
public sealed class RowsUpdate : DocExample
{
    public override string Name => "rows-update";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns(), Index = "Code" };

    public override void AfterLoad(GridTable table)
    {
        // <update>
        // 1 行の値を変える。キーは項目名
        var apple = table.GetRow("P-001")!;
        table.UpdateRow(apple, new Dictionary<string, object?> { ["Price"] = 400, ["Stock"] = 5 });

        // Row から直接変えてもよい（UpdateRow と同じ）
        table.GetRow("P-002")!.Update(new Dictionary<string, object?> { ["Price"] = "250" });

        // 複数の行をまとめて変える。どの行かは Index の項目（ここでは Code）で決まる
        var updated = table.UpdateData(new[]
        {
            new Dictionary<string, object?> { ["Code"] = "P-003", ["Stock"] = 0 },
            new Dictionary<string, object?> { ["Code"] = "X-999", ["Stock"] = 1 }, // 該当する行がないので無視される
        });
        // </update>

        Log($"更新した行の数: {updated.Count}");
        foreach (var code in new[] { "P-001", "P-002", "P-003" })
        {
            var p = (Product)table.GetRow(code)!.Data;
            Log($"{p.Code} {p.Name}: 価格 {p.Price}、在庫 {p.Stock}");
        }
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>行の操作: 行を消す、データを入れ替える。</summary>
public sealed class RowsDelete : DocExample
{
    public override string Name => "rows-delete";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns(), Index = "Code" };

    public override void AfterLoad(GridTable table)
    {
        Log($"最初: {table.GetDataCount()} 行");

        // <delete>
        // 1 行消す
        table.DeleteRow(table.GetRow("P-001")!);

        // Row から消してもよい
        table.GetRow("P-002")!.Delete();

        // 在庫が 0 の行をすべて消す。
        // GetRows() は写しを返すので、回しながら行を消せる
        foreach (var row in table.GetRows())
        {
            if (row.GetValue("Stock") is 0) row.Delete();
        }
        // </delete>

        Log($"消した後: {table.GetDataCount()} 行");

        // <setdata>
        // データをすべて入れ替える
        table.SetData(new List<Product>
        {
            new() { Code = "S-001", Name = "入れ替えた商品", Category = "菓子", Price = 120 },
        });

        // すべての行を消す
        table.ClearData();
        // </setdata>

        Log($"ClearData の後: {table.GetDataCount()} 行");
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>行の操作: あれば更新し、なければ足す。表示位置を保ったままデータを入れ替える。</summary>
public sealed class RowsReplace : DocExample
{
    public override string Name => "rows-replace";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns(), Index = "Code" };

    public override void AfterLoad(GridTable table)
    {
        Log($"最初: {table.GetDataCount()} 行");

        // <upsert>
        // Index の項目（ここでは Code）で見つかった行は更新する。見つからないものは新しい行として足す
        var rows = table.UpdateOrAddData(new[]
        {
            new Dictionary<string, object?> { ["Code"] = "P-001", ["Stock"] = 99 },
            new Dictionary<string, object?> { ["Code"] = "N-001", ["Name"] = "新商品", ["Category"] = "果物", ["Price"] = "150" },
        });
        // </upsert>

        Log($"戻り値の行: {rows.Count} 行、表の行: {table.GetDataCount()} 行");
        Log($"P-001 の在庫: {table.GetRow("P-001")!.GetValue("Stock")}");
        var last = table.GetRows()[table.GetDataCount() - 1];
        Log($"最後の行: {last.GetValue("Code")} {last.GetValue("Name")}（データの型は {last.Data.GetType().Name}、価格 {last.GetValue("Price")}）");

        // <replacedata>
        // データをすべて入れ替える。スクロール位置と今のページはそのまま
        table.ReplaceData(new List<Product>
        {
            new() { Code = "S-001", Name = "入れ替えた商品A", Category = "菓子", Price = 120 },
            new() { Code = "S-002", Name = "入れ替えた商品B", Category = "菓子", Price = 90 },
        });
        // </replacedata>

        Log($"ReplaceData の後: {table.GetDataCount()} 行");
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>行の操作: 行とデータを取り出す。</summary>
public sealed class RowsGet : DocExample
{
    public override string Name => "rows-get";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns = ProductColumns(),
        Index = "Code",
        InitialSort = new List<SortSpec> { new("Price", SortDirection.Desc) },
    };

    public override void AfterLoad(GridTable table)
    {
        // <get>
        // 果物だけに絞り込む（並べ替えは価格の高い順）
        table.Filter.SetFilter("Category", "=", "果物");

        // すべての行（読み込んだ順）
        IReadOnlyList<Row> all = table.GetRows(RowRange.All);

        // 絞り込みを通った行（並べ替えた順）
        IReadOnlyList<Row> active = table.GetRows(RowRange.Active);

        // 表示している順の行（ページ分けやグループ分けの後）
        IReadOnlyList<Row> display = table.GetRows(RowRange.Display);

        Log($"All: {all.Count} 行、Active: {active.Count} 行、Display: {display.Count} 行");
        Log($"件数: {table.GetDataCount()}、絞り込み後: {table.GetDataCount(activeOnly: true)}");

        // 行のデータ（自分のクラスのオブジェクトそのもの）
        var products = table.GetData(activeOnly: true).Cast<Product>();
        Log($"絞り込み後の先頭: {products.First().Name}");

        // Index の値で行を探す
        Row? row = table.GetRow("P-004");
        if (row is not null)
        {
            // Position は表示の順番（1 から）。表示していない行は 0
            Log($"{row.GetValue("Name")} の Index: {row.Index}、Position: {row.Position}");
        }
        // </get>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>行の操作: 行の変化を知らせるイベント。</summary>
public sealed class RowsEvents : DocExample
{
    public override string Name => "rows-events";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns(), Index = "Code" };

    public override void AfterLoad(GridTable table)
    {
        // <events>
        table.RowAdded += (_, e) => Log($"RowAdded: {e.Row.GetValue("Name")}");
        table.RowUpdated += (_, e) => Log($"RowUpdated: {e.Row.GetValue("Name")}");
        table.RowDeleted += (_, e) => Log($"RowDeleted: {e.Row.GetValue("Name")}");

        // データが変わるたびに起きる（読み込み、追加、変更、削除、編集）
        table.DataChanged += (_, _) => Log("DataChanged");
        // </events>

        table.AddRow(new Product { Code = "N-001", Name = "新商品" });
        table.GetRow("N-001")!.Update(new Dictionary<string, object?> { ["Price"] = 100 });
        table.GetRow("N-001")!.Delete();
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>行の操作: 表示中のコレクションへの書き戻し。</summary>
public sealed class RowsWriteBack : DocExample
{
    public override string Name => "rows-writeback";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Columns = ProductColumns(), Index = "Code" };

    public override void AfterLoad(GridTable table)
    {
        // <writeback>
        var products = ProductCatalog.Create(); // ObservableCollection<Product>
        table.SetData(products);
        Log($"コレクション: {products.Count} 件");

        table.AddRow(new Product { Code = "N-001", Name = "新商品" }, top: true);
        Log($"AddRow の後: {products.Count} 件、先頭は {products[0].Name}");

        table.GetRow("N-001")!.Update(new Dictionary<string, object?> { ["Price"] = 500 });
        Log($"Update の後: {products[0].Name} の価格は {products[0].Price}");

        table.GetRow("N-001")!.Delete();
        Log($"Delete の後: {products.Count} 件");

        table.ClearData();
        Log($"ClearData の後: コレクションは {products.Count} 件、表は {table.GetDataCount()} 行");
        // </writeback>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
