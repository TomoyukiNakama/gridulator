using Gridulator.Data;

namespace Gridulator.Docs.Features;

/// <summary>編集: 列にエディタを設定する。</summary>
public sealed class EditingBasic : DocExample
{
    public override string Name => "editing-basic";

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("コード", "Code") { Width = 80 },

                // 文字を入力する
                new ColumnDefinition("商品名", "Name") { Width = 150, Editor = "input" },

                // 一覧から選ぶ
                new ColumnDefinition("分類", "Category")
                {
                    Editor = "list",
                    EditorParams = new ParamBag().With("values", new[] { "果物", "野菜", "飲料", "菓子" }),
                },

                // 数値を入力する
                new ColumnDefinition("価格", "Price") { HozAlign = HorizontalAlign.Right, Editor = "number" },

                // クリックで true と false が切り替わる
                new ColumnDefinition("販売終了", "Discontinued")
                {
                    HozAlign = HorizontalAlign.Center,
                    Formatter = "tickCross",
                    Editor = "tickCross",
                },
            },
        };
        // </basic>
        return options;
    }

    public override void Prepare(GridTable table) =>
        table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("Name")!);
}

/// <summary>編集: エディタに渡す設定（EditorParams）。</summary>
public sealed class EditingParams : DocExample
{
    public override string Name => "editing-params";

    public override TableOptions CreateOptions()
    {
        // <params>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("コード", "Code") { Width = 80 },
                new ColumnDefinition("商品名", "Name") { Width = 150 },

                // 選べる値を、列にある値から作る
                new ColumnDefinition("分類", "Category")
                {
                    Editor = "list",
                    EditorParams = new ParamBag().With("valuesLookup", true),
                },

                // 値と、一覧に出す文字を分ける。値は "S"、一覧には「小」と出る
                new ColumnDefinition("サイズ", "Size")
                {
                    Width = 100,
                    Editor = "list",
                    EditorParams = new ParamBag().With("values", new Dictionary<string, object?>
                    {
                        ["S"] = "小",
                        ["M"] = "中",
                        ["L"] = "大",
                    }),
                },
            },
        };
        // </params>
        options.Data = ProductCatalog.Create().Select(p => new Dictionary<string, object?>
        {
            ["Code"] = p.Code,
            ["Name"] = p.Name,
            ["Category"] = p.Category,
            ["Size"] = "M",
        }).ToList();
        return options;
    }

    public override void Prepare(GridTable table) =>
        table.Edit.BeginEdit(table.GetRows(RowRange.Display)[1].GetCell("Size")!);
}

/// <summary>編集: 編集できるかどうかを決める。</summary>
public sealed class EditingEditable : DocExample
{
    public override string Name => "editing-editable";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <editable>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // エディタはあるが、今は編集させない
                new ColumnDefinition("コード", "Code") { Editor = "input", Editable = false },
                new ColumnDefinition("商品名", "Name") { Editor = "input" },

                // 販売終了の商品は、価格を変えられない
                new ColumnDefinition("価格", "Price")
                {
                    Editor = "number",
                    EditableFunction = cell => !((Product)cell.Row.Data).Discontinued,
                },
                new ColumnDefinition("販売終了", "Discontinued") { Formatter = "tickCross" },
            },
        };
        // </editable>
        return options;
    }

    public override string? Output(GridTable table)
    {
        var lines = new List<string>();
        foreach (var row in table.GetRows().Skip(7).Take(2))
        {
            var p = (Product)row.Data;
            var cells = table.GetColumns().Select(c => $"{c.Title}={(table.Edit.IsEditable(row.GetCell(c)) ? "可" : "不可")}");
            lines.Add($"{p.Name}（販売終了={p.Discontinued}）: {string.Join(" ", cells)}");
        }

        return string.Join("\n", lines) + "\n";
    }
}

/// <summary>編集: 編集を始める操作を変える。</summary>
public sealed class EditingTrigger : DocExample
{
    public override string Name => "editing-trigger";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <trigger>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // ダブルクリックで編集を始める
            EditTriggerEvent = EditTrigger.DoubleClick,
        };
        // </trigger>
        foreach (var c in options.Columns) c.Editor = "input";
        return options;
    }
}

/// <summary>編集: 編集のイベントと、コードからの編集。</summary>
public sealed class EditingEvents : DocExample
{
    public override string Name => "editing-events";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns =
        {
            new ColumnDefinition("商品名", "Name") { Editor = "input" },
            new ColumnDefinition("価格", "Price") { Editor = "number" },
        },
    };

    public override void AfterLoad(GridTable table)
    {
        // <events>
        // エディタが開いた
        table.Edit.CellEditing += (_, e) => Log($"CellEditing: {e.Cell.Column.Title}");

        // 編集が取り消された
        table.Edit.CellEditCancelled += (_, e) => Log($"CellEditCancelled: {e.Cell.Column.Title}");

        // 値が変わった（編集でも、コードからでも）
        table.CellValueChanged += (_, e) =>
            Log($"CellValueChanged: {e.Cell.Column.Title} {e.OldValue} → {e.NewValue}（{e.Source}）");

        // 編集で値が変わった
        table.CellEdited += (_, e) => Log($"CellEdited: {e.Cell.Column.Title} {e.OldValue} → {e.NewValue}");
        // </events>

        // <code>
        var row = table.GetRows()[0];
        var price = row.GetCell("Price")!;

        // 編集を始めて、値を確定する（エディタで 150 と入れて Enter を押したのと同じ）
        Log("-- 150 で確定");
        table.Edit.BeginEdit(price);
        table.Edit.Commit("150");

        // 編集を始めて、取り消す（Esc キーと同じ）
        Log("-- 取り消し");
        table.Edit.BeginEdit(price);
        table.Edit.Cancel();

        // 値を変えずに確定する
        Log("-- 同じ値で確定");
        table.Edit.BeginEdit(price);
        table.Edit.Commit("150");

        // エディタを使わずに値を変える
        Log("-- SetValue");
        row.GetCell("Name")!.SetValue("ふじりんご");
        // </code>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
