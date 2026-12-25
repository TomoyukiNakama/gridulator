namespace Gridulator.Core.Tests;

// Behaviour of Tabulator src/js/core/RowManager.js (getRows, findRow, addRows) and Tabulator.js (getRows, getRow, addData).
public class RowAccessTests
{
    private static GridTable People(Action<TableOptions>? configure = null)
    {
        var o = new TableOptions { Columns = TestData.PeopleColumns(), Data = TestData.People() };
        configure?.Invoke(o);
        return new GridTable(o);
    }

    private static int[] Ids(IEnumerable<Row> rows) => rows.Select(r => Convert.ToInt32(r.Index, System.Globalization.CultureInfo.InvariantCulture)).ToArray();

    // ---------- #43: GetRows() returns a copy ----------

    [Fact]
    public void GetRows_all_returns_a_copy_so_rows_can_be_deleted_while_iterating()
    {
        // Upstream getRows builds a new array of row components for every range.
        var t = People();
        var rows = t.GetRows();
        foreach (var row in t.GetRows())
        {
            if (Convert.ToInt32(row.Index, System.Globalization.CultureInfo.InvariantCulture) % 2 == 1) t.DeleteRow(row);
        }

        Assert.Equal(new[] { 2, 4 }, Ids(t.GetRows()));
        Assert.Equal(5, rows.Count); // an earlier result does not change
    }

    [Fact]
    public void GetRows_all_is_not_the_internal_list()
    {
        var t = People();
        Assert.NotSame(t.RowManager.Rows, t.GetRows());
        Assert.False(t.GetRows() is List<Row>);
    }

    // ---------- #48: GetRow(null) ----------

    public sealed class Product
    {
        public string Code { get; set; } = "";

        public string Name { get; set; } = "";
    }

    [Fact]
    public void GetRow_null_finds_no_row_even_when_rows_have_no_index_value()
    {
        // Upstream findRow returns false for null and undefined, so getRow(undefined) finds nothing.
        var t = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("Code", "Code"), new("Name", "Name") },
            Data = new[] { new Product { Code = "A", Name = "Apple" }, new Product { Code = "B", Name = "Banana" } },
        });
        Assert.All(t.GetRows(), r => Assert.Null(r.Index)); // no "id" member
        Assert.Null(t.GetRow(null));
    }

    [Fact]
    public void GetRow_null_finds_no_row_for_dictionary_rows_with_null_id()
    {
        var t = new GridTable(new TableOptions
        {
            Columns = TestData.PeopleColumns(),
            Data = new[] { TestData.Row(("id", null), ("name", "No id")), TestData.Row(("id", 1), ("name", "One")) },
        });
        Assert.Null(t.GetRow(null));
        Assert.Equal("One", t.GetRow(1)!.GetValue("name"));
    }

    [Fact]
    public void GetRow_by_custom_index_field_still_works()
    {
        var t = new GridTable(new TableOptions
        {
            Index = "Code",
            Columns = new List<ColumnDefinition> { new("Code", "Code"), new("Name", "Name") },
            Data = new[] { new Product { Code = "A", Name = "Apple" }, new Product { Code = "B", Name = "Banana" } },
        });
        Assert.Equal("Banana", ((Product)t.GetRow("B")!.Data).Name);
        Assert.Null(t.GetRow(null));
    }

    // ---------- #49: AddData(top: true) order ----------

    [Fact]
    public void AddData_top_keeps_input_order_in_table_and_in_result()
    {
        // Upstream addRows reverses the data array in place and adds each item to the top, so the table shows the
        // items in the given order. It returns the rows in insertion (reversed) order, but because the caller's array
        // was reversed too, result[i] still matches data[i]. Here the input is not changed, so the result is in
        // input order.
        var t = People();
        var data = new[] { TestData.Row(("id", 10), ("name", "A")), TestData.Row(("id", 11), ("name", "B")), TestData.Row(("id", 12), ("name", "C")) };
        var added = t.AddData(data, top: true);
        Assert.Equal(new[] { 10, 11, 12 }, Ids(added));
        Assert.Equal(new[] { 10, 11, 12, 1, 2, 3, 4, 5 }, Ids(t.GetRows()));
        Assert.Equal(new[] { 10, 11, 12, 1, 2, 3, 4, 5 }, Ids(t.GetRows(RowRange.Display)));
        Assert.Equal(10, Convert.ToInt32(data[0]["id"], System.Globalization.CultureInfo.InvariantCulture)); // input not reordered
    }

    [Fact]
    public void AddData_top_from_AddRowPos_option_keeps_input_order()
    {
        var t = People(o => o.AddRowPos = AddRowPosition.Top);
        var added = t.AddData(new[] { TestData.Row(("id", 10)), TestData.Row(("id", 11)) });
        Assert.Equal(new[] { 10, 11 }, Ids(added));
        Assert.Equal(new[] { 10, 11, 1, 2, 3, 4, 5 }, Ids(t.GetRows()));
    }

    [Fact]
    public void AddData_bottom_keeps_input_order()
    {
        var t = People();
        var added = t.AddData(new[] { TestData.Row(("id", 10)), TestData.Row(("id", 11)) }, top: false);
        Assert.Equal(new[] { 10, 11 }, Ids(added));
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 10, 11 }, Ids(t.GetRows()));
    }
}
