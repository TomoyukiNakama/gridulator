using System.Globalization;
using Gridulator.Modules;

namespace Gridulator.Docs.Features;

/// <summary>入力チェック: 列に条件を書く。条件に合わない値ではエディタが閉じない。</summary>
public sealed class ValidationBasic : DocExample
{
    public override string Name => "validation-basic";

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("コード", "Code") { Width = 80 },

                // 空にできない。10 文字まで
                new ColumnDefinition("商品名", "Name")
                {
                    Width = 150,
                    Editor = "input",
                    Validators = new List<string> { "required", "maxLength:10" },
                },
                new ColumnDefinition("分類", "Category"),

                // 空にできない。数値で、0 以上
                new ColumnDefinition("価格", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    Editor = "number",
                    Validators = new List<string> { "required", "numeric", "min:0" },
                },
            },
        };
        // </basic>
        return options;
    }

    public override void AfterLoad(GridTable table)
    {
        // <event>
        table.ValidationFailed += (_, e) =>
        {
            // e.Value は入力された値、e.Errors は合わなかった条件
            Log($"{e.Cell.Column.Title} に「{e.Value}」は入力できません: {string.Join(", ", e.Errors)}");
        };
        // </event>
    }

    // 画像のために、価格に -5 と入力して Enter キーを押した状態を作る
    public override void Prepare(GridTable table)
    {
        var cell = table.GetRows(RowRange.Display)[1].GetCell("Price")!;
        table.Edit.BeginEdit(cell, "-5");
        table.Edit.Commit("-5");
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>入力チェック: 合わない値も確定して、印を付ける（highlight）。</summary>
public sealed class ValidationHighlight : DocExample
{
    public override string Name => "validation-highlight";

    public override TableOptions CreateOptions()
    {
        // <highlight>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 条件に合わない値も確定し、セルに赤い枠を付ける
            ValidationMode = "highlight",
        };
        // </highlight>
        options.Columns[1].Editor = "input";
        options.Columns[1].Validators = new List<string> { "required" };
        options.Columns[3].Editor = "number";
        options.Columns[3].Validators = new List<string> { "min:0" };
        return options;
    }

    // 画像のために、商品名を空にし、価格に -20 を入れた状態を作る
    public override void Prepare(GridTable table)
    {
        var rows = table.GetRows(RowRange.Display);
        table.Edit.BeginEdit(rows[1].GetCell("Name")!);
        table.Edit.Commit(string.Empty);
        table.Edit.BeginEdit(rows[3].GetCell("Price")!);
        table.Edit.Commit("-20");
    }
}

/// <summary>入力チェック: コードからチェックする。</summary>
public sealed class ValidationCode : DocExample
{
    public override string Name => "validation-code";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns =
        {
            new ColumnDefinition("商品名", "Name") { Validators = new List<string> { "maxLength:5" } },
            new ColumnDefinition("在庫", "Stock") { Validators = new List<string> { "min:1" } },
        },
    };

    public override void AfterLoad(GridTable table)
    {
        // <code>
        // 表示されているすべてのセルをチェックし、合わないセルに印を付ける
        var invalid = table.Validate.ValidateTable();
        Log($"合わないセル: {invalid.Count} 個");
        foreach (var cell in invalid.Take(3))
        {
            var product = (Product)cell.Row.Data;
            Log($"  {product.Name} の {cell.Column.Title}: {string.Join(", ", cell.ValidationErrors)}");
        }

        // 値を入れる前に、条件に合うか調べる（印は付けない）
        var stock = table.GetRows()[0].GetCell("Stock")!;
        Log($"在庫に 0: [{string.Join(", ", table.Validate.Validate(stock, 0))}]");
        Log($"在庫に 3: [{string.Join(", ", table.Validate.Validate(stock, 3))}]");

        // 印をすべて消す
        table.Validate.ClearValidation();
        Log($"消した後: {table.Validate.InvalidCells.Count} 個");
        // </code>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>入力チェック: 自分で条件を書く。</summary>
public sealed class ValidationCustom : DocExample
{
    public override string Name => "validation-custom";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions()
    {
        // <custom>
        // 名前を付けて登録すると、Validators に "multipleOf:10" のように書ける。
        // 登録はアプリ全体で共通なので、起動時に 1 回だけ行う
        // parameter には「:」の後の文字（"10"）が入る
        ValidateModule.Validators["multipleOf"] = (cell, value, parameter) =>
            value is not int n || n % int.Parse((string)parameter!, CultureInfo.InvariantCulture) == 0;

        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("商品名", "Name")
                {
                    Editor = "input",

                    // その列だけで使う条件は、関数で書く
                    ValidatorFunctions = new List<ValidatorFunc>
                    {
                        (cell, value, parameter) => !(value as string ?? string.Empty).Contains("テスト"),
                    },
                },
                new ColumnDefinition("在庫", "Stock")
                {
                    Editor = "number",
                    Validators = new List<string> { "multipleOf:10" },
                },
            },
        };
        // </custom>
        return options;
    }

    public override void AfterLoad(GridTable table)
    {
        var row = table.GetRows()[0];
        string Check(string field, object? value) =>
            $"{field} に「{value}」: [{string.Join(", ", table.Validate.Validate(row.GetCell(field)!, value))}]";
        _log.Add(Check("Name", "テスト用"));
        _log.Add(Check("Name", "りんご"));
        _log.Add(Check("Stock", 25));
        _log.Add(Check("Stock", 30));
    }

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}
