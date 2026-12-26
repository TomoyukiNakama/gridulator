using System.IO;

namespace Gridulator.Docs.Features;

/// <summary>取り込み: CSV の文字を表のデータにする。</summary>
public sealed class ImportCsv : DocExample
{
    public override string Name => "import-csv";

    public override int Height => 104;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <csv>
        // 1 行目は見出し。見出しの名前で、値を入れる列が決まる
        string csv =
            "コード,商品名,価格\n" +
            "N-001,ほうじ茶,150\n" +
            "N-002,\"どら焼き, 粒あん\",220\n";
        bool ok = table.Import.Import(csv);
        // </csv>
    }

    public override string? Output(GridTable table) =>
        string.Join("\n", table.GetData().Cast<Product>().Select(p => $"{p.Code} {p.Name} {p.Price} (価格の型: {p.Price.GetType().Name})")) + "\n";
}

/// <summary>取り込み: ファイルを読み、うまく読めなかったときに知らせる。</summary>
public sealed class ImportFile : DocExample
{
    public override string Name => "import-file";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override string? Output(GridTable table)
    {
        var path = Path.Combine(Path.GetTempPath(), "gridulator-docs-import.json");
        File.WriteAllText(path, "[{\"Code\":\"N-001\",\"Name\":\"ほうじ茶\"");
        var log = new System.Text.StringBuilder();
        table.Import.ImportError += (sender, message) => log.AppendLine("ImportError: " + message);
        var ok = Load(table, path);
        File.Delete(path);
        return log + $"戻り値: {ok}、行の数: {table.GetDataCount()}（元のまま）\n";
    }

    private static bool Load(GridTable table, string path)
    {
        // <file>
        // ファイルを読むのはアプリの仕事。読んだ文字を Import に渡す
        string text = File.ReadAllText(path);
        return table.Import.Import(text, "json");
        // </file>
    }
}

/// <summary>取り込み: 値を直す、取り込む前に確かめる。</summary>
public sealed class ImportOptions : DocExample
{
    public override string Name => "import-options";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <options>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 値の前後の空白を取る
            ImportValueTransform = (value, row) => value is string s ? s.Trim() : value,

            // 100 行より多いときは取り込まない。null を返すと取り込む
            ImportDataValidator = rows => rows.Count > 100 ? "100 行までにしてください" : null,
        };
        // </options>
        return options;
    }

    public override string? Output(GridTable table)
    {
        table.Import.Import("コード,商品名\n N-001 , ほうじ茶 \n");
        var p = (Product)table.GetData()[0];
        return $"[{p.Code}] [{p.Name}]\n";
    }
}
