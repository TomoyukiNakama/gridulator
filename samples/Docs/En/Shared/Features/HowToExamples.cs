using System.Globalization;
using System.IO;
using Gridulator.Data;
using Gridulator.Rendering;

namespace Gridulator.Docs.Features;

/// <summary>Code of the how-to page. No images are taken.</summary>
public static class HowToExamples
{
    public static List<Product> SelectedProducts(GridTable table)
    {
        // <selected>
        // Get the data of the selected rows (the Product objects passed to Load or ItemsSource)
        var products = table.Selection.SelectedRows
            .Select(row => (Product)row.GetData())
            .ToList();
        // </selected>
        return products;
    }

    public static void DeleteSelected(GridTable table)
    {
        // <delete-selected>
        // Deleting changes SelectedRows, so copy it with ToList() first
        foreach (var row in table.Selection.SelectedRows.ToList())
        {
            row.Delete();
        }
        // </delete-selected>
    }

    public static ColumnDefinition Yen() =>
        // <yen>
        new ColumnDefinition("Price", "Price")
        {
            HozAlign = HorizontalAlign.Right,
            Formatter = "money",
            FormatterParams = new ParamBag()
                .With("symbol", "¥")   // The symbol
                .With("precision", 0), // Number of decimal places
        };
        // </yen>

    public static ColumnDefinition RedWhenEmpty() =>
        // <color>
        new ColumnDefinition("Stock", "Stock")
        {
            HozAlign = HorizontalAlign.Right,

            // Bold red when the stock is 0
            FormatterFunction = (cell, parameters) =>
            {
                var stock = (int)cell.Value!;
                return new TextContent(stock.ToString(CultureInfo.CurrentCulture))
                {
                    Foreground = stock == 0 ? GridColor.FromRgb(200, 0, 0) : null,
                    Bold = stock == 0,
                };
            },
        };
        // </color>

    public static List<ColumnDefinition> EditableColumns() =>
        // <editable>
        new List<ColumnDefinition>
        {
            // Columns without an Editor cannot be edited
            new ColumnDefinition("Code", "Code"),

            // The price of discontinued products cannot be changed
            new ColumnDefinition("Price", "Price")
            {
                Editor = "number",
                EditableFunction = cell => !((Product)cell.Row.GetData()).Discontinued,
            },
        };
        // </editable>

    public static ColumnDefinition PositiveInteger() =>
        // <validate>
        new ColumnDefinition("Stock", "Stock")
        {
            Editor = "number",

            // Accept only integers of 0 or more. Other values cannot be committed
            Validators = new List<string> { "required", "integer", "min:0" },
        };
        // </validate>

    public static void ShowCount(GridTable table, Action<string> show)
    {
        // <count>
        // Show the number of remaining rows after each filter
        table.DataFiltered += (_, e) => show($"{e.Rows.Count} of {table.GetDataCount()} rows");
        // </count>
    }

    public static void HiddenColumn(GridTable table)
    {
        // <hidden>
        // With Visible = false in the column definition, the column starts hidden
        // new ColumnDefinition("Stock", "Stock") { Visible = false }

        // Show it later (Hide() hides it)
        table.GetColumn("Stock")!.Show();
        // </hidden>
    }

    public static void OpenDetails(GridTable table, Action<Product> open)
    {
        // <double-click>
        // Open the details of the product when a cell is double-clicked
        table.CellDoubleClick += (_, e) => open((Product)e.Cell.Row.GetData());
        // </double-click>
    }

    public static ColumnDefinition Total() =>
        // <total>
        // Show the total stock at the bottom
        new ColumnDefinition("Stock", "Stock") { BottomCalc = "sum" };
        // </total>

    public static void SaveAndRestore(GridTable table, string path)
    {
        // <persist>
        // When closing, save the column order, widths, sorting and more as text
        File.WriteAllText(path, table.Persistence.Save());

        // Restore it the next time (after Load)
        if (File.Exists(path)) table.Persistence.Restore(File.ReadAllText(path));
        // </persist>
    }
}
