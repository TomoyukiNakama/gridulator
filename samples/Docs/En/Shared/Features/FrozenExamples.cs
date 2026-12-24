using Gridulator.Data;

namespace Gridulator.Docs.Features;

/// <summary>Frozen columns: freezing on the left and right.</summary>
public sealed class FrozenBasic : DocExample
{
    public override string Name => "frozen-basic";

    public override TableOptions CreateOptions()
    {
        // <frozen>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // A frozen column at the start is frozen on the left
                new ColumnDefinition("Code", "Code") { Frozen = true },
                new ColumnDefinition("Name", "Name") { Width = 150 },
                new ColumnDefinition("Category", "Category") { Width = 100 },
                new ColumnDefinition("Price", "Price") { Width = 100, HozAlign = HorizontalAlign.Right },
                new ColumnDefinition("Release date", "ReleaseDate")
                {
                    Width = 120,
                    Formatter = "datetime",
                    FormatterParams = new ParamBag().With("outputFormat", "yyyy/MM/dd"),
                },

                // A frozen column at the end is frozen on the right
                new ColumnDefinition("Stock", "Stock") { Frozen = true, HozAlign = HorizontalAlign.Right },
            },
        };
        // </frozen>
        return options;
    }

    public override string? Output(GridTable table) =>
        string.Join("\n", table.GetColumns().Select(c => $"{c.Title}: {c.Frozen}")) + "\n";
}
