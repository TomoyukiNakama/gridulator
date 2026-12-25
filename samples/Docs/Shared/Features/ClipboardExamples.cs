namespace Gridulator.Docs.Features;

/// <summary>クリップボード: 設定。</summary>
public sealed class ClipboardOptions : DocExample
{
    public override string Name => "clipboard-options";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <options>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),
            Index = "Code",

            // Ctrl+C と Ctrl+V を使う（既定は true）
            Clipboard = true,

            // 行をコピーするとき、1 行目に見出しを入れる（既定は true）
            ClipboardCopyHeader = true,

            // 貼り付けた行を、Index（Code）が同じ行に上書きする（既定は "insert"）
            ClipboardPasteAction = "update",
        };
        // </options>
        return options;
    }

    public override string? Output(GridTable table)
    {
        table.Clipboard.Paste("Code\tStock\nP-001\t77");
        return $"P-001 の在庫: {table.GetRow("P-001")!.GetValue("Stock")}\n";
    }
}

/// <summary>クリップボード: コードからコピーの文字を作る。</summary>
public sealed class ClipboardCopy : DocExample
{
    public override string Name => "clipboard-copy";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <copy>
        table.Clipboard.Copied += (_, text) => Log($"Copied: {text.Length} 文字");

        // 果物だけに絞り込んでから、コピーする文字を作る
        table.Filter.SetFilter("Category", "=", "果物");
        string text = table.Clipboard.CopyText();

        // 好きな行を、見出しなしで文字にする（Copied は起きない）
        string twoRows = table.Clipboard.ToText(table.GetRows().Take(2), includeHeader: false);
        // </copy>

        Log("--- CopyText() の先頭 3 行");
        foreach (var line in text.Split('\n').Take(3)) Log(line);
        Log("--- ToText()");
        Log(twoRows);
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>クリップボード: コードから貼り付ける。</summary>
public sealed class ClipboardPaste : DocExample
{
    public override string Name => "clipboard-paste";

    public override int Height => 230;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <paste>
        table.Clipboard.Pasted += (_, rows) => Log($"Pasted: {rows.Count} 行");

        // タブ区切りの文字。1 行目の見出しで列を決める
        var text = "コード\t商品名\t分類\t価格\n" +
                   "N-001\t新商品A\t果物\t120\n" +
                   "N-002\t新商品B\t野菜\t80";

        // ClipboardPasteAction の既定は "insert"。AddRowPos の位置に行を足す。
        // AddRowPos の既定は Bottom（表の最後）。ここでは先頭に足す
        table.Options.AddRowPos = AddRowPosition.Top;
        IReadOnlyList<Row> rows = table.Clipboard.Paste(text);
        // </paste>

        var first = table.GetRows(RowRange.Display)[0];
        Log($"表の先頭の行: {first.GetValue("Name")}（データの型は {first.Data.GetType().Name}）");
    }

    private readonly List<string> _log = new();

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>クリップボード: range で、選んだセルから貼り付ける。</summary>
public sealed class ClipboardRange : DocExample
{
    public override string Name => "clipboard-range";

    public override int Height => 230;

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns = ProductColumns(),
        Index = "Code",
        ClipboardPasteAction = "range",
    };

    public override void AfterLoad(GridTable table)
    {
        // <range>
        // りんごの価格のセルから、右と下に向かって書き込む
        Cell start = table.GetRow("P-001")!.GetCell("Price")!;
        table.Clipboard.Paste("1000\t1\n2000\t2", start);
        // </range>
    }
}

/// <summary>クリップボード: 貼り付けられなかったことを知る。</summary>
public sealed class ClipboardPasteError : DocExample
{
    public override string Name => "clipboard-paste-error";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <pasteerror>
        table.Clipboard.PasteError += (_, text) => Log($"貼り付けられません: {text}");

        // 既定の "insert" では、1 つの値（タブも改行もない文字）は貼り付けられない
        table.Clipboard.Paste("りんご");
        // </pasteerror>
    }

    private readonly List<string> _log = new();

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
