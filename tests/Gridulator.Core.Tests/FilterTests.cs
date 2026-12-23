using Gridulator.Data;

namespace Gridulator.Core.Tests;

public class FilterTests
{
    [Theory]
    [InlineData("=", 12, new[] { 1 })]
    [InlineData("!=", 12, new[] { 2, 3, 4, 5 })]
    [InlineData("<", 16, new[] { 1, 2 })]
    [InlineData("<=", 16, new[] { 1, 2, 5 })]
    [InlineData(">", 16, new[] { 3, 4 })]
    [InlineData(">=", 16, new[] { 3, 4, 5 })]
    public void Comparison_filters(string type, int value, int[] expected)
    {
        var t = TestData.PeopleTable();
        t.Filter.SetFilter("age", type, value);
        Assert.Equal(expected.Cast<object?>(), t.Ids());
    }

    [Fact]
    public void String_filters()
    {
        var t = TestData.PeopleTable();
        t.Filter.SetFilter("name", "like", "MAR");
        Assert.Equal(new object?[] { 2, 5 }, t.Ids());
        t.Filter.SetFilter("name", "starts", "b");
        Assert.Equal(new object?[] { 4 }, t.Ids());
        t.Filter.SetFilter("name", "ends", "SKI");
        Assert.Equal(new object?[] { 3 }, t.Ids());
        t.Filter.SetFilter("name", "keywords", "bob mary");
        Assert.Equal(new object?[] { 1, 2 }, t.Ids());
        t.Filter.SetFilter("name", "keywords", "mar may", new ParamBag { ["matchAll"] = true });
        Assert.Equal(new object?[] { 2 }, t.Ids());
        t.Filter.SetFilter("col", "in", new[] { "red", "green" });
        Assert.Equal(new object?[] { 1, 3 }, t.Ids());
        t.Filter.SetFilter("name", "regex", "^M");
        Assert.Equal(new object?[] { 2, 5 }, t.Ids());
    }

    [Fact]
    public void Filters_are_anded_and_or_groups_work()
    {
        var t = TestData.PeopleTable();
        t.Filter.SetFilter(new[]
        {
            new FilterSpec("age", ">", 10),
            FilterSpec.Or(new FilterSpec("col", "=", "red"), new FilterSpec("col", "=", "orange")),
        });
        Assert.Equal(new object?[] { 1, 4 }, t.Ids());
        t.Filter.RemoveFilter("age", ">", 10);
        Assert.Equal(new object?[] { 1, 4 }, t.Ids());
        t.Filter.ClearFilter();
        Assert.Equal(5, t.Ids().Count);
    }

    [Fact]
    public void Function_filter()
    {
        var t = TestData.PeopleTable();
        t.Filter.SetFilter((data, p) => ((IDictionary<string, object?>)data)["rating"] is 4);
        Assert.Equal(new object?[] { 2, 3 }, t.Ids());
    }

    [Fact]
    public void Header_filters_use_like_for_input_and_equals_otherwise()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.Columns[0].HeaderFilter = "input";
            o.Columns[4].HeaderFilter = "number";
        });
        t.Filter.SetHeaderFilterValue(t.GetColumn("name")!, "ar");
        Assert.Equal(new object?[] { 2, 5 }, t.Ids());
        t.Filter.SetHeaderFilterValue(t.GetColumn("rating")!, "4");
        Assert.Equal(new object?[] { 2 }, t.Ids());
        Assert.Equal(2, t.Filter.GetHeaderFilters().Count);
        t.Filter.SetHeaderFilterValue(t.GetColumn("name")!, string.Empty); // empty removes the filter
        Assert.Equal(new object?[] { 2, 3 }, t.Ids());
        t.Filter.ClearHeaderFilter();
        Assert.Equal(5, t.Ids().Count);
    }

    [Fact]
    public void Smart_and_smarter_filters()
    {
        var t = TestData.PeopleTable();
        t.Filter.SetFilter("age", "smart", ">=16");
        Assert.Equal(new object?[] { 3, 4, 5 }, t.Ids());
        t.Filter.SetFilter("name", "smart", "ma ke");
        Assert.Equal(new object?[] { 5 }, t.Ids());
        t.Filter.SetFilter("age", "smarter", ">10 AND <50");
        Assert.Equal(new object?[] { 1, 3, 5 }, t.Ids());
        t.Filter.SetFilter("col", "smarter", "red OR blue");
        Assert.Equal(new object?[] { 1, 2 }, t.Ids());
    }

    [Fact]
    public void SearchRows_does_not_change_display()
    {
        var t = TestData.PeopleTable();
        Assert.Equal(2, t.Filter.SearchRows("age", "<", 13).Count);
        Assert.Equal(5, t.Ids().Count);
    }

    [Fact]
    public void Unknown_filter_type_throws() =>
        Assert.Throws<ArgumentException>(() => TestData.PeopleTable().Filter.SetFilter("age", "nope", 1));
}
