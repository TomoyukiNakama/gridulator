using Gridulator.Rendering;

namespace Gridulator.Docs.Features;

/// <summary>Theme: use the built-in dark theme.</summary>
public sealed class ThemeMidnight : DocExample
{
    public override string Name => "theme-midnight";

    // The English column titles are wider, so the image is wider than the default 440 to show the Stock column.
    public override int Width => 480;

    public override int Height => 260;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <midnight>
        // Set it on the Theme of the table that Load returned
        table.Theme = GridTheme.Midnight;
        // </midnight>
    }

    public override void Prepare(GridTable table) => table.Sort.SetSort("Price", SortDirection.Desc);
}

/// <summary>Theme: choose your own colors, fonts and padding.</summary>
public sealed class ThemeCustom : DocExample
{
    public override string Name => "theme-custom";

    // The English column titles are wider, so the image is wider than the default 440 to show the Stock column.
    public override int Width => 480;

    public override int Height => 260;

    public override TableOptions CreateOptions() => new() { Data = ProductCatalog.Create(), Columns = ProductColumns() };

    public override void AfterLoad(GridTable table)
    {
        // <custom>
        // Start from the default theme and change only some parts
        var theme = GridTheme.Default;
        theme.HeaderBackground = GridColor.Parse("#2f5597");
        theme.HeaderText = GridColor.FromRgb(255, 255, 255);
        theme.HeaderSeparator = GridColor.Parse("#1f3864");
        theme.RowAltBackground = GridColor.Parse("#eef3fb");
        theme.Background = GridColor.Parse("#ffffff");
        theme.CellFont = new GridFont("Segoe UI", 13);
        theme.HeaderFont = new GridFont("Segoe UI", 13, bold: true);
        theme.CellPaddingY = 6;

        // Set the changed theme. Row heights and column widths are recalculated when you set it
        table.Theme = theme;
        // </custom>
    }
}
