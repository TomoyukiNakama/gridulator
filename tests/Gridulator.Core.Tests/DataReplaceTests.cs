using System.Collections.ObjectModel;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

/// <summary>
/// <c>replaceData</c> and <c>updateOrAddData</c> (upstream Tabulator.js), and the scroll/page reset of <c>setData</c>
/// they are compared with (upstream RowManager.setData: resetScroll unless renderInPosition; Page.restOnRenderBefore).
/// </summary>
public class DataReplaceTests
{
    private static List<Dictionary<string, object?>> Numbered(int count, string prefix = "Name ") =>
        Enumerable.Range(1, count).Select(i => TestData.Row(("id", i), ("name", prefix + i), ("age", i))).ToList();

    private static (GridTable Table, GridView View) Big(Action<TableOptions>? configure = null)
    {
        var o = new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("Name", "name") { Width = 300 }, new("Age", "age") { Width = 300 } },
            Data = Numbered(200),
        };
        configure?.Invoke(o);
        var t = new GridTable(o);
        var v = new GridView(t);
        v.SetViewport(400, 300);
        return (t, v);
    }

    private static string?[] Names(GridTable t, RowRange range = RowRange.All) =>
        t.GetRows(range).Select(r => (string?)r.GetValue("name")).ToArray();

    // ---- replaceData vs setData: position ----

    [Fact]
    public void SetData_scrolls_back_to_the_top_left_as_upstream_resetScroll()
    {
        var (t, v) = Big();
        v.SetScroll(100, 500);
        var scrolled = 0;
        v.ScrollChanged += (_, _) => scrolled++;

        t.SetData(Numbered(200, "New "));

        Assert.Equal(0, v.ScrollX);
        Assert.Equal(0, v.ScrollY);
        Assert.True(scrolled > 0);
    }

    [Fact]
    public void ClearData_scrolls_back_to_the_top_as_upstream_clearData_calls_setData()
    {
        var (t, v) = Big();
        v.SetScroll(0, 500);
        t.ClearData();
        Assert.Equal(0, v.ScrollY);
    }

    [Fact]
    public void ReplaceData_keeps_the_scroll_position_as_upstream_renders_in_position()
    {
        var (t, v) = Big();
        v.SetScroll(100, 500);

        t.ReplaceData(Numbered(200, "New "));

        Assert.Equal(100, v.ScrollX);
        Assert.Equal(500, v.ScrollY);
        Assert.Equal("New 1", t.GetRows()[0].GetValue("name"));
    }

    [Fact]
    public void ReplaceData_with_fewer_rows_clamps_the_scroll_position()
    {
        var (t, v) = Big();
        v.SetScroll(0, v.MaxScrollY);
        t.ReplaceData(Numbered(20));
        Assert.Equal(v.MaxScrollY, v.ScrollY);
    }

    [Fact]
    public void SetData_returns_to_page_1_as_upstream_Page_reset()
    {
        var t = TestData.PeopleTable(o => { o.Pagination = true; o.PaginationSize = 2; });
        t.Pages.SetPage(3);
        t.SetData(TestData.People());
        Assert.Equal(1, t.Pages.Page);
    }

    [Fact]
    public void Initial_data_keeps_PaginationInitialPage()
    {
        // Upstream Page.reset does nothing until the initial load is complete.
        var t = TestData.PeopleTable(o => { o.Pagination = true; o.PaginationSize = 2; o.PaginationInitialPage = 2; });
        Assert.Equal(2, t.Pages.Page);
    }

    [Fact]
    public void ReplaceData_keeps_the_current_page()
    {
        var t = TestData.PeopleTable(o => { o.Pagination = true; o.PaginationSize = 2; });
        t.Pages.SetPage(3);
        t.ReplaceData(TestData.People());
        Assert.Equal(3, t.Pages.Page);
        Assert.Equal(new[] { "Margret Marmajuke" }, Names(t, RowRange.Display));
    }

    [Fact]
    public void ReplaceData_moves_to_the_last_page_when_the_current_page_no_longer_exists()
    {
        var t = TestData.PeopleTable(o => { o.Pagination = true; o.PaginationSize = 2; });
        t.Pages.SetPage(3);
        t.ReplaceData(TestData.People().Take(3).ToList());
        Assert.Equal(2, t.Pages.Page);
    }

    // ---- replaceData: same as setData otherwise ----

    [Fact]
    public void ReplaceData_applies_the_current_sort_and_filter()
    {
        var t = TestData.PeopleTable();
        t.Sort.SetSort("age", SortDirection.Desc);
        t.Filter.SetFilter("age", ">", 10);

        t.ReplaceData(new[]
        {
            TestData.Row(("id", 1), ("name", "a"), ("age", 5)),
            TestData.Row(("id", 2), ("name", "b"), ("age", 20)),
            TestData.Row(("id", 3), ("name", "c"), ("age", 30)),
        });

        Assert.Equal(new[] { "c", "b" }, Names(t, RowRange.Active));
    }

    [Fact]
    public void ReplaceData_raises_the_same_events_as_SetData()
    {
        var t = TestData.PeopleTable();
        var events = new List<string>();
        t.DataLoaded += (_, _) => events.Add("loaded");
        t.DataChanged += (_, _) => events.Add("changed");
        t.ReplaceData(TestData.People());
        Assert.Equal(new[] { "loaded", "changed" }, events);
    }

    [Fact]
    public void ReplaceData_recreates_every_row_and_clears_selection_and_history()
    {
        // Upstream replaceData goes through RowManager.setData -> _wipeElements (rows-wipe), like setData.
        var t = TestData.PeopleTable(o => { o.SelectableRows = true; o.History = true; });
        var old = t.GetRow(1)!;
        old.Select();
        t.UpdateRow(old, new Dictionary<string, object?> { ["name"] = "x" });

        t.ReplaceData(TestData.People());

        Assert.True(old.IsDeleted);
        Assert.NotSame(old, t.GetRow(1));
        Assert.Empty(t.Selection.SelectedRows);
        Assert.False(t.History.CanUndo);
    }

    [Fact]
    public void ReplaceData_null_clears_the_table()
    {
        var t = TestData.PeopleTable();
        t.ReplaceData(null);
        Assert.Equal(0, t.GetDataCount());
    }

    [Fact]
    public void ReplaceData_does_not_create_auto_columns_as_upstream_passes_columnsChanged_false()
    {
        var t = new GridTable(new TableOptions { AutoColumns = true });
        t.ReplaceData(new[] { TestData.Row(("id", 1), ("name", "a")) });
        Assert.Empty(t.Columns.Leaves);

        t.SetData(new[] { TestData.Row(("id", 1), ("name", "a")) });
        Assert.Equal(2, t.Columns.Leaves.Count);
    }

    [Fact]
    public void ReplaceData_while_bound_watches_the_new_collection_like_SetData()
    {
        // Upstream ReactiveData.watchData runs on data-processing for setData and replaceData alike: the new array is
        // watched and the previous one is released unchanged.
        var first = new ObservableCollection<Person> { new() { Name = "a" } };
        var second = new ObservableCollection<Person> { new() { Name = "b" } };
        var t = new GridTable(new TableOptions { Data = first, Columns = { new ColumnDefinition("Name", "Name") } });

        t.ReplaceData(second);
        first.Add(new Person { Name = "ignored" });
        second.Add(new Person { Name = "c" });

        Assert.Equal(2, first.Count);
        Assert.Equal(new[] { "b", "c" }, t.GetRows().Select(r => ((Person)r.Data).Name).ToArray());
    }

    // ---- updateOrAddData ----

    [Fact]
    public void UpdateOrAddData_updates_matched_rows_and_adds_the_rest_in_item_order()
    {
        var t = TestData.PeopleTable();
        var rows = t.UpdateOrAddData(new[]
        {
            TestData.Row(("id", 9), ("name", "New")),
            TestData.Row(("id", 2), ("name", "Changed")),
        });

        Assert.Equal(2, rows.Count);
        Assert.Equal("New", rows[0].GetValue("name"));
        Assert.Same(t.GetRow(2), rows[1]);
        Assert.Equal("Changed", t.GetRow(2)!.GetValue("name"));
        Assert.Equal(6, t.GetDataCount());
        Assert.Same(rows[0], t.GetRows()[5]); // default AddRowPos is bottom
    }

    [Fact]
    public void UpdateOrAddData_adds_items_without_the_index_field()
    {
        // Upstream findRow(undefined) finds nothing, so the item is added.
        var t = TestData.PeopleTable();
        var row = Assert.Single(t.UpdateOrAddData(new[] { TestData.Row(("name", "No id")) }));
        Assert.Equal(6, t.GetDataCount());
        Assert.Equal("No id", row.GetValue("name"));
    }

    [Fact]
    public void UpdateOrAddData_adds_each_new_row_on_its_own_so_top_reverses_them_as_upstream()
    {
        // Upstream calls rowManager.addRows(item) per item, unlike addData, which keeps the order at the top.
        var t = TestData.PeopleTable(o => o.AddRowPos = AddRowPosition.Top);
        t.UpdateOrAddData(new[] { TestData.Row(("id", 8), ("name", "A")), TestData.Row(("id", 9), ("name", "B")) });
        Assert.Equal(new[] { "B", "A", "Oli Bob" }, Names(t).Take(3).ToArray());
    }

    [Fact]
    public void UpdateOrAddData_second_item_with_the_same_new_index_updates_the_row_the_first_added()
    {
        var t = TestData.PeopleTable();
        var rows = t.UpdateOrAddData(new[] { TestData.Row(("id", 9), ("name", "A")), TestData.Row(("id", 9), ("name", "B")) });
        Assert.Same(rows[0], rows[1]);
        Assert.Equal(6, t.GetDataCount());
        Assert.Equal("B", t.GetRow(9)!.GetValue("name"));
    }

    [Fact]
    public void UpdateOrAddData_raises_RowUpdated_and_RowAdded()
    {
        var t = TestData.PeopleTable();
        var events = new List<string>();
        t.RowUpdated += (_, e) => events.Add("updated " + e.Row.Index);
        t.RowAdded += (_, e) => events.Add("added " + e.Row.Index);
        t.UpdateOrAddData(new[] { TestData.Row(("id", 1), ("name", "x")), TestData.Row(("id", 7), ("name", "y")) });
        Assert.Equal(new[] { "updated 1", "added 7" }, events);
    }

    [Fact]
    public void UpdateOrAddData_creates_rows_of_the_same_type_as_the_existing_rows()
    {
        var t = new GridTable(new TableOptions
        {
            Index = "Id",
            Data = new List<Person> { new() { Id = 1, Name = "a", Age = 1 } },
            Columns = { new ColumnDefinition("Name", "Name"), new ColumnDefinition("Age", "Age") },
        });
        var rows = t.UpdateOrAddData(new[] { TestData.Row(("Id", 2), ("Name", "b"), ("Age", "20")) });
        var p = Assert.IsType<Person>(rows[0].Data);
        Assert.Equal(2, p.Id);
        Assert.Equal(20, p.Age);
    }

    [Fact]
    public void UpdateOrAddData_throws_for_an_unconvertible_value_in_an_updated_row_like_UpdateRow()
    {
        var t = new GridTable(new TableOptions
        {
            Index = "Id",
            Data = new List<Person> { new() { Id = 1, Name = "a", Age = 1 } },
            Columns = { new ColumnDefinition("Name", "Name"), new ColumnDefinition("Age", "Age") },
        });
        Assert.ThrowsAny<FormatException>(() => t.UpdateOrAddData(new[] { TestData.Row(("Id", 1), ("Age", "abc")) }));
    }

    [Fact]
    public void UpdateOrAddData_does_not_resort_or_refilter_as_upstream_row_update()
    {
        var t = TestData.PeopleTable();
        t.Sort.SetSort("age", SortDirection.Asc);
        t.UpdateOrAddData(new[] { TestData.Row(("id", 2), ("age", 999)) });
        Assert.Equal("Mary May", t.GetRows(RowRange.Active)[0].GetValue("name"));
    }

    [Fact]
    public void UpdateOrAddData_adds_to_a_bound_collection_like_AddRow()
    {
        var people = new ObservableCollection<Person> { new() { Id = 1, Name = "a" } };
        var t = new GridTable(new TableOptions { Index = "Id", Data = people, Columns = { new ColumnDefinition("Name", "Name") } });
        t.UpdateOrAddData(new[] { TestData.Row(("Id", 1), ("Name", "x")), TestData.Row(("Id", 2), ("Name", "b")) });
        Assert.Equal(new[] { "x", "b" }, people.Select(p => p.Name).ToArray());
    }
}
