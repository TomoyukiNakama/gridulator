using Gridulator.Modules;

namespace Gridulator.Docs.Features;

/// <summary>Localization: settings shared by the examples (pagination, groups, header filter).</summary>
internal static class LocalizationSample
{
    public static TableOptions Create()
    {
        var columns = ProductColumnsWithFilter();
        return new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = columns,
            GroupBy = new List<string> { "Category" },
            Pagination = true,
            PaginationSize = 6,
            PaginationCounter = "rows",
        };
    }

    private static List<ColumnDefinition> ProductColumnsWithFilter() => new()
    {
        new ColumnDefinition("Code", "Code") { Width = 80 },
        new ColumnDefinition("Name", "Name") { Width = 150, HeaderFilter = "input" },
        new ColumnDefinition("Category", "Category"),
        new ColumnDefinition("Price", "Price") { HozAlign = HorizontalAlign.Right },
        new ColumnDefinition("Stock", "Stock") { HozAlign = HorizontalAlign.Right },
    };
}

/// <summary>Localization: nothing set (English).</summary>
public sealed class LocalizationDefault : DocExample
{
    public override string Name => "localization-default";

    public override int Width => 560;

    public override TableOptions CreateOptions() => LocalizationSample.Create();
}

/// <summary>Localization: switch to Japanese.</summary>
public sealed class LocalizationJa : DocExample
{
    public override string Name => "localization-ja";

    public override int Width => 560;

    public override TableOptions CreateOptions()
    {
        var options = LocalizationSample.Create();

        // <ja>
        // Show the grid's own text in Japanese
        options.Locale = "ja";
        // </ja>
        return options;
    }
}

/// <summary>Localization: choose some of the text yourself.</summary>
public sealed class LocalizationCustom : DocExample
{
    public override string Name => "localization-custom";

    public override int Width => 560;

    public override TableOptions CreateOptions()
    {
        // <custom>
        // Add a language named "symbols" that changes only the pagination buttons.
        // Keys not listed here use the English text.
        // Do this once, before creating tables (it affects every table in the app)
        if (!LocalizeModule.Languages.ContainsKey("symbols"))
        {
            LocalizeModule.Languages["symbols"] = new Dictionary<string, string>
            {
                ["pagination|first"] = "≪",
                ["pagination|prev"] = "‹",
                ["pagination|next"] = "›",
                ["pagination|last"] = "≫",
            };
        }

        var options = LocalizationSample.Create();
        options.Locale = "symbols";
        // </custom>
        return options;
    }
}
