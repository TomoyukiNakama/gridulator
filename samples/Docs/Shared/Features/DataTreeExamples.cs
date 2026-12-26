using System.Collections.ObjectModel;

namespace Gridulator.Docs.Features;

// <item>
/// <summary>ツリー表示の 1 行。分類も商品も、この形で表す。</summary>
public class CatalogItem
{
    public string Name { get; set; } = string.Empty;

    public decimal? Price { get; set; }

    public int? Stock { get; set; }

    /// <summary>子の行。子がなければ null。</summary>
    public ObservableCollection<CatalogItem>? Children { get; set; }
}
// </item>

/// <summary>ツリー表示の例で共通に使うデータと列。</summary>
internal static class CatalogTree
{
    // <data>
    public static ObservableCollection<CatalogItem> Create() => new()
    {
        new CatalogItem
        {
            Name = "果物",
            Children = new()
            {
                new CatalogItem { Name = "りんご", Price = 120, Stock = 13 },
                new CatalogItem
                {
                    Name = "ぶどう",
                    Children = new()
                    {
                        new CatalogItem { Name = "巨峰", Price = 480, Stock = 6 },
                        new CatalogItem { Name = "シャインマスカット", Price = 980, Stock = 2 },
                    },
                },
                new CatalogItem { Name = "みかん", Price = 80, Stock = 26 },
            },
        },
        new CatalogItem
        {
            Name = "野菜",
            Children = new()
            {
                new CatalogItem { Name = "キャベツ", Price = 160, Stock = 9 },
                new CatalogItem { Name = "トマト", Price = 200, Stock = 0 },
            },
        },
        new CatalogItem { Name = "その他" },
    };
    // </data>

    public static List<ColumnDefinition> Columns() => new()
    {
        new ColumnDefinition("名前", "Name") { Width = 200 },
        new ColumnDefinition("価格", "Price") { HozAlign = HorizontalAlign.Right },
        new ColumnDefinition("在庫", "Stock") { HozAlign = HorizontalAlign.Right },
    };
}

/// <summary>ツリー表示: 子の行を持つデータを表示する。</summary>
public sealed class DataTreeBasic : DocExample
{
    public override string Name => "data-tree-basic";

    public override int Height => 340;

    public override TableOptions CreateOptions()
    {
        // <basic>
        var options = new TableOptions
        {
            Data = CatalogTree.Create(),
            Columns =
            {
                new ColumnDefinition("名前", "Name") { Width = 200 },
                new ColumnDefinition("価格", "Price") { HozAlign = HorizontalAlign.Right },
                new ColumnDefinition("在庫", "Stock") { HozAlign = HorizontalAlign.Right },
            },

            // ツリーで表示する。子の行は Children プロパティにある
            DataTree = true,
            DataTreeChildField = "Children",

            // 最初からすべて開いておく
            DataTreeStartExpanded = true,
        };
        // </basic>
        return options;
    }
}

/// <summary>ツリー表示: 見た目と最初の開き方を変える。</summary>
public sealed class DataTreeOptions : DocExample
{
    public override string Name => "data-tree-options";

    public override int Height => 260;

    public override TableOptions CreateOptions()
    {
        // <options>
        var options = new TableOptions
        {
            Data = CatalogTree.Create(),
            Columns = CatalogTree.Columns(),
            DataTree = true,
            DataTreeChildField = "Children",

            // 1 段ごとに 24 ずつ字下げし、枝の線は描かない
            DataTreeChildIndent = 24,
            DataTreeBranchElement = false,

            // 一番上の段（level が 0）の行だけ、最初から開いておく
            DataTreeStartExpandedFunction = (row, level) => level == 0,
        };
        // </options>
        return options;
    }
}

/// <summary>ツリー表示: コードから開閉し、子を足す。</summary>
public sealed class DataTreeCode : DocExample
{
    public override string Name => "data-tree-code";

    public override bool HasImage => false;

    private readonly List<string> _log = new();

    public override TableOptions CreateOptions() => new()
    {
        Data = CatalogTree.Create(),
        Columns = CatalogTree.Columns(),
        DataTree = true,
        DataTreeChildField = "Children",
    };

    public override void AfterLoad(GridTable table)
    {
        // <event>
        table.DataTree.RowExpanded += (_, e) => Log($"{e.Row.GetValue("Name")} を開いた");
        table.DataTree.RowCollapsed += (_, e) => Log($"{e.Row.GetValue("Name")} を閉じた");
        // </event>

        // <code>
        // 一番上の段の行（子の行は含まない）
        var fruits = table.GetRows().First(r => (string?)r.GetValue("Name") == "果物");

        // 開く。閉じるときは TreeCollapse、切り替えるときは TreeToggle
        fruits.TreeExpand();

        // 子の行を見る
        foreach (var child in fruits.TreeChildren)
        {
            Log($"  {child.GetValue("Name")}（TreeLevel = {child.TreeLevel}）");
        }

        // 子の行を末尾に足す。データの Children にも足される
        var melon = table.DataTree.AddChild(fruits, new CatalogItem { Name = "メロン", Price = 600, Stock = 3 });

        // 子の行を消す。データの Children からも消える
        melon.Delete();
        // </code>
        Log($"果物の Children の数: {((CatalogItem)fruits.Data).Children!.Count}");
        Log("表示している行: " + string.Join(", ", table.GetRows(RowRange.Display).Select(r => r.GetValue("Name"))));
    }

    private void Log(string text) => _log.Add(text);

    public override string? Output(GridTable table) => string.Join("\n", _log) + "\n";
}

/// <summary>ツリー表示: 子の行もまとめて選び、集計に入れ、開閉のボタンを文字にする。</summary>
public sealed class DataTreeSelectCalc : DocExample
{
    public override string Name => "data-tree-select";

    public override int Height => 300;

    public override TableOptions CreateOptions()
    {
        // <select>
        var columns = CatalogTree.Columns();
        columns[2].BottomCalc = "sum"; // 在庫の合計

        var options = new TableOptions
        {
            Data = CatalogTree.Create(),
            Columns = columns,
            DataTree = true,
            DataTreeChildField = "Children",
            DataTreeStartExpanded = true,
            SelectableRows = true,

            // 行を選ぶと、その下の行もすべて選ぶ（選ぶのをやめるときも同じ）
            DataTreeSelectPropagate = true,

            // 表示している子の行も、集計に入れる
            DataTreeChildColumnCalcs = true,

            // 開閉のボタンを、四角の代わりに文字で描く
            DataTreeExpandElement = "▶",
            DataTreeCollapseElement = "▼",
        };
        // </select>
        return options;
    }

    // 「ぶどう」を閉じて、「果物」を選んだところ
    public override void Prepare(GridTable table)
    {
        var fruit = table.GetRows()[0];
        fruit.TreeChildren[1].TreeCollapse();
        table.Selection.Select(fruit);
    }
}
