using Gridulator.Data;
using Gridulator.Modules;

namespace Gridulator.Core.Tests;

public class SortTests
{
    [Fact]
    public void Number_sorter_orders_numerically()
    {
        var t = TestData.PeopleTable();
        t.Sort.SetSort("age", SortDirection.Asc);
        Assert.Equal(new object?[] { 2, 1, 5, 3, 4 }, t.Ids());
        Assert.Equal(SortDirection.Asc, t.GetColumn("age")!.SortDirection);
        t.Sort.SetSort("age", SortDirection.Desc);
        Assert.Equal(new object?[] { 4, 3, 5, 1, 2 }, t.Ids());
    }

    [Fact]
    public void String_sorter_is_case_insensitive()
    {
        var t = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("N", "n") { Sorter = "string" } },
            Data = new[] { TestData.Row(("id", 1), ("n", "b")), TestData.Row(("id", 2), ("n", "A")), TestData.Row(("id", 3), ("n", "c")) },
        });
        t.Sort.SetSort("n", SortDirection.Asc);
        Assert.Equal(new object?[] { 2, 1, 3 }, t.Ids());
    }

    [Fact]
    public void Date_sorter_uses_format()
    {
        var t = TestData.PeopleTable();
        t.Sort.SetSort("dob", SortDirection.Asc);
        Assert.Equal(new object?[] { 4, 1, 2, 3, 5 }, t.Ids()); // stable for the two equal dates
    }

    [Fact]
    public void Last_sorter_is_primary_as_upstream()
    {
        var t = TestData.PeopleTable();
        t.Sort.SetSort(new[] { new SortSpec("age", SortDirection.Asc), new SortSpec("rating", SortDirection.Desc) });
        // rating desc first (5,4,4,3,1), ties (rating 4: ids 2 age 1, 3 age 42) broken by age asc.
        Assert.Equal(new object?[] { 1, 2, 3, 5, 4 }, t.Ids());
    }

    [Fact]
    public void SortOrderReverse_flips_priority()
    {
        var t = TestData.PeopleTable(o => o.SortOrderReverse = true);
        t.Sort.SetSort(new[] { new SortSpec("rating", SortDirection.Desc), new SortSpec("age", SortDirection.Asc) });
        Assert.Equal(new object?[] { 1, 2, 3, 5, 4 }, t.Ids());
    }

    [Fact]
    public void Guessed_sorter_detects_numbers_and_alphanum()
    {
        var t = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("V", "v") },
            Data = new[] { TestData.Row(("id", 1), ("v", "a10")), TestData.Row(("id", 2), ("v", "a2")), TestData.Row(("id", 3), ("v", "a1")) },
        });
        Assert.Equal("alphanum", SortModule.GuessSorter(t.GetColumn("v")!, t.GetRow(1)));
        t.Sort.SetSort("v", SortDirection.Asc);
        Assert.Equal(new object?[] { 3, 2, 1 }, t.Ids());
        Assert.Equal("number", SortModule.GuessSorter(TestData.PeopleTable().GetColumn("rating")!, TestData.PeopleTable().GetRow(1)));
    }

    [Fact]
    public void Header_click_cycles_and_tristate_clears()
    {
        var t = TestData.PeopleTable();
        var age = t.GetColumn("age")!;
        t.Sort.HeaderClick(age, multi: false);
        Assert.Equal(SortDirection.Asc, age.SortDirection);
        t.Sort.HeaderClick(age, multi: false);
        Assert.Equal(SortDirection.Desc, age.SortDirection);
        t.Sort.HeaderClick(age, multi: false);
        Assert.Equal(SortDirection.Asc, age.SortDirection);

        var t2 = TestData.PeopleTable(o => o.Columns[1].HeaderSortTristate = true);
        var age2 = t2.GetColumn("age")!;
        t2.Sort.HeaderClick(age2, false);
        t2.Sort.HeaderClick(age2, false);
        t2.Sort.HeaderClick(age2, false);
        Assert.Equal(SortDirection.None, age2.SortDirection);
        Assert.Equal(new object?[] { 1, 2, 3, 4, 5 }, t2.Ids());
    }

    [Fact]
    public void Multi_header_click_appends_sorter()
    {
        var t = TestData.PeopleTable();
        t.Sort.HeaderClick(t.GetColumn("rating")!, false);
        t.Sort.HeaderClick(t.GetColumn("age")!, multi: true);
        Assert.Equal(new[] { "rating", "age" }, t.Sort.GetSorters().Select(s => s.Field));
    }

    [Fact]
    public void Empty_values_align_bottom()
    {
        var p = new ParamBag { ["alignEmptyValues"] = "bottom" };
        var t = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("V", "v") { Sorter = "number", SorterParams = p } },
            Data = new[] { TestData.Row(("id", 1), ("v", null)), TestData.Row(("id", 2), ("v", 5)), TestData.Row(("id", 3), ("v", 1)) },
        });
        t.Sort.SetSort("v", SortDirection.Asc);
        Assert.Equal(new object?[] { 3, 2, 1 }, t.Ids());
        t.Sort.SetSort("v", SortDirection.Desc);
        Assert.Equal(new object?[] { 2, 3, 1 }, t.Ids());
    }

    [Fact]
    public void InitialSort_applies_on_load_and_raises_event()
    {
        var t = TestData.PeopleTable(o => o.InitialSort = new List<SortSpec> { new("age", SortDirection.Desc) });
        Assert.Equal(4, t.Ids()[0]);
        DataSortedEventArgs? e = null;
        t.DataSorted += (_, a) => e = a;
        t.Sort.ClearSort();
        Assert.NotNull(e);
        Assert.Empty(e!.Sorters);
        Assert.Equal(new object?[] { 1, 2, 3, 4, 5 }, t.Ids());
    }

    [Fact]
    public void Custom_sorter_function_is_used()
    {
        var t = TestData.PeopleTable(o => o.Columns[0].SorterFunction = (a, b, ar, br, c, d, p) =>
            JsValue.ToDisplayString(a).Length - JsValue.ToDisplayString(b).Length);
        t.Sort.SetSort("name", SortDirection.Asc);
        Assert.Equal(1, t.Ids()[0]); // "Oli Bob" (7 chars) is the shortest name
    }
}
