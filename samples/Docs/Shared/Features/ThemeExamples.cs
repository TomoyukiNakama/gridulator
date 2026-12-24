using Gridulator.Rendering;

namespace Gridulator.Docs.Features;

/// <summary>テーマ: 用意されている暗いテーマを使う。</summary>
public sealed class ThemeMidnight : DocExample
{
    public override string Name => "theme-midnight";

    public override int Height => 260;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <midnight>
        // Load が返した表の Theme に入れる
        table.Theme = GridTheme.Midnight;
        // </midnight>
    }

    public override void Prepare(GridTable table) => table.Sort.SetSort("Price", SortDirection.Desc);
}

/// <summary>テーマ: 色、文字、余白を自分で決める。</summary>
public sealed class ThemeCustom : DocExample
{
    public override string Name => "theme-custom";

    public override int Height => 260;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <custom>
        // 既定のテーマをもとに、一部だけ変える
        var theme = GridTheme.Default;
        theme.HeaderBackground = GridColor.Parse("#2f5597");
        theme.HeaderText = GridColor.FromRgb(255, 255, 255);
        theme.HeaderSeparator = GridColor.Parse("#1f3864");
        theme.RowAltBackground = GridColor.Parse("#eef3fb");
        theme.Background = GridColor.Parse("#ffffff");
        theme.CellFont = new GridFont("Meiryo UI", 13);
        theme.HeaderFont = new GridFont("Meiryo UI", 13, bold: true);
        theme.CellPaddingY = 6;

        // 変えたテーマを入れる。入れた時点で、行の高さと列の幅を計算し直す
        table.Theme = theme;
        // </custom>
    }
}
