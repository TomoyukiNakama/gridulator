using Gridulator.Modules;

namespace Gridulator.Core.Tests;

/// <summary>
/// Paste behaviour that differs from, or goes beyond, upstream Tabulator's clipboard module.
/// </summary>
public class ClipboardPasteTests
{
    public enum Size
    {
        Small,
        Large,
    }

    public sealed class Item
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int Stock { get; set; }

        public int? Spare { get; set; }

        public DateTime Released { get; set; } = new(2024, 1, 2);

        public Size Size { get; set; }
    }

    /// <summary>Row data whose own setter rejects some values with a FormatException.</summary>
    public sealed class StrictRowDictionary : Dictionary<string, object?>, IDictionary<string, object?>
    {
        object? IDictionary<string, object?>.this[string key]
        {
            get => this[key];
            set
            {
                if (value is "bad") throw new FormatException("rejected by the item");
                this[key] = value;
            }
        }
    }

    private static List<Item> Items() => new()
    {
        new Item { Id = 1, Name = "Apple", Stock = 10, Spare = null },
        new Item { Id = 2, Name = "Banana", Stock = 20, Spare = 2 },
    };

    private static GridTable Table(string action, List<Item>? data = null) =>
        new(new TableOptions
        {
            Data = data ?? Items(),
            ClipboardPasteAction = action,
            Index = "Id",
            Columns = new List<ColumnDefinition>
            {
                new("Id", "Id"),
                new("Name", "Name"),
                new("Stock", "Stock"),
                new("Spare", "Spare"),
                new("Released", "Released"),
                new("Size", "Size"),
            },
        });

    // ---- A: text that cannot be converted to the field's type ----
    // Upstream has no typed fields. Gridulator: a paste never throws for a conversion failure; such cells are
    // skipped (left unchanged, or the type's default for a new row) and the rest of the paste applies.

    [Fact]
    public void Range_paste_skips_cells_whose_text_cannot_be_converted_and_applies_the_rest()
    {
        var t = Table("range");
        var start = t.GetRows()[0].GetCell("Name")!;

        // Name, Stock (int), Spare (int?, converted inside the field write), Released (DateTime), Size (enum)
        var rows = t.Clipboard.Paste("Cherry\tabc\txyz\tnot a date\tHuge\nDate\t99999999999\t5\t2025-03-04\tlarge", start);

        Assert.Equal(2, rows.Count);
        var a = (Item)t.GetRows()[0].Data;
        Assert.Equal("Cherry", a.Name);
        Assert.Equal(10, a.Stock);
        Assert.Null(a.Spare);
        Assert.Equal(new DateTime(2024, 1, 2), a.Released);
        Assert.Equal(Size.Small, a.Size);

        var b = (Item)t.GetRows()[1].Data;
        Assert.Equal("Date", b.Name);
        Assert.Equal(20, b.Stock); // overflow is a conversion failure too
        Assert.Equal(5, b.Spare);
        Assert.Equal(new DateTime(2025, 3, 4), b.Released);
        Assert.Equal(Size.Large, b.Size);
    }

    [Fact]
    public void Range_paste_raises_no_change_for_skipped_cells()
    {
        var t = Table("range");
        var changed = new List<string>();
        t.CellValueChanged += (_, e) => changed.Add(e.Cell.Field!);
        t.Clipboard.Paste("Cherry\tabc", t.GetRows()[0].GetCell("Name")!);
        Assert.Equal(new[] { "Name" }, changed);
    }

    [Fact]
    public void Update_paste_skips_fields_whose_text_cannot_be_converted_and_applies_the_rest()
    {
        var t = Table("update");
        var rows = t.Clipboard.Paste("Id\tName\tStock\tReleased\n1\tCherry\tabc\t2025-03-04\n2\tDate\t7\tnope");

        Assert.Equal(2, rows.Count);
        var a = (Item)t.GetRow(1)!.Data;
        Assert.Equal("Cherry", a.Name);
        Assert.Equal(10, a.Stock);
        Assert.Equal(new DateTime(2025, 3, 4), a.Released);
        var b = (Item)t.GetRow(2)!.Data;
        Assert.Equal("Date", b.Name);
        Assert.Equal(7, b.Stock);
        Assert.Equal(new DateTime(2024, 1, 2), b.Released);
    }

    [Theory]
    [InlineData("insert")]
    [InlineData("replace")]
    public void Insert_and_replace_paste_leave_the_default_for_text_that_cannot_be_converted(string action)
    {
        var t = Table(action);
        var rows = t.Clipboard.Paste("Id\tName\tStock\tReleased\n3\tCherry\tabc\tnope");

        var row = Assert.Single(rows);
        var item = Assert.IsType<Item>(row.Data);
        Assert.Equal(3, item.Id);
        Assert.Equal("Cherry", item.Name);
        Assert.Equal(0, item.Stock);
        Assert.Equal(new Item().Released, item.Released); // the value a new item starts with
    }

    [Fact]
    public void Range_paste_does_not_swallow_exceptions_from_the_items_own_setter()
    {
        var t = new GridTable(new TableOptions
        {
            Data = new List<StrictRowDictionary> { new() { ["name"] = "a" } },
            ClipboardPasteAction = "range",
            Columns = new List<ColumnDefinition> { new("Name", "name") },
        });
        Assert.Throws<FormatException>(() => t.Clipboard.Paste("bad\nx", t.GetRows()[0].GetCell("name")!));
    }

    [Fact]
    public void Update_paste_does_not_swallow_exceptions_from_the_items_own_setter()
    {
        var t = new GridTable(new TableOptions
        {
            Data = new List<StrictRowDictionary> { new() { ["id"] = "1", ["name"] = "a" } },
            ClipboardPasteAction = "update",
            Columns = new List<ColumnDefinition> { new("Id", "id"), new("Name", "name") },
        });
        Assert.Throws<FormatException>(() => t.Clipboard.Paste("id\tname\n1\tbad"));
    }

    // ---- B (#41): row-mode paste parses Excel-style quotes ----
    // Upstream's "table" parser splits on \n and \t only, but upstream's copy does not quote either.
    // Gridulator's copy quotes values containing tabs, newlines or quotes, so the row-mode parser reads them back.

    [Theory]
    [InlineData("insert")]
    [InlineData("replace")]
    public void Row_paste_reads_back_quoted_values_written_by_copy(string action)
    {
        var source = Table(action);
        var first = (Item)source.GetRows()[0].Data;
        first.Name = "Big \"red\"\tapple\nfrom Aomori";
        var text = source.Clipboard.ToText(new[] { source.GetRows()[0] }, includeHeader: true);

        var t = Table(action);
        var row = Assert.Single(t.Clipboard.Paste(text));
        var item = (Item)row.Data;
        Assert.Equal("Big \"red\"\tapple\nfrom Aomori", item.Name);
        Assert.Equal(10, item.Stock);
        Assert.Equal(first.Spare, item.Spare);
        Assert.Equal(first.Released, item.Released);
    }

    [Fact]
    public void Update_paste_reads_quoted_values()
    {
        var t = Table("update");
        t.Clipboard.Paste("Id\tName\tStock\n1\t\"a\tb\"\t5\r\n2\t\"line1\nline2\"\t6\r\n");
        Assert.Equal("a\tb", t.GetRow(1)!.GetValue("Name"));
        Assert.Equal(5, t.GetRow(1)!.GetValue("Stock"));
        Assert.Equal("line1\nline2", t.GetRow(2)!.GetValue("Name"));
        Assert.Equal(6, t.GetRow(2)!.GetValue("Stock"));
    }

    [Fact]
    public void Row_paste_of_one_quoted_value_is_still_a_single_value()
    {
        // A quoted value with a tab inside is one value, so (as upstream for any single value) nothing is pasted.
        var t = Table("insert");
        Assert.Empty(t.Clipboard.Paste("\"a\tb\""));
        Assert.Equal(2, t.GetDataCount());
    }

    // ---- E: insert position and rows not found by "update" (upstream pasteActions) ----

    [Fact]
    public void Insert_paste_adds_rows_at_the_bottom_by_default_as_upstream_addData()
    {
        // Upstream pasteActions.insert is table.addData(data) without a position, so AddRowPos applies.
        var t = Table("insert");
        var rows = t.Clipboard.Paste("Id\tName\n3\tCherry\n4\tDate");
        Assert.Equal(new[] { 1, 2, 3, 4 }, t.GetRows().Select(r => ((Item)r.Data).Id).ToArray());
        Assert.Equal(new[] { 3, 4 }, rows.Select(r => ((Item)r.Data).Id).ToArray());
    }

    [Fact]
    public void Insert_paste_adds_rows_at_the_top_with_AddRowPos_top_keeping_their_order()
    {
        var t = Table("insert");
        t.Options.AddRowPos = AddRowPosition.Top;
        t.Clipboard.Paste("Id\tName\n3\tCherry\n4\tDate");
        Assert.Equal(new[] { 3, 4, 1, 2 }, t.GetRows().Select(r => ((Item)r.Data).Id).ToArray());
    }

    [Fact]
    public void Update_paste_adds_rows_not_found_as_upstream_updateOrAddData()
    {
        var t = Table("update");
        var rows = t.Clipboard.Paste("Id\tName\tStock\n2\tBlueberry\t5\n3\tCherry\t7");

        Assert.Equal(2, rows.Count);
        Assert.Same(t.GetRow(2), rows[0]);
        Assert.Equal("Blueberry", ((Item)t.GetRow(2)!.Data).Name);
        var added = Assert.IsType<Item>(rows[1].Data);
        Assert.Equal(3, added.Id);
        Assert.Equal("Cherry", added.Name);
        Assert.Equal(7, added.Stock);
        Assert.Equal(new[] { 1, 2, 3 }, t.GetRows().Select(r => ((Item)r.Data).Id).ToArray());
    }

    [Fact]
    public void Update_paste_adds_rows_without_the_index_column()
    {
        // Upstream findRow(undefined) finds nothing, so every pasted row is added.
        var t = Table("update");
        t.Clipboard.Paste("Name\tStock\nCherry\t7");
        Assert.Equal(3, t.GetDataCount());
        Assert.Equal("Cherry", ((Item)t.GetRows()[2].Data).Name);
    }

    [Fact]
    public void Update_paste_leaves_the_default_for_unconvertible_text_in_added_rows()
    {
        var t = Table("update");
        var rows = t.Clipboard.Paste("Id\tName\tStock\n3\tCherry\tabc");
        var item = Assert.IsType<Item>(Assert.Single(rows).Data);
        Assert.Equal("Cherry", item.Name);
        Assert.Equal(0, item.Stock);
    }

    // ---- D (#47): a single value with a row-mode action ----

    [Theory]
    [InlineData("insert")]
    [InlineData("update")]
    [InlineData("replace")]
    public void Row_paste_ignores_a_single_value_as_upstream(string action)
    {
        // Upstream's "table" parser returns false for one row with fewer than two values, so the paste action
        // does not run (clipboardPasteError is dispatched). Use the "range" action to paste one value into a cell.
        var t = Table(action);
        Assert.Empty(t.Clipboard.Paste("Cherry"));
        Assert.Equal(2, t.GetDataCount());
        Assert.Equal("Apple", t.GetRow(1)!.GetValue("Name"));
    }
}
