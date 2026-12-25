using Gridulator.Data;

namespace Gridulator.Docs.Features;

/// <summary>Column definitions: the main settings.</summary>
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
                // The header text, and the name of the property to read the value from
                new ColumnDefinition("Code", "Code") { Width = 80 },

                // Keep the width between 120 and 200
                new ColumnDefinition("Name", "Name") { MinWidth = 120, MaxWidth = 200 },

                // Center both the header and the values
                new ColumnDefinition("Category", "Category")
                {
                    HozAlign = HorizontalAlign.Center,
                    HeaderHozAlign = HorizontalAlign.Center,
                },

                // Align the values to the right, and do not let the user change the width
                new ColumnDefinition("Price", "Price") { HozAlign = HorizontalAlign.Right, Resizable = false },

                // Do not show it in the table (it can be shown from code)
                new ColumnDefinition("Stock", "Stock") { Visible = false },
            },
        };
        // </basic>
        return options;
    }
}

/// <summary>Column definitions: showing a hidden column from code.</summary>
public sealed class ColumnsShow : DocExample
{
    public override string Name => "columns-show";

    public override bool HasImage => false;

    public override TableOptions CreateOptions() => new ColumnsBasic().CreateOptions();

    public override void AfterLoad(GridTable table)
    {
        // <show>
        // Show the Stock column
        table.GetColumn("Stock")!.Show();
        // </show>
    }
}

/// <summary>Column definitions: nested fields.</summary>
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
        public string State { get; set; } = string.Empty;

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
                new() { Name = "Aoki Store", Address = new() { State = "Washington", City = "Seattle" } },
                new() { Name = "Baker Foods", Address = new() { State = "Oregon", City = "Portland" } },
                new() { Name = "Carter Produce", Address = new() { State = "California", City = "San Diego" } },
            },
            Columns =
            {
                new ColumnDefinition("Customer", "Name"),

                // State and City inside the Address property
                new ColumnDefinition("State", "Address.State"),
                new ColumnDefinition("City", "Address.City"),
            },
        };
        // </nested>
        return options;
    }
}

/// <summary>Column definitions: column groups.</summary>
public sealed class ColumnsGroups : DocExample
{
    public override string Name => "columns-groups";

    public override int Width => 480;

    public override TableOptions CreateOptions()
    {
        // <groups>
        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                // A column with Columns and no Field is a column group
                new ColumnDefinition("Product")
                {
                    Columns = new List<ColumnDefinition>
                    {
                        new("Code", "Code") { Width = 80 },
                        new("Name", "Name") { Width = 150 },
                    },
                },
                new ColumnDefinition("Category", "Category"),
                new ColumnDefinition("Sales")
                {
                    // The group title is left-aligned by default. HeaderHozAlign changes it
                    HeaderHozAlign = HorizontalAlign.Center,
                    Columns = new List<ColumnDefinition>
                    {
                        new("Price", "Price") { HozAlign = HorizontalAlign.Right },
                        new("Stock", "Stock") { HozAlign = HorizontalAlign.Right },
                    },
                },
            },
        };
        // </groups>
        return options;
    }
}

/// <summary>Column definitions: creating columns from the data.</summary>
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

            // No Columns: create the columns from the properties of the first row
            AutoColumns = true,
        };
        // </auto>
        return options;
    }
}
