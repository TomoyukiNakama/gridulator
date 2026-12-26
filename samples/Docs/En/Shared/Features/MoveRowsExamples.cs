namespace Gridulator.Docs.Features;

/// <summary>Moving rows: drag the handle column to reorder rows.</summary>
public sealed class MoveRowsHandle : DocExample
{
    public override string Name => "move-rows";

    public override int Width => 500;

    public override int Height => 230;

    public override TableOptions CreateOptions()
    {
        // <handle>
        var columns = ProductColumns();

        // The column that rows are dragged by (the handle). The "handle" formatter draws a ≡ mark
        columns.Insert(0, new ColumnDefinition
        {
            RowHandle = true,
            Formatter = "handle",
            HeaderSort = false,
            Resizable = false,
            Width = 30,
        });

        var options = new TableOptions
        {
            Data = ProductCatalog.Create(),
            Columns = columns,
            MovableRows = true, // Let rows be moved by dragging
            History = true,     // Let a move be undone
        };
        // </handle>
        return options;
    }

    public override void AfterLoad(GridTable table)
    {
        // <moved>
        // When a row has been moved
        table.RowMoved += (sender, e) =>
        {
            var product = (Product)e.Row.Data;
            Console.WriteLine($"Moved {product.Name} to row {e.Row.Position}");
        };
        // </moved>
    }

    // Moving a row from code (the output example)
    public override string? Output(GridTable table)
    {
        // <code>
        var rows = table.GetRows(RowRange.Display);

        // Move the first row below the third row (before: true puts it above)
        table.MoveRow(rows[0], rows[2]);
        // </code>
        return string.Join(Environment.NewLine, table.GetRows(RowRange.Display).Take(4).Select(r => ((Product)r.Data).Name));
    }
}
