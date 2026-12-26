using Gridulator.Data;

namespace Gridulator.Docs.Features;

/// <summary>列の幅とレイアウト: レイアウトの種類ごとの画像（共通部分）。</summary>
public abstract class LayoutModeExample : DocExample
{
    public override int Height => 150;

    protected abstract LayoutMode Mode { get; }

    public override TableOptions CreateOptions() => new()
    {
        Data = ProductCatalog.Create().Take(4).ToList(),
        Layout = Mode,
        Columns =
        {
            new ColumnDefinition("コード", "Code"),
            new ColumnDefinition("商品名", "Name"),
            new ColumnDefinition("価格", "Price") { HozAlign = HorizontalAlign.Right },
        },
    };
}

public sealed class LayoutFitData : LayoutModeExample
{
    public override string Name => "layout-fitdata";

    protected override LayoutMode Mode => LayoutMode.FitData;
}

public sealed class LayoutFitDataFill : LayoutModeExample
{
    public override string Name => "layout-fitdatafill";

    protected override LayoutMode Mode => LayoutMode.FitDataFill;
}

public sealed class LayoutFitDataStretch : LayoutModeExample
{
    public override string Name => "layout-fitdatastretch";

    protected override LayoutMode Mode => LayoutMode.FitDataStretch;
}

public sealed class LayoutFitDataTable : LayoutModeExample
{
    public override string Name => "layout-fitdatatable";

    protected override LayoutMode Mode => LayoutMode.FitDataTable;
}

/// <summary>列の幅とレイアウト: FitColumns（最小のコード）。</summary>
public sealed class LayoutFitColumns : DocExample
{
    public override string Name => "layout-fitcolumns";

    public override int Height => 150;

    public override TableOptions CreateOptions()
    {
        // <fitcolumns>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),

            // 列の幅を合わせて、表の幅にちょうど収める
            Layout = LayoutMode.FitColumns,
            Columns =
            {
                new ColumnDefinition("コード", "Code"),

                // 残りの幅を、ほかの列の 2 倍もらう
                new ColumnDefinition("商品名", "Name") { WidthGrow = 2 },
                new ColumnDefinition("価格", "Price") { HozAlign = HorizontalAlign.Right },
            },
        };
        // </fitcolumns>
        return options;
    }
}

/// <summary>列の幅とレイアウト: 幅の指定（ピクセルと割合）。</summary>
public sealed class LayoutWidth : DocExample
{
    public override string Name => "layout-width";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <width>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // ピクセルで指定する
                new ColumnDefinition("コード", "Code") { Width = 80 },

                // 指定しない列は、見出しと値の幅に合わせる。ただし最初は 60 まで
                new ColumnDefinition("商品名", "Name") { MaxInitialWidth = 60 },

                // 表の幅に対する割合で指定する
                new ColumnDefinition("分類", "Category") { Width = "20%" },
            },
        };
        // </width>
        return options;
    }

    public override string? Output(GridTable table) =>
        string.Join(", ", table.GetColumns().Select(c => $"{c.Title}={c.Width}")) + "\n";
}

/// <summary>列の幅とレイアウト: コードから列を操作する。</summary>
public sealed class LayoutCode : DocExample
{
    public override string Name => "layout-code";

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <events>
        table.ColumnMoved += (_, e) => Log($"移動: {e.Column.Title}");
        table.ColumnResized += (_, e) => Log($"幅の変更: {e.Column.Title} = {e.Column.Width}");
        table.ColumnVisibilityChanged += (_, e) => Log($"表示の切り替え: {e.Column.Title} = {e.Column.Visible}");
        table.ColumnAdded += (_, e) => Log($"追加: {e.Column.Title}");
        table.ColumnDeleted += (_, e) => Log($"削除: {e.Column.Title}");
        // </events>

        // <code>
        // 項目名で列を探す
        var code = table.GetColumn("Code")!;
        var name = table.GetColumn("Name")!;
        var price = table.GetColumn("Price")!;

        // 価格の列を、商品名の列の前に動かす
        table.MoveColumn(price, name, after: false);

        // 商品名の列の幅を 120 にする
        name.SetWidth(120);

        // コードの列を隠す（Show で戻る）
        code.Hide();

        // 発売日の列を、在庫の列の後ろに足す
        var stock = table.GetColumn("Stock")!;
        table.AddColumn(
            new ColumnDefinition("発売日", "ReleaseDate")
            {
                Formatter = "datetime",
                FormatterParams = new ParamBag().With("outputFormat", "yyyy/MM/dd"),
            },
            relativeTo: stock);

        // 分類の列を消す
        table.DeleteColumn(table.GetColumn("Category")!);

        // 今の列を、表示の順に並べる
        Log(string.Join(", ", table.GetColumns().Select(c => c.Title)));
        // </code>
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>列の幅とレイアウト: 列の移動を許す。</summary>
public sealed class LayoutMovable : DocExample
{
    public override string Name => "layout-movable";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <movable>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),

            // 見出しをドラッグして列を動かせるようにする
            MovableColumns = true,
            Columns =
            {
                // この列だけは動かせない
                new ColumnDefinition("コード", "Code") { Movable = false },
                new ColumnDefinition("商品名", "Name"),
                new ColumnDefinition("分類", "Category"),
            },
        };
        // </movable>
        return options;
    }
}

/// <summary>列の幅とレイアウト: 行の高さを変えさせる。</summary>
public sealed class LayoutResizableRows : DocExample
{
    public override string Name => "layout-resizable-rows";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <resizable-rows>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 行の下の境目をドラッグして、行の高さを変えられるようにする
            ResizableRows = true,
        };
        // </resizable-rows>
        return options;
    }

    public override void AfterLoad(GridTable table)
    {
        // <row-resized>
        table.RowResized += (sender, e) => Console.WriteLine($"{e.Row.Position} 行目の高さ: {e.Row.Height}");
        // </row-resized>
    }
}

/// <summary>列の幅とレイアウト: 入らない列を隠して、行の下に並べる。</summary>
public sealed class LayoutResponsive : DocExample
{
    public override string Name => "layout-responsive";

    public override int Width => 360;

    public override int Height => 260;

    public override TableOptions CreateOptions()
    {
        // <responsive>
        var columns = ProductColumns();
        columns[1].Responsive = 0; // 商品名は隠さない
        columns[2].Responsive = 2; // 分類を最初に隠す

        // 行ごとに、隠した列の一覧を開け閉めするボタンの列（列が隠れている間だけ出る）
        columns.Insert(0, new ColumnDefinition { Formatter = "responsiveCollapse", Responsive = 0, HeaderSort = false, Width = 30 });

        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = columns,

            // 表の幅に入らない列を隠し、その値を行の下に並べる
            ResponsiveLayout = ResponsiveLayoutMode.Collapse,
        };
        // </responsive>
        return options;
    }
}
