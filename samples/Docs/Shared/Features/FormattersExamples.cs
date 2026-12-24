using System.Globalization;
using Gridulator.Data;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.Docs.Features;

/// <summary>表示の書式: 組み込みの書式を使う（最小のコード）。</summary>
public sealed class FormattersBasic : DocExample
{
    public override string Name => "formatters-basic";

    public override int Width => 520;

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("商品名", "Name") { Width = 150 },

                // 金額: 先頭に「¥」を付け、3 けたごとに区切り、小数は出さない
                new ColumnDefinition("価格", "Price")
                {
                    HozAlign = HorizontalAlign.Right,
                    Formatter = "money",
                    FormatterParams = new ParamBag().With("symbol", "¥").With("precision", 0),
                },

                // 日時: 年/月/日 の形で出す
                new ColumnDefinition("発売日", "ReleaseDate")
                {
                    Formatter = "datetime",
                    FormatterParams = new ParamBag().With("outputFormat", "yyyy/MM/dd"),
                },

                // true / false: チェックとバツの印で出す
                new ColumnDefinition("販売中止", "Discontinued")
                {
                    HozAlign = HorizontalAlign.Center,
                    Formatter = "tickCross",
                },
            },
        };
        // </basic>
        return options;
    }
}

/// <summary>表示の書式: 図形で表す書式。</summary>
public sealed class FormattersShapes : DocExample
{
    public override string Name => "formatters-shapes";

    public override int Width => 520;

    public override int Height => 170;

    public override TableOptions CreateOptions()
    {
        // <shapes>
        var options = new TableOptions
        {
            Data = new List<Dictionary<string, object?>>
            {
                new() { ["Task"] = "設計", ["Progress"] = 100, ["Rating"] = 5, ["Risk"] = 10, ["Active"] = false, ["Color"] = "#4caf50" },
                new() { ["Task"] = "実装", ["Progress"] = 60, ["Rating"] = 3, ["Risk"] = 50, ["Active"] = true, ["Color"] = "#ff9800" },
                new() { ["Task"] = "試験", ["Progress"] = 20, ["Rating"] = 1, ["Risk"] = 90, ["Active"] = true, ["Color"] = "red" },
            },
            Columns =
            {
                new ColumnDefinition("作業", "Task"),

                // 0 から 100 の値を棒で表す。棒の上に値も書く
                new ColumnDefinition("進み具合", "Progress")
                {
                    Width = 110,
                    Formatter = "progress",
                    FormatterParams = new ParamBag().With("legend", true),
                },

                // 0 から 5 の値を星の数で表す
                new ColumnDefinition("評価", "Rating") { Formatter = "star" },

                // 0 から 100 の値を色の丸で表す。小さい値から順に、緑・だいだい・赤にする
                new ColumnDefinition("危険度", "Risk")
                {
                    HozAlign = HorizontalAlign.Center,
                    Formatter = "traffic",
                    FormatterParams = new ParamBag().With("color", new[] { "green", "orange", "red" }),
                },

                // true / false をスイッチの形で表す
                new ColumnDefinition("稼働", "Active") { Formatter = "toggle" },

                // 色の名前や "#rrggbb" で、セルを塗る
                new ColumnDefinition("色", "Color") { Formatter = "color", Width = 50 },
            },
        };
        // </shapes>
        return options;
    }
}

/// <summary>表示の書式: 文字で表す書式（link / lookup / rownum / textarea）。</summary>
public sealed class FormattersText : DocExample
{
    public override string Name => "formatters-text";

    public override int Width => 520;

    public override int Height => 170;

    public override TableOptions CreateOptions()
    {
        // <text>
        var options = new TableOptions
        {
            Data = new List<Dictionary<string, object?>>
            {
                new() { ["Site"] = "example.com", ["Status"] = 1, ["Tags"] = new[] { "新規", "急ぎ" } },
                new() { ["Site"] = "example.org", ["Status"] = 2, ["Tags"] = new[] { "保留" } },
                new() { ["Site"] = "example.net", ["Status"] = 3, ["Tags"] = Array.Empty<string>() },
            },
            Columns =
            {
                // 行の番号（表示している順の 1, 2, 3, ...）
                new ColumnDefinition("No.", "RowNum") { Formatter = "rownum", HozAlign = HorizontalAlign.Right, HeaderSort = false },

                // リンク。値の前に urlPrefix を付けたものが、クリックしたときの URL になる
                new ColumnDefinition("サイト", "Site")
                {
                    Formatter = "link",
                    FormatterParams = new ParamBag().With("urlPrefix", "https://"),
                },

                // 値を、決めた表の文字に置き換える
                new ColumnDefinition("状態", "Status")
                {
                    Formatter = "lookup",
                    FormatterParams = new ParamBag().With("1", "受付").With("2", "対応中").With("3", "完了"),
                },

                // 配列の要素を区切り文字でつなぐ
                new ColumnDefinition("タグ", "Tags")
                {
                    Formatter = "array",
                    FormatterParams = new ParamBag().With("delimiter", " / "),
                },
            },
        };
        // </text>
        return options;
    }
}

/// <summary>表示の書式: 関数で独自の表示を作る。</summary>
public sealed class FormattersFunction : DocExample
{
    public override string Name => "formatters-function";

    public override TableOptions CreateOptions()
    {
        // <function>
        var stock = new ColumnDefinition("在庫", "Stock")
        {
            HozAlign = HorizontalAlign.Right,

            // 在庫が 0 の行は赤い太字で「品切れ」と出す
            FormatterFunction = (cell, parameters) =>
            {
                var value = (int)cell.Value!;
                if (value == 0)
                {
                    return new TextContent("品切れ") { Foreground = GridColor.Parse("#d32f2f"), Bold = true };
                }

                return CellContent.FromText(value.ToString("N0", CultureInfo.CurrentCulture));
            },
        };
        // </function>
        var columns = ProductColumns();
        columns[4] = stock;
        return new TableOptions { Data = ProductCatalog.Create(), Columns = columns };
    }
}

/// <summary>表示の書式: 名前で書式を登録する。</summary>
public sealed class FormattersRegister : DocExample
{
    public override string Name => "formatters-register";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <register>
        // アプリの起動時に 1 回だけ登録する。登録した名前は、すべての表で使える
        FormatModule.Formatters["percent"] = (cell, parameters) =>
        {
            var digits = parameters.GetIntOrNull("digits") ?? 0;
            return cell.Value is null
                ? CellContent.Empty
                : CellContent.FromText((Convert.ToDouble(cell.Value, CultureInfo.InvariantCulture) * 100).ToString("F" + digits, CultureInfo.CurrentCulture) + "%");
        };

        // 使う側は、名前と設定を書く
        var column = new ColumnDefinition("割合", "Rate")
        {
            Formatter = "percent",
            FormatterParams = new ParamBag().With("digits", 1),
        };
        // </register>
        return new TableOptions
        {
            Data = new List<Dictionary<string, object?>> { new() { ["Rate"] = 0.1234 }, new() { ["Rate"] = null } },
            Columns = { column },
        };
    }

    public override string? Output(GridTable table) =>
        string.Join("\n", table.GetRows().Select(r => "[" + table.Format.FormatText(r.GetCell("Rate")!) + "]")) + "\n";
}
