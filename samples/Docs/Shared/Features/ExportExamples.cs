using System.Globalization;
using System.IO;
using Gridulator.Data;
using Gridulator.Modules;

namespace Gridulator.Docs.Features;

/// <summary>書き出し: CSV。</summary>
public sealed class ExportCsv : DocExample
{
    public override string Name => "export-csv";

    public override int Height => 200;

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns = ProductColumns(),
        InitialSort = new List<SortSpec> { new("Price", SortDirection.Desc) },
    };

    public override void AfterLoad(GridTable table) => table.Filter.SetFilter("Category", "=", "菓子");

    public override string? Output(GridTable table)
    {
        // <csv>
        // 絞り込みと並べ替えの後の行を、CSV の文字にする
        string csv = table.Export.ToCsv();
        // </csv>
        return csv + "\n";
    }
}

/// <summary>書き出し: CSV をファイルに保存する。</summary>
public sealed class ExportFile : DocExample
{
    public override string Name => "export-file";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override string? Output(GridTable table)
    {
        var path = Path.Combine(Path.GetTempPath(), "gridulator-docs-export.csv");
        Save(table, path);
        var bytes = File.ReadAllBytes(path);
        File.Delete(path);
        return $"ファイルの先頭の 4 バイト: {bytes[0]:X2} {bytes[1]:X2} {bytes[2]:X2} {bytes[3]:X2}\n";
    }

    private static void Save(GridTable table, string path)
    {
        // <file>
        // Excel で開く CSV は、先頭に BOM を付けると文字化けしない。
        // File.WriteAllText は、エンコードを書かなければ UTF-8 で保存する
        string csv = table.Export.ToCsv(bom: true);
        File.WriteAllText(path, csv);
        // </file>
    }
}

/// <summary>書き出し: JSON。</summary>
public sealed class ExportJson : DocExample
{
    public override string Name => "export-json";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override string? Output(GridTable table)
    {
        // <json>
        // 先頭の 2 行だけを、JSON の文字にする
        string json = table.Export.ToJson(table.GetRows(RowRange.Active).Take(2));
        // </json>
        return json + "\n";
    }
}

/// <summary>書き出し: 列ごとの設定（書き出さない列、書き出す値の形）。</summary>
public sealed class ExportColumns : DocExample
{
    public override string Name => "export-columns";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <columns>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("コード", "Code"),
                new ColumnDefinition("商品名", "Name"),

                // 書き出さない（クリップボードにもコピーしない）
                new ColumnDefinition("在庫", "Stock") { Download = false },

                // 書き出すときだけ、値の形を変える
                new ColumnDefinition("発売日", "ReleaseDate")
                {
                    Formatter = "datetime",
                    FormatterParams = new ParamBag().With("outputFormat", "yyyy/MM/dd"),
                    Accessor = (value, data, type, parameters, cell) =>
                        type == "download" && value is DateTime d ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : value,
                },
            },
        };
        // </columns>
        return options;
    }

    public override string? Output(GridTable table) => table.Export.ToCsv(table.GetRows().Take(2)) + "\n";
}

/// <summary>書き出し: JSON も CSV と同じく Download = false の列と非表示の列を出さない。</summary>
public sealed class ExportJsonColumns : DocExample
{
    public override string Name => "export-json-columns";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns =
        {
            new ColumnDefinition("コード", "Code"),
            new ColumnDefinition("在庫", "Stock") { Download = false },
            new ColumnDefinition("価格", "Price") { Visible = false },
        },
    };

    public override string? Output(GridTable table) =>
        "ToCsv:\n" + table.Export.ToCsv(table.GetRows().Take(1)) + "\nToJson:\n" + table.Export.ToJson(table.GetRows().Take(1), indent: false) + "\n";
}

/// <summary>書き出し: Excel（xlsx）のファイル。</summary>
public sealed class ExportXlsx : DocExample
{
    public override string Name => "export-xlsx";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override string? Output(GridTable table)
    {
        var path = Path.Combine(Path.GetTempPath(), "gridulator-docs-export.xlsx");
        Save(table, path);
        var bytes = File.ReadAllBytes(path);
        File.Delete(path);
        return $"ファイルの先頭の 2 バイト: {bytes[0]:X2} {bytes[1]:X2}（xlsx は zip の形式）\n";
    }

    private static void Save(GridTable table, string path)
    {
        // <xlsx>
        // シートの名前を付けて、Excel のファイルにする
        byte[] xlsx = table.Export.ToXlsx(sheetName: "商品");
        File.WriteAllBytes(path, xlsx);
        // </xlsx>
    }
}

/// <summary>書き出し: HTML の表。</summary>
public sealed class ExportHtml : DocExample
{
    public override string Name => "export-html";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table) => table.Filter.SetFilter("Code", "in", new[] { "P-001", "P-002" });

    public override string? Output(GridTable table)
    {
        // <html>
        // 絞り込みの後の行（ここでは 2 行）を、HTML の <table> にする
        string html = table.Export.ToHtml();
        // </html>
        return html.Replace("<tr", "\n<tr").Replace("</tbody>", "\n</tbody>") + "\n";
    }
}

/// <summary>書き出し: JSON Lines。</summary>
public sealed class ExportJsonLines : DocExample
{
    public override string Name => "export-jsonl";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override string? Output(GridTable table)
    {
        // <jsonl>
        // 1 行に 1 つの JSON オブジェクトを書く
        string lines = table.Export.ToJsonLines(table.GetRows(RowRange.Active).Take(2));
        // </jsonl>
        return lines + "\n";
    }
}

/// <summary>書き出し: 書き出す表のデータを受け取り、好きな形式で書く。</summary>
public sealed class ExportList : DocExample
{
    public override string Name => "export-list";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create(),
        Columns = ProductColumns(),
        GroupBy = new List<string> { "Category" },
    };

    public override void AfterLoad(GridTable table) => table.Filter.SetFilter("Code", "in", new[] { "P-001", "P-002", "P-009" });

    public override string? Output(GridTable table)
    {
        // <list>
        var text = new System.Text.StringBuilder();
        foreach (ExportRow row in table.Export.GetExportList())
        {
            // Text は画面に出る形の文字。並んだセルを「|」でつなぐ。
            // ほかのセルにまたがって覆われた所は null になる
            var cells = row.Cells.Select(cell => cell?.Text ?? "");
            text.AppendLine(row.Kind + ": " + string.Join(" | ", cells));
        }
        // </list>
        return text.ToString();
    }
}
