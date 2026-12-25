using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

// Behaviour of Tabulator src/js/modules/Persistence/Persistence.js, with localStorage replaced by a string that the
// application stores itself (PersistenceModule.Save / Restore, TableOptions.InitialState).
public class PersistenceTests
{
    private static GridTable WithHeaderFilter(string? initialState = null) => TestData.PeopleTable(o =>
    {
        o.Columns[0].HeaderFilter = "input";
        o.InitialState = initialState;
    });

    [Fact]
    public void Layout_survives_recreating_the_table_from_the_saved_string()
    {
        var first = WithHeaderFilter();
        first.Sort.SetSort("age", SortDirection.Desc);
        first.GetColumn("name")!.SetWidth(222);
        first.GetColumn("col")!.Hide();
        first.MoveColumn(first.GetColumn("rating")!, first.GetColumn("name")!, after: false);
        first.Filter.SetHeaderFilterValue(first.GetColumn("name")!, "o");
        first.Groups.SetGroupBy("gender");
        var saved = first.Persistence.Save();

        var second = WithHeaderFilter(saved);
        Assert.Equal(new[] { ("age", SortDirection.Desc) }, second.Sort.GetSorters().Select(s => (s.Field, s.Dir)));
        new GridView(second).SetViewport(1000, 400); // widths are resolved by the layout pass
        Assert.Equal(222, second.GetColumn("name")!.Width);
        Assert.False(second.GetColumn("col")!.Visible);
        Assert.Equal("rating", second.GetColumns()[0].Field);
        Assert.Equal("o", second.GetColumn("name")!.HeaderFilterValue);
        Assert.Equal(new[] { "gender" }, second.Options.GroupBy);
        Assert.True(second.Groups.IsEnabled);
    }

    [Fact]
    public void New_columns_are_kept_and_removed_ones_ignored()
    {
        const string saved = """{"version":1,"columns":[{"field":"gone","width":10},{"field":"age","width":77},{"field":"name","visible":false}]}""";
        var t = TestData.PeopleTable(o => o.InitialState = saved);
        Assert.Equal(new[] { "age", "name", "col", "dob", "rating" }, t.GetColumns().Select(c => c.Field));
        new GridView(t).SetViewport(1000, 400);
        Assert.Equal(77, t.GetColumn("age")!.Width);
        Assert.False(t.GetColumn("name")!.Visible);
    }

    [Fact]
    public void Save_writes_only_the_requested_parts()
    {
        var t = TestData.PeopleTable(o => o.Pagination = true);
        t.Sort.SetSort("age", SortDirection.Asc);
        var saved = t.Persistence.Save(PersistenceParts.Sort);
        Assert.Equal("""{"version":1,"sort":[{"field":"age","dir":"asc"}]}""", saved);

        var other = TestData.PeopleTable(o =>
        {
            o.Pagination = true;
            o.PaginationSize = 2;
        });
        other.Persistence.Restore(saved);
        Assert.Equal("age", other.Sort.GetSorters().Single().Field);
        Assert.Equal(2, other.Pages.Size); // page was not in the string
    }

    [Fact]
    public void Restore_applies_only_the_requested_parts_to_a_live_table()
    {
        var t = TestData.PeopleTable();
        var original = t.Persistence.Save();
        t.Sort.SetSort("name", SortDirection.Desc);
        t.Filter.SetFilter("age", ">", 20);
        t.GetColumn("age")!.Hide();

        t.Persistence.Restore(original, PersistenceParts.Columns | PersistenceParts.Filter);
        Assert.Equal("name", t.Sort.GetSorters().Single().Field); // sort not restored
        Assert.Empty(t.Filter.GetFilters());
        Assert.True(t.GetColumn("age")!.Visible);
    }

    [Fact]
    public void Filter_values_round_trip_as_json_values()
    {
        var t = TestData.PeopleTable();
        t.Filter.SetFilter(new[]
        {
            new FilterSpec("age", ">", 20),
            new FilterSpec("name", "like", "o \"quoted\" \\ ü"),
            new FilterSpec("rating", "=", 4.5),
            new FilterSpec("col", "!=", null),
        });
        var saved = t.Persistence.Save(PersistenceParts.Filter);

        var u = TestData.PeopleTable();
        u.Persistence.Restore(saved);
        Assert.Equal(new object?[] { 20, "o \"quoted\" \\ ü", 4.5, null }, u.Filter.GetFilters().Select(f => f.Value));
        Assert.Equal(new[] { ">", "like", "=", "!=" }, u.Filter.GetFilters().Select(f => f.Type));
    }

