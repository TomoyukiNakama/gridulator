using Gridulator.Input;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

// User-facing replacements for the (now internal) RowManager / ColumnManager / GridController members.
public class PublicApiTests
{
    [Fact]
    public void GetRows_ranges_follow_tabulator_getRows()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.Pagination = true;
            o.PaginationSize = 2;
        });
        t.Filter.SetFilter("age", ">", 10);
        t.Sort.SetSort("age", SortDirection.Desc);

        Assert.Equal(new object?[] { 1, 2, 3, 4, 5 }, t.GetRows().Select(r => r.Index)); // load order
        Assert.Equal(new object?[] { 4, 3, 5, 1 }, t.GetRows(RowRange.Active).Select(r => r.Index));
        Assert.Equal(new object?[] { 4, 3 }, t.GetRows(RowRange.Display).Select(r => r.Index)); // first page
        Assert.Throws<NotSupportedException>(() => ((IList<Row>)t.GetRows()).Clear());
    }

    [Fact]
    public void Display_rows_exclude_group_and_calc_rows()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.GroupBy = new[] { "col" };
            o.Columns[1].BottomCalc = "count";
        });
        Assert.All(t.GetRows(RowRange.Display), r => Assert.IsType<Row>(r));
        Assert.Equal(5, t.GetRows(RowRange.Display).Count);
    }

    [Fact]
    public void Column_operations_are_on_the_table()
    {
        var t = TestData.PeopleTable();
        var added = t.AddColumn(new ColumnDefinition("Extra", "extra"), t.GetColumn("name"), before: true);
        Assert.Equal("extra", t.GetColumns()[0].Field);
        t.MoveColumn(added, t.GetColumn("rating")!, after: true);
        Assert.Equal("extra", t.GetColumns().Last().Field);
        t.DeleteColumn(added);
        Assert.Null(t.GetColumn("extra"));
        Assert.Equal(t.GetColumns().Count, t.GetColumns(structured: true).Count); // no groups in this table
    }

    [Fact]
    public void Click_and_edit_events_are_raised_by_the_table()
    {
        var t = TestData.PeopleTable(o =>
        {
            foreach (var c in o.Columns) c.Width = 100;
            o.Columns[0].Editor = "input";
        });
        var v = new GridView(t);
        v.SetViewport(800, 400);
        var c = new GridController(v, new FakeHost());
        var log = new List<string>();
        t.CellClick += (_, e) => log.Add("click " + e.Cell.Value);
        t.HeaderClick += (_, e) => log.Add("header " + e.Column.Field);
        t.Edit.CellEditing += (_, e) => log.Add("editing " + e.Cell.Field);
        t.Edit.CellEditCancelled += (_, e) => log.Add("cancelled " + e.Cell.Field);

        var name = t.GetColumn("name")!;
        var x = v.GetColumnViewX(name) + 10;
        c.PointerDown(x, 5, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerUp(x, 5, PointerButton.Left, KeyModifiers.None);
        var y = v.BodyRect.Y + 5;
        c.PointerDown(x, y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerUp(x, y, PointerButton.Left, KeyModifiers.None);
        c.CancelEditor();

        // The header click sorted by name, so the first row is now "Brendon Philips".
        Assert.Equal(new[] { "header name", "click Brendon Philips", "editing name", "cancelled name" }, log);
    }
}
