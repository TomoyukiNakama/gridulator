using System.IO;

namespace Gridulator.Docs.Features;

/// <summary>状態の保存: 今の状態を文字にする。</summary>
public sealed class PersistenceSave : DocExample
{
    public override string Name => "persistence-save";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    /// <summary>利用者が表を操作した後の状態を作り、保存した文字を返す。</summary>
    internal static string SaveAfterChanges(GridTable table)
    {
        // 利用者の操作の代わり: 価格の高い順に並べ、在庫のある行だけにし、コードの列を隠し、商品名の列を広げる
        table.Sort.SetSort("Price", SortDirection.Desc);
        table.Filter.SetFilter("Stock", ">", 0);
        table.GetColumn("Code")!.Hide();
        table.GetColumn("Name")!.SetWidth(200);

        // <save>
        // 並べ替え、絞り込み、列の幅・順・表示を、1 つの文字にする
        string state = table.Persistence.Save();
        // </save>
        return state;
    }

    public override string? Output(GridTable table) => SaveAfterChanges(table) + "\n";
}

/// <summary>状態の保存: 保存した文字から表を作る。</summary>
public sealed class PersistenceRestore : DocExample
{
    public override string Name => "persistence-restore";

    public override int Height => 230;

    public override TableOptions CreateOptions()
    {
        // 画像のため: 前回の表を作る。画面に出していない表は列の幅が決まっていない（0）ので、幅を入れておく
        var previous = new GridTable(new TableOptions { Data = ProductCatalog.Create(), Columns = ProductColumns() });
        foreach (var column in previous.GetColumns()) column.SetWidth(column.Field == "Name" ? 150 : 64);
        var saved = PersistenceSave.SaveAfterChanges(previous);

        // <initial>
        // 前回保存した文字を InitialState に入れると、その状態で表が開く
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),
            InitialState = saved,
        };
        // </initial>
        return options;
    }
}

/// <summary>状態の保存: 一部だけ保存・復元する。</summary>
public sealed class PersistencePartsExample : DocExample
{
    public override string Name => "persistence-parts";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        table.Sort.SetSort("Price", SortDirection.Desc);
        table.Filter.SetFilter("Stock", ">", 0);

        // <parts>
        // 並べ替えだけを保存する
        string sortOnly = table.Persistence.Save(PersistenceParts.Sort);

        // すべてを保存しておき、後で並べ替えだけを戻す（絞り込みは戻さない）
        string state = table.Persistence.Save();
        table.Sort.ClearSort();
        table.Filter.ClearFilter();
        table.Persistence.Restore(state, PersistenceParts.Sort);
        // </parts>

        _log.Add(sortOnly);
        _log.Add($"並べ替え: {string.Join(", ", table.Sort.GetSorters())}、絞り込み: {table.Filter.GetFilters().Count} 件");
    }

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>状態の保存: ファイルに保存して、次の起動で読む。</summary>
public sealed class PersistenceFile : DocExample
{
    public override string Name => "persistence-file";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override string? Output(GridTable table)
    {
        var path = Path.Combine(Path.GetTempPath(), "gridulator-docs-state.json");
        table.Sort.SetSort("Stock", SortDirection.Asc);
        GridState.Save(table, path);
        var options = GridState.Load(new TableOptions { Data = ProductCatalog.Create(), Columns = ProductColumns() }, path);
        File.Delete(path);
        var reopened = new GridTable(options);
        var missing = GridState.Load(new TableOptions(), path);
        return $"開き直した表の並べ替え: {string.Join(", ", reopened.Sort.GetSorters())}\nファイルがないとき: {missing.InitialState ?? "null"}\n";
    }
}

// <file>
/// <summary>表の状態をファイルに保存し、次の起動で読み込む。</summary>
public static class GridState
{
    public static void Save(GridTable table, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, table.Persistence.Save());
    }

    public static TableOptions Load(TableOptions options, string path)
    {
        if (File.Exists(path)) options.InitialState = File.ReadAllText(path);
        return options;
    }
}
// </file>
