using System.Globalization;
using Gridulator.Data;
using Gridulator.Modules;

namespace Gridulator.Docs.Features;

/// <summary>集計行: 上と下に集計を出す。</summary>
public sealed class CalculationsBasic : DocExample
{
    public override string Name => "calculations-basic";

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // 下の集計行に、商品名の数を出す
                new ColumnDefinition("商品名", "Name") { Width = 150, BottomCalc = "count" },
                new ColumnDefinition("分類", "Category"),

                // 上の集計行に平均、下の集計行に最大を出す
                new ColumnDefinition("価格", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    TopCalc = "avg",
                    BottomCalc = "max",
                },

                // 下の集計行に合計を出す
                new ColumnDefinition("在庫", "Stock") { HozAlign = HorizontalAlign.Right, BottomCalc = "sum" },
            },
        };
        // </basic>
        return options;
    }
}

/// <summary>集計行: 組み込みの集計の結果を確かめる（文書の表の裏付け）。</summary>
public sealed class CalculationsBuiltIn : DocExample
{
    public override string Name => "calculations-builtin";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new()
    {
        Data = new List<Dictionary<string, object?>>
        {
            new() { ["Value"] = 100 },
            new() { ["Value"] = 250 },
            new() { ["Value"] = 250 },
            new() { ["Value"] = null },
        },
        Columns = { new ColumnDefinition("値", "Value") },
    };

    public override string? Output(GridTable table)
    {
        var lines = new List<string> { "値: 100, 250, 250, null" };
        foreach (var name in new[] { "avg", "max", "min", "sum", "concat", "count", "unique" })
        {
            table.SetColumns(new[] { new ColumnDefinition("値", "Value") { BottomCalc = name } });
            table.Calcs.Recalculate();
            var value = table.Calcs.BottomRow!.GetValue(table.GetColumns()[0]);
            lines.Add($"{name}: {value}");
        }

        return string.Join("\n", lines) + "\n";
    }
}

/// <summary>集計行: 集計の関数を自分で書く。</summary>
public sealed class CalculationsFunction : DocExample
{
    public override string Name => "calculations-function";

    public override int Width => 500;

    public override TableOptions CreateOptions()
    {
        // <function>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),
        };

        // 価格: 合計を「¥」付き、3 桁区切りの文字にする
        options.Columns[3].BottomCalcFunction = (values, data, parameters) =>
            "¥" + values.Cast<decimal>().Sum().ToString("#,0", CultureInfo.InvariantCulture);

        // 在庫: 在庫が 0 の商品の数を数える
        options.Columns[4].BottomCalcFunction = (values, data, parameters) =>
            $"在庫切れ {values.Count(v => (int)v! == 0)}";

        // 列の幅は集計の文字を考えずに決まるので、入るように広げる
        options.Columns[4].Width = 110;
        // </function>
        return options;
    }
}

/// <summary>集計行: グループごとの集計。</summary>
public sealed class CalculationsGroup : DocExample
{
    public override string Name => "calculations-group";

    public override int Height => 400;

    public override TableOptions CreateOptions()
    {
        // <group>
        var columns = ProductColumns();
        columns[4].BottomCalc = "sum";

        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = columns,
            GroupBy = new List<string> { "Category" },

            // 集計をグループの中にだけ出す（表の下には出さない）
            ColumnCalcs = ColumnCalcsMode.Group,
        };
        // </group>
        return options;
    }
}

/// <summary>集計行: 集計の値をコードから読む。</summary>
public sealed class CalculationsRead : DocExample
{
    public override string Name => "calculations-read";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions()
    {
        var columns = ProductColumns();
        columns[4].BottomCalc = "sum";
        return new TableOptions { Data = ProductCatalog.Create(), Columns = columns };
    }

    public override void AfterLoad(GridTable table)
    {
        // <read>
        var stock = table.GetColumn("Stock")!;

        // 表の下の集計行（なければ null）
        var bottom = table.Calcs.BottomRow;
        Log($"在庫の合計: {bottom?.GetValue(stock)}");

        // 絞り込むと、残った行だけで計算し直す
        table.Filter.SetFilter("Category", "=", "果物");
        Log($"果物の在庫の合計: {table.Calcs.BottomRow?.GetValue(stock)}");
        // </read>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>集計行: 集計に設定を渡す。名前を付けて登録する。</summary>
public sealed class CalculationsParams : DocExample
{
    public override string Name => "calculations-params";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <register>
        // アプリの起動時に一度だけ登録する（すべての表で使える）
        ColumnCalcsModule.Calculations["outOfStock"] = (values, data, parameters) => values.Count(v => (int)v! == 0);
        // </register>

        // <params>
        var columns = ProductColumns();

        // 平均を整数に丸める
        columns[3].BottomCalc = "avg";
        columns[3].BottomCalcParams = new ParamBag().With("precision", 0);

        // 登録した名前を使う
        columns[4].BottomCalc = "outOfStock";
        // </params>
        return new TableOptions { Data = ProductCatalog.Create(), Columns = columns };
    }

    public override string? Output(GridTable table)
    {
        var bottom = table.Calcs.BottomRow!;
        return $"価格の平均: {bottom.GetValue(table.GetColumn("Price")!)}\n在庫が 0 の商品: {bottom.GetValue(table.GetColumn("Stock")!)}\n";
    }
}
