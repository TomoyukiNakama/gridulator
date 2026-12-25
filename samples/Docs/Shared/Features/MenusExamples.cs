namespace Gridulator.Docs.Features;

/// <summary>メニュー: 行のコンテキストメニュー。</summary>
public sealed class MenusRow : DocExample
{
    public override string Name => "menus-row";

    public override bool HasImage => false;

    public string Status { get; private set; } = string.Empty;

    public override TableOptions CreateOptions()
    {
        // <row>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = ProductColumns(),

            // 行を右クリックしたときに出す。各項目の処理は、右クリックした行を受け取る
            RowContextMenu = new List<GridMenuItem>
            {
                new("商品名を表示", c => Status = ((Product)c.Row!.Data).Name),
                GridMenuItem.CreateSeparator(),

                // 子メニューを持つ項目
                new("状態", new List<GridMenuItem>
                {
                    new("販売終了にする", c => ((Product)c.Row!.Data).Discontinued = true),
                    new("販売中にする", c => ((Product)c.Row!.Data).Discontinued = false),
                }),

                // 在庫が残っている商品では、灰色で表示して選べなくする
                new("行を削除", c => c.Row!.Delete())
                {
                    DisabledFunction = c => ((Product)c.Row!.Data).Stock > 0,
                },
            },
        };
        // </row>
        return options;
    }

    public override void AfterLoad(GridTable table)
    {
        // <events>
        table.MenuOpened += (_, e) => Status = $"メニューを開きました（{e.Component.Kind}）";
        table.MenuClosed += (_, e) => Status = "メニューを閉じました";
        // </events>
    }
}

/// <summary>メニュー: 見出しのメニューボタン。</summary>
public sealed class MenusHeader : DocExample
{
    public override string Name => "menus-header";

    public override int Height => 200;

    public override TableOptions CreateOptions()
    {
        // <header>
        // 複数の列で同じメニューを使う。c.Column は、ボタンを押した列
        var headerMenu = new List<GridMenuItem>
        {
            new("昇順に並べ替え", c => c.Table.Sort.SetSort(c.Column!.Field!, SortDirection.Asc)),
            new("降順に並べ替え", c => c.Table.Sort.SetSort(c.Column!.Field!, SortDirection.Desc)),
            GridMenuItem.CreateSeparator(),
            new("列を隠す", c => c.Column!.Hide()),
        };

        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("コード", "Code") { Width = 80 },

                // HeaderMenu を設定すると、見出しの題名の左にメニューボタンが出る
                new ColumnDefinition("商品名", "Name") { Width = 150, HeaderMenu = headerMenu },
                new ColumnDefinition("分類", "Category") { HeaderMenu = headerMenu },
                new ColumnDefinition("価格", "Price") { HozAlign = HorizontalAlign.Right },
            },
        };
        // </header>
        return options;
    }
}

/// <summary>メニュー: セルごとに作るメニュー。</summary>
public sealed class MenusCell : DocExample
{
    public override string Name => "menus-cell";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <cell>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("商品名", "Name") { Width = 150 },
                new ColumnDefinition("在庫", "Stock")
                {
                    HozAlign = HorizontalAlign.Right,

                    // この列のセルを右クリックしたときに、メニューを作る。c.Cell は、そのセル
                    ContextMenuFunction = c =>
                    {
                        var product = (Product)c.Row!.Data;
                        if (product.Discontinued) return null; // メニューを出さない
                        return new List<GridMenuItem>
                        {
                            new("10 個増やす", _ => product.Stock += 10),
                            new() { LabelFunction = _ => $"{product.Stock} 個を 0 にする", Action = _ => product.Stock = 0 },
                        };
                    },
                },
            },
        };
        // </cell>
        return options;
    }
}

/// <summary>ポップアップ: 小さな窓に文字を出す。</summary>
public sealed class MenusPopup : DocExample
{
    public override string Name => "menus-popup";

    public override bool HasImage => false;

    public override TableOptions CreateOptions()
    {
        // <popup>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("コード", "Code") { Width = 80 },
                new ColumnDefinition("商品名", "Name")
                {
                    Width = 150,

                    // 決まった文字。見出しを右クリックしたときに出す
                    HeaderContextPopup = "店頭に表示する商品名です",
                },
                new ColumnDefinition("価格", "Price") { HozAlign = HorizontalAlign.Right },
            },

            // 行ごとに作る文字。行をダブルクリックしたときに出す
            RowDblClickPopupFunction = c =>
            {
                var product = (Product)c.Row!.Data;
                return $"{product.Name}\n分類: {product.Category}\n在庫: {product.Stock}";
            },
        };
        // </popup>
        return options;
    }
}
