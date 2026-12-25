namespace Gridulator.Docs.Features;

/// <summary>Menus: a context menu for rows.</summary>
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

            // Shown when a row is right-clicked. Each action receives the row that was clicked
            RowContextMenu = new List<GridMenuItem>
            {
                new("Show name", c => Status = ((Product)c.Row!.Data).Name),
                GridMenuItem.CreateSeparator(),

                // An item with a submenu
                new("Mark as", new List<GridMenuItem>
                {
                    new("Discontinued", c => ((Product)c.Row!.Data).Discontinued = true),
                    new("On sale", c => ((Product)c.Row!.Data).Discontinued = false),
                }),

                // Greyed out (and does nothing) for products that are still in stock
                new("Delete row", c => c.Row!.Delete())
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
        table.MenuOpened += (_, e) => Status = $"Menu opened for {e.Component.Kind}";
        table.MenuClosed += (_, e) => Status = "Menu closed";
        // </events>
    }
}

/// <summary>Menus: the header menu button.</summary>
public sealed class MenusHeader : DocExample
{
    public override string Name => "menus-header";

    public override int Height => 200;

    public override TableOptions CreateOptions()
    {
        // <header>
        // One menu, shared by several columns. c.Column is the column whose button was clicked
        var headerMenu = new List<GridMenuItem>
        {
            new("Sort ascending", c => c.Table.Sort.SetSort(c.Column!.Field!, SortDirection.Asc)),
            new("Sort descending", c => c.Table.Sort.SetSort(c.Column!.Field!, SortDirection.Desc)),
            GridMenuItem.CreateSeparator(),
            new("Hide column", c => c.Column!.Hide()),
        };

        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns =
            {
                new ColumnDefinition("Code", "Code") { Width = 80 },

                // HeaderMenu draws a menu button at the left of the header title
                new ColumnDefinition("Name", "Name") { Width = 150, HeaderMenu = headerMenu },
                new ColumnDefinition("Category", "Category") { HeaderMenu = headerMenu },
                new ColumnDefinition("Price", "Price") { HozAlign = HorizontalAlign.Right },
            },
        };
        // </header>
        return options;
    }
}

/// <summary>Menus: a menu made for each cell, and cell popups.</summary>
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
                new ColumnDefinition("Name", "Name") { Width = 150 },
                new ColumnDefinition("Stock", "Stock")
                {
                    HozAlign = HorizontalAlign.Right,

                    // Make the menu when a cell of this column is right-clicked. c.Cell is the cell
                    ContextMenuFunction = c =>
                    {
                        var product = (Product)c.Row!.Data;
                        if (product.Discontinued) return null; // no menu
                        return new List<GridMenuItem>
                        {
                            new("Add 10", _ => product.Stock += 10),
                            new() { LabelFunction = _ => $"Clear {product.Stock} items", Action = _ => product.Stock = 0 },
                        };
                    },
                },
            },
        };
        // </cell>
        return options;
    }
}

/// <summary>Popups: plain text shown in a small window.</summary>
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
                new ColumnDefinition("Code", "Code") { Width = 80 },
                new ColumnDefinition("Name", "Name")
                {
                    Width = 150,

                    // Fixed text, shown when the header is right-clicked
                    HeaderContextPopup = "Product names as shown in the shop",
                },
                new ColumnDefinition("Price", "Price") { HozAlign = HorizontalAlign.Right },
            },

            // Text made for each row, shown when a row is double-clicked
            RowDblClickPopupFunction = c =>
            {
                var product = (Product)c.Row!.Data;
                return $"{product.Name}\nCategory: {product.Category}\nIn stock: {product.Stock}";
            },
        };
        // </popup>
        return options;
    }
}
