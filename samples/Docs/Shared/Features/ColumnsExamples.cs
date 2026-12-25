using Gridulator.Data;

namespace Gridulator.Docs.Features;

/// <summary>列の定義: 主な設定。</summary>
public sealed class ColumnsBasic : DocExample
{
    public override string Name => "columns-basic";

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // 見出しの文字と、値を取り出すプロパティの名前
                new ColumnDefinition("コード", "Code") { Width = 80 },

                // 幅は 120 から 200 の間に収める
                new ColumnDefinition("商品名", "Name") { MinWidth = 120, MaxWidth = 200 },

                // 見出しも値も中央にそろえる
                new ColumnDefinition("分類", "Category")
                {
                    HozAlign = HorizontalAlign.Center,
                    HeaderHozAlign = HorizontalAlign.Center,
                },

                // 値を右にそろえ、利用者には幅を変えさせない
                new ColumnDefinition("価格", "Price") { HozAlign = HorizontalAlign.Right, Resizable = false },

                // 表には出さない（コードから表示できる）
                new ColumnDefinition("在庫", "Stock") { Visible = false },
            },
        };
        // </basic>
        return options;
    }
}

/// <summary>列の定義: 隠した列をコードから表示する。</summary>
public sealed class ColumnsShow : DocExample
{
    public override string Name => "columns-show";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new ColumnsBasic().CreateOptions();

    public override void AfterLoad(GridTable table)
    {
        // <show>
        // 在庫の列を表示する
        table.GetColumn("Stock")!.Show();
        // </show>
    }
}

/// <summary>列の定義: 入れ子の項目。</summary>
public sealed class ColumnsNested : DocExample
{
    public override string Name => "columns-nested";

    public override int Height => 150;

    // <nested-data>
    public sealed class Customer
    {
        public string Name { get; set; } = string.Empty;

        public Address Address { get; set; } = new();
    }

    public sealed class Address
    {
        public string Prefecture { get; set; } = string.Empty;

        public string City { get; set; } = string.Empty;
    }
    // </nested-data>

    public override TableOptions CreateOptions()
    {
        // <nested>
        var options = new TableOptions
        {
            Data = new List<Customer>
            {
                new() { Name = "青木商店", Address = new() { Prefecture = "東京都", City = "千代田区" } },
                new() { Name = "井上食品", Address = new() { Prefecture = "大阪府", City = "大阪市" } },
                new() { Name = "上田青果", Address = new() { Prefecture = "愛知県", City = "名古屋市" } },
            },
            Columns =
            {
                new ColumnDefinition("取引先", "Name"),

                // Address プロパティの中の Prefecture と City
                new ColumnDefinition("都道府県", "Address.Prefecture"),
                new ColumnDefinition("市区町村", "Address.City"),
            },
        };
        // </nested>
        return options;
    }
}

/// <summary>列の定義: 列グループ。</summary>
public sealed class ColumnsGroups : DocExample
{
    public override string Name => "columns-groups";

    public override TableOptions CreateOptions()
    {
        // <groups>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // Field を書かずに Columns を書くと、列グループになる
                new ColumnDefinition("商品")
                {
                    Columns = new List<ColumnDefinition>
                    {
                        new("コード", "Code") { Width = 80 },
                        new("商品名", "Name") { Width = 150 },
                    },
                },
                new ColumnDefinition("分類", "Category"),
                new ColumnDefinition("販売")
                {
                    // グループの見出しは左にそろう。HeaderHozAlign で変えられる
                    HeaderHozAlign = HorizontalAlign.Center,
                    Columns = new List<ColumnDefinition>
                    {
                        new("価格", "Price") { HozAlign = HorizontalAlign.Right },
                        new("在庫", "Stock") { HozAlign = HorizontalAlign.Right },
                    },
                },
            },
        };
        // </groups>
        return options;
    }
}

/// <summary>列の定義: データから列を作る。</summary>
public sealed class ColumnsAuto : DocExample
{
    public override string Name => "columns-auto";

    public override int Width => 600;

    public override TableOptions CreateOptions()
    {
        // <auto>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),

            // Columns を書かずに、最初の行のプロパティから列を作る
            AutoColumns = true,
        };
        // </auto>
        return options;
    }
}
