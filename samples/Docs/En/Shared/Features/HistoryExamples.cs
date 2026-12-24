namespace Gridulator.Docs.Features;

/// <summary>元に戻す・やり直し: 履歴を有効にして、コードから戻す。</summary>
public sealed class HistoryBasic : DocExample
{
    public override string Name => "history-basic";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions()
    {
        // <options>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 操作の履歴を残す。Ctrl+Z で元に戻し、Ctrl+Y でやり直せる
            History = true,
        };
        // </options>
        options.Columns[3].Editor = "number";
        return options;
    }

    /// <summary>「元に戻す」ボタンを押せるか（例では画面のボタンの代わり）。</summary>
    public bool UndoEnabled { get; private set; }

    /// <summary>「やり直し」ボタンを押せるか。</summary>
    public bool RedoEnabled { get; private set; }

    public override void AfterLoad(GridTable table)
    {
        // <state>
        // ボタンを押せるかどうかを更新する
        void UpdateButtons()
        {
            UndoEnabled = table.History.CanUndo;
            RedoEnabled = table.History.CanRedo;
        }

        table.DataChanged += (_, _) => UpdateButtons();     // 編集、行の追加・削除のあと
        table.History.Changed += (_, _) => UpdateButtons(); // 元に戻す・やり直しのあと
        // </state>

        // <code>
        var apple = table.GetRows()[0];

        // 価格を 500 にする
        apple.GetCell("Price")!.SetValue(500m);

        // 2 行目を消す
        table.DeleteRow(table.GetRows()[1]);
        Log("変更の後", table);

        // 元に戻す（消した行が戻る）
        table.History.Undo();

        // もう一度元に戻す（価格が戻る）
        table.History.Undo();
        Log("2 回戻した後", table);

        // やり直す（価格がまた 500 になる）
        table.History.Redo();
        Log("やり直した後", table);
        // </code>
    }

    private void Log(string title, GridTable table)
    {
        var apple = (Product)table.GetRows()[0].Data;
        _log.Add($"{title}: りんごの価格 {apple.Price}、行の数 {table.GetDataCount()}、"
            + $"戻せる {table.History.UndoSize} 個、やり直せる {table.History.RedoSize} 個、"
            + $"ボタン 元に戻す={UndoEnabled} やり直し={RedoEnabled}");
    }

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>元に戻す・やり直し: 戻したときのイベント。</summary>
public sealed class HistoryEvents : DocExample
{
    public override string Name => "history-events";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns = { new ColumnDefinition("価格", "Price") { Editor = "number" } },
        History = true,
    };

    public override void AfterLoad(GridTable table)
    {
        // <events>
        table.CellEdited += (_, e) => Log($"CellEdited: {e.OldValue} → {e.NewValue}");
        table.CellValueChanged += (_, e) => Log($"CellValueChanged: {e.OldValue} → {e.NewValue}（{e.Source}）");
        table.History.Changed += (_, _) => Log("History.Changed");
        // </events>

        var cell = table.GetRows()[0].GetCell("Price")!;
        Log("-- 編集で 150 にする");
        table.Edit.BeginEdit(cell);
        table.Edit.Commit("150");
        Log("-- 元に戻す");
        table.History.Undo();
        Log("-- やり直す");
        table.History.Redo();
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