    [Fact]
    public void Function_filters_and_group_functions_are_not_saved()
    {
        var t = TestData.PeopleTable();
        t.Filter.SetFilter((_, _) => true);
        t.Groups.SetGroupBy(d => "x");
        Assert.Equal("""{"version":1,"filter":[]}""", t.Persistence.Save(PersistenceParts.Filter | PersistenceParts.Group));
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    [InlineData("""{"sort":[{"field":"age",}]}""")]
    public void Invalid_strings_throw_FormatException(string text)
    {
        var t = TestData.PeopleTable();
        Assert.Throws<FormatException>(() => t.Persistence.Restore(text));
    }

    [Fact]
    public void Unknown_properties_are_ignored()
    {
        var t = TestData.PeopleTable(o => o.InitialState = """{"version":2,"future":{"x":[1,true,null]},"sort":[{"field":"age","dir":"desc","extra":1}]}""");
        Assert.Equal(SortDirection.Desc, t.Sort.GetSorters().Single().Dir);
    }

    [Fact]
    public void Column_defined_hidden_and_shown_later_is_saved_and_restored_visible()
    {
        // #44. Upstream parseColumns saves the current column.visible, not the definition's visible option.
        var first = TestData.PeopleTable(o => o.Columns[2].Visible = false);
        first.GetColumn("col")!.Show();
        var saved = first.Persistence.Save(PersistenceParts.Columns);

        var second = TestData.PeopleTable(o =>
        {
            o.Columns[2].Visible = false;
            o.InitialState = saved;
        });
        Assert.True(second.GetColumn("col")!.Visible);

        var live = TestData.PeopleTable(o => o.Columns[2].Visible = false);
        live.Persistence.Restore(saved);
        Assert.True(live.GetColumn("col")!.Visible);
    }

    [Fact]
    public void Column_hidden_at_runtime_is_saved_hidden()
    {
        var t = TestData.PeopleTable();
        t.GetColumn("age")!.Hide();
        Assert.Contains("\"visible\":false", t.Persistence.Save(PersistenceParts.Columns));
    }

    [Fact]
    public void Width_is_not_saved_before_the_first_layout_so_restore_keeps_the_definition_width()
    {
        // #45. Before the first layout every width is 0. Upstream saves getWidth() after the table is built; a 0 here
        // means "not known yet", so it is omitted and restoring keeps the definition width (not the minimum width).
        var first = TestData.PeopleTable(o => o.Columns[0].Width = 180);
        var saved = first.Persistence.Save(PersistenceParts.Columns);
        Assert.DoesNotContain("\"width\"", saved);

        var second = TestData.PeopleTable(o =>
        {
            o.Columns[0].Width = 180;
            o.InitialState = saved;
        });
        new GridView(second).SetViewport(1000, 400);
        Assert.Equal(180, second.GetColumn("name")!.Width);
        Assert.True(second.GetColumn("age")!.Width > second.GetColumn("age")!.MinWidth);
    }

    [Fact]
    public void Never_shown_column_saves_no_width_and_gets_a_real_width_when_shown_after_restore()
    {
        // #45. A column hidden since creation was never laid out (width 0); its width is omitted, not saved as 0.
        var first = TestData.PeopleTable(o => o.Columns[2].Visible = false);
        new GridView(first).SetViewport(1000, 400);
        first.GetColumn("name")!.SetWidth(150);
        var saved = first.Persistence.Save(PersistenceParts.Columns);
        Assert.Contains("\"width\":150", saved);
        Assert.DoesNotContain("\"width\":0", saved);

        var second = TestData.PeopleTable(o =>
        {
            o.Columns[2].Visible = false;
            o.InitialState = saved;
        });
        var view = new GridView(second);
        view.SetViewport(1000, 400);
        Assert.Equal(150, second.GetColumn("name")!.Width);
        second.GetColumn("col")!.Show();
        view.Update();
        Assert.True(second.GetColumn("col")!.Width > second.GetColumn("col")!.MinWidth);
    }

    [Fact]
    public void Column_hidden_after_layout_keeps_its_width_in_the_saved_state()
    {
        // Upstream saves getWidth() for hidden columns too; a known width is kept so showing it again restores the size.
        var first = TestData.PeopleTable();
        new GridView(first).SetViewport(1000, 400);
        first.GetColumn("age")!.SetWidth(90);
        first.GetColumn("age")!.Hide();
        var saved = first.Persistence.Save(PersistenceParts.Columns);

        var second = TestData.PeopleTable(o => o.InitialState = saved);
        Assert.False(second.GetColumn("age")!.Visible);
        second.GetColumn("age")!.Show();
        new GridView(second).SetViewport(1000, 400);
        Assert.Equal(90, second.GetColumn("age")!.Width);
    }
}
