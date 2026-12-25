using Gridulator.Data;
using Gridulator.Input;

namespace Gridulator.Docs.Features;

/// <summary>イベント: セルと見出しのクリック。</summary>
public sealed class EventsClick : DocExample
{
    public override string Name => "events-click";

    public override bool HasImage => false;

    public string Status { get; private set; } = string.Empty;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <click>
        table.CellClick += (_, e) =>
        {
            // e.Cell はクリックしたセル。行のデータは e.Cell.Row.Data
            var product = (Product)e.Cell.Row.Data;
            var ctrl = (e.Modifiers & KeyModifiers.Control) != 0;
            Status = $"{product.Name} の {e.Cell.Column.Title} をクリック（Ctrl: {ctrl}）";
        };

        table.CellDoubleClick += (_, e) =>
            Status = $"{e.Cell.Value} をダブルクリック";

        table.HeaderClick += (_, e) =>
            Status = $"見出し {e.Column.Title} をクリック。並び: {e.Column.SortDirection}";
        // </click>
    }
}

/// <summary>イベント: リンクの列。</summary>
public sealed class EventsLink : DocExample
{
    public override string Name => "events-link";

    public override TableOptions CreateOptions()
    {
        // <link>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // コードをリンクとして表示する。URL は urlPrefix の後にコードを付けたもの
                new ColumnDefinition("コード", "Code")
                {
                    Width = 80,
                    Formatter = "link",
                    FormatterParams = new ParamBag().With("urlPrefix", "https://example.com/products/"),
                },
                new ColumnDefinition("商品名", "Name") { Width = 150 },
                new ColumnDefinition("分類", "Category"),
            },
        };
        // </link>
        return options;
    }
}

/// <summary>イベント: 行のクリック、マウスの下の行、フォーカスのあるセル。</summary>
public sealed class EventsRow : DocExample
{
    public override string Name => "events-row";

    public override bool HasImage => false;

    public string Status { get; private set; } = string.Empty;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <row>
        table.RowClick += (_, e) =>
        {
            // e.Row はクリックした行。e.Cell はマウスの下のセル
            var product = (Product)e.Row.Data;
            Status = $"{product.Name} をクリック（列は {e.Cell.Column.Title}）";
        };

        table.RowDoubleClick += (_, e) => Status = $"{((Product)e.Row.Data).Name} をダブルクリック";

        // 右ボタンを行の上で離したときに起きる
        table.RowContextMenu += (_, e) => Status = $"{((Product)e.Row.Data).Name} を右クリック";

        table.RowMouseEnter += (_, e) => Status = $"{((Product)e.Row.Data).Name} の上にマウス";
        table.RowMouseLeave += (_, e) => Status = string.Empty;
        // </row>

        // <focus>
        table.FocusedCellChanged += (_, e) =>
        {
            // フォーカスのあるセルがなくなったときは、e.NewCell は null
            Status = e.NewCell is { } cell ? $"フォーカス: {cell.Column.Title} = {cell.Value}" : "フォーカスなし";
        };
        // </focus>
    }
}
