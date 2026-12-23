namespace Gridulator.Core.Tests;

// Behaviour of Tabulator src/js/modules/Persistence/Persistence.js (storage replaced by reader/writer delegates).
public class PersistenceTests
{
    private sealed class Store
    {
        public Dictionary<string, PersistedState> Saved { get; } = new();

        public int Writes { get; private set; }

        public void Configure(TableOptions o, PersistenceOptions? config = null)
        {
            o.Persistence = config ?? PersistenceOptions.All;
            o.PersistenceId = "people";
            o.PersistenceReader = id => Saved.TryGetValue(id, out var s) ? s : null;
            o.PersistenceWriter = (id, s) =>
            {
                Writes++;
                Saved[id] = s;
            };
        }
    }

    [Fact]
    public void Layout_survives_recreating_the_table()
    {
        var store = new Store();
        var first = TestData.PeopleTable(o =>
        {
            store.Configure(o);
            o.Columns[0].HeaderFilter = "input";
        });
        first.Sort.SetSort("age", SortDirection.Desc);
        first.GetColumn("name")!.SetWidth(222);
        first.GetColumn("col")!.Hide();
        first.Columns.MoveColumn(first.GetColumn("rating")!, first.GetColumn("name")!, after: false);
        first.Filter.SetHeaderFilterValue(first.GetColumn("name")!, "o");
        first.Groups.SetGroupBy("gender");
        Assert.True(store.Writes > 0);

        var second = TestData.PeopleTable(o =>
        {
            store.Configure(o);
            o.Columns[0].HeaderFilter = "input";
        });
        Assert.Equal(new[] { new SortSpec("age", SortDirection.Desc) }.Select(s => (s.Field, s.Dir)), second.Sort.GetSorters().Select(s => (s.Field, s.Dir)));
        new Gridulator.Rendering.GridView(second).SetViewport(1000, 400); // widths are resolved by the layout pass
        Assert.Equal(222, second.GetColumn("name")!.Width);
        Assert.False(second.GetColumn("col")!.Visible);
        Assert.Equal("rating", second.Columns.Leaves[0].Field);
        Assert.Equal("o", second.GetColumn("name")!.HeaderFilterValue);
        Assert.Equal(new[] { "gender" }, second.Options.GroupBy);
        Assert.True(second.Groups.IsEnabled);
    }

    [Fact]
    public void New_columns_are_kept_and_removed_ones_ignored()
    {
        var store = new Store();
        store.Saved["people"] = new PersistedState
        {
            Columns = new List<PersistedColumn>
            {
                new() { Field = "gone", Width = 10 },
                new() { Field = "age", Width = 77 },
                new() { Field = "name", Visible = false },
            },
        };
        var t = TestData.PeopleTable(o => store.Configure(o));
        Assert.Equal(new[] { "age", "name", "col", "dob", "rating" }, t.Columns.Leaves.Select(c => c.Field));
        new Gridulator.Rendering.GridView(t).SetViewport(1000, 400);
        Assert.Equal(77, t.GetColumn("age")!.Width);
        Assert.False(t.GetColumn("name")!.Visible);
    }

    [Fact]
    public void Only_enabled_parts_are_saved_and_restored()
    {
        var store = new Store();
        store.Saved["people"] = new PersistedState
        {
            Sort = new List<PersistedSort> { new() { Field = "name", Dir = SortDirection.Asc } },
            PageSize = 2,
        };
        var t = TestData.PeopleTable(o =>
        {
            store.Configure(o, new PersistenceOptions { Sort = true, Page = false, Columns = false, Filter = false, HeaderFilter = false, Group = false });
            o.Pagination = true;
        });
        Assert.Single(t.Sort.GetSorters());
        Assert.Equal(10, t.Pages.Size); // page not restored
        t.Sort.SetSort("age", SortDirection.Asc);
        var saved = store.Saved["people"];
        Assert.Equal("age", saved.Sort!.Single().Field);
        Assert.Null(saved.PageSize);
        Assert.Null(saved.Columns);
    }

    [Fact]
    public void Persistence_off_never_writes()
    {
        var writes = 0;
        var t = TestData.PeopleTable(o => o.PersistenceWriter = (_, _) => writes++);
        t.Sort.SetSort("age", SortDirection.Asc);
        t.GetColumn("age")!.SetWidth(99);
        Assert.Equal(0, writes);
    }

    [Fact]
    public void ApplyState_restores_a_live_table()
    {
        var t = TestData.PeopleTable();
        var state = t.Persistence.GetState();
        t.Sort.SetSort("name", SortDirection.Desc);
        t.Filter.SetFilter("age", ">", 20);
        t.GetColumn("age")!.Hide();
        state.Sort!.Add(new PersistedSort { Field = "age", Dir = SortDirection.Asc });
        t.Persistence.ApplyState(state);
        Assert.Equal("age", t.Sort.GetSorters().Single().Field);
        Assert.Empty(t.Filter.GetFilters());
        Assert.True(t.GetColumn("age")!.Visible);
        Assert.Equal(new object?[] { 2, 1, 5, 3, 4 }, t.ActiveIds());
    }
}
