using Gridulator.Data;

namespace Gridulator.Core.Tests;

public class JsValueTests
{
    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("a", true)]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(false, false)]
    public void Truthiness_matches_javascript(object? value, bool expected) => Assert.Equal(expected, JsValue.IsTruthy(value));

    [Fact]
    public void LooseEquals_coerces_numbers_and_strings()
    {
        Assert.True(JsValue.LooseEquals(1, "1"));
        Assert.True(JsValue.LooseEquals(1.0, 1));
        Assert.False(JsValue.LooseEquals("a", "b"));
        Assert.True(JsValue.LooseEquals(null, null));
        Assert.False(JsValue.LooseEquals(null, 0)); // null == 0 is false in JS
    }

    [Fact]
    public void Relational_compares_strings_ordinally_and_numbers_numerically()
    {
        Assert.True(JsValue.LessThan("10", "9"));   // both strings: lexical
        Assert.False(JsValue.LessThan(10, "9"));    // mixed: numeric
        Assert.False(JsValue.LessThan("abc", 5));   // NaN comparisons are false
        Assert.False(JsValue.GreaterThanOrEqual("abc", 5));
    }

    [Theory]
    [InlineData("12px", 12d)]
    [InlineData("  3.5e2xyz", 350d)]
    [InlineData("-1.", -1d)]
    public void ParseFloat_reads_numeric_prefix(string input, double expected) => Assert.Equal(expected, JsValue.ParseFloat(input));

    [Fact]
    public void ParseFloat_returns_NaN_without_digits() => Assert.True(double.IsNaN(JsValue.ParseFloat("abc")));

    [Fact]
    public void ToFixed_rounds_half_away_from_zero() => Assert.Equal("1.3", JsValue.ToFixed(1.25, 1));
}

public class FieldAccessorTests
{
    [Fact]
    public void Reads_and_writes_dictionary_poco_and_nested_fields()
    {
        var dict = new Dictionary<string, object?> { ["a"] = new Dictionary<string, object?> { ["b"] = 5 } };
        var nested = new FieldAccessor("a.b");
        Assert.Equal(5, nested.GetValue(dict));
        nested.SetValue(dict, 6);
        Assert.Equal(6, nested.GetValue(dict));

        var created = new Dictionary<string, object?>();
        new FieldAccessor("x.y").SetValue(created, 1);
        Assert.Equal(1, new FieldAccessor("x.y").GetValue(created));

        var p = new Person { Name = "A", Age = 3 };
        Assert.Equal("A", new FieldAccessor("Name").GetValue(p));
        new FieldAccessor("Age").SetValue(p, "42"); // text converted to the property type
        Assert.Equal(42, p.Age);
        Assert.False(new FieldAccessor("Missing").HasValue(p));
    }

    [Fact]
    public void Poco_fields_are_case_insensitive_fallback()
    {
        var p = new Person { Name = "Z" };
        Assert.Equal("Z", new FieldAccessor("name").GetValue(p));
    }
}

public class TableCoreTests
{
    [Fact]
    public void Loads_rows_and_columns()
    {
        var t = TestData.PeopleTable();
        Assert.Equal(5, t.GetDataCount());
        Assert.Equal(5, t.Columns.VisibleLeaves.Count);
        Assert.Equal(new object?[] { 1, 2, 3, 4, 5 }, t.Ids());
        Assert.Equal(1, t.GetRow(1)!.Position);
        Assert.Equal(t.GetRow(3), t.GetRow("3")); // index lookup uses loose equality
    }

    [Fact]
    public void AutoColumns_are_generated_from_poco()
    {
        var t = new GridTable(new TableOptions { AutoColumns = true, Data = new[] { new Person { Id = 1, Name = "a" } } });
        Assert.Contains(t.Columns.Leaves, c => c.Field == "Name");
        var age = t.GetColumn("Age")!;
        Assert.Equal("number", age.Definition.Sorter);
        Assert.Equal("tickCross", t.GetColumn("Active")!.Definition.Formatter);
    }

    [Fact]
    public void AddRow_respects_position_and_raises_events()
    {
        var t = TestData.PeopleTable();
        Row? added = null;
        t.RowAdded += (_, e) => added = e.Row;
        var r = t.AddRow(TestData.Row(("id", 9), ("name", "New")), top: true);
        Assert.Same(r, added);
        Assert.Equal(9, t.Ids()[0]);
        t.AddRow(TestData.Row(("id", 10)), top: false, relativeTo: t.GetRow(2));
        Assert.Equal(new object?[] { 9, 1, 2, 10, 3, 4, 5 }, t.Ids());
    }

    [Fact]
    public void AddData_top_keeps_given_order()
    {
        var t = TestData.PeopleTable();
        t.AddData(new[] { TestData.Row(("id", 7)), TestData.Row(("id", 8)) }, top: true);
        Assert.Equal(new object?[] { 7, 8, 1, 2, 3, 4, 5 }, t.Ids());
    }

    [Fact]
    public void UpdateRow_and_DeleteRow()
    {
        var t = TestData.PeopleTable();
        var row = t.GetRow(2)!;
        t.UpdateRow(row, new Dictionary<string, object?> { ["name"] = "Changed" });
        Assert.Equal("Changed", row.GetValue("name"));
        t.DeleteRow(row);
        Assert.True(row.IsDeleted);
        Assert.Equal(4, t.GetDataCount());
        Assert.Null(t.GetRow(2));
    }

    [Fact]
    public void UpdateData_matches_by_index()
    {
        var t = TestData.PeopleTable();
        var updated = t.UpdateData(new[] { new Dictionary<string, object?> { ["id"] = 4, ["age"] = 1 } });
        Assert.Single(updated);
        Assert.Equal(1, t.GetRow(4)!.GetValue("age"));
    }

    [Fact]
    public void Column_groups_build_leaves_and_header_depth()
    {
        var t = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition>
            {
                new("Name", "name"),
                new("Info") { Columns = new List<ColumnDefinition> { new("Age", "age"), new("Color", "col") } },
            },
            Data = TestData.People(),
        });
        Assert.Equal(new[] { "name", "age", "col" }, t.Columns.Leaves.Select(c => c.Field));
        Assert.Equal(2, t.Columns.HeaderDepth);
        Assert.True(t.Columns.Roots[1].IsGroup);
    }

    [Fact]
    public void Frozen_columns_are_ordered_left_and_right()
    {
        var t = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition>
            {
                new("A", "a") { Frozen = true },
                new("B", "b"),
                new("C", "c"),
                new("D", "d") { Frozen = true },
            },
        });
        Assert.Equal(FrozenSide.Left, t.GetColumn("a")!.Frozen);
        Assert.Equal(FrozenSide.None, t.GetColumn("b")!.Frozen);
        Assert.Equal(FrozenSide.Right, t.GetColumn("d")!.Frozen);
    }

    [Fact]
    public void Column_visibility_move_and_width()
    {
        var t = TestData.PeopleTable();
        var age = t.GetColumn("age")!;
        age.Hide();
        Assert.DoesNotContain(age, t.Columns.VisibleLeaves);
        age.Show();
        t.Columns.MoveColumn(age, t.GetColumn("name")!, after: false);
        Assert.Equal("age", t.Columns.VisibleLeaves[0].Field);
        age.SetWidth(10);
        Assert.Equal(40, age.Width); // clamped to minWidth
        Assert.True(age.WidthFixed);
    }

    [Fact]
    public void Pipeline_runs_filter_before_sort_and_respects_block_redraw()
    {
        var t = TestData.PeopleTable();
        var refreshes = 0;
        t.RowManager.DataRefreshed += (_, _) => refreshes++;
        t.BlockRedraw();
        t.Filter.SetFilter("age", ">", 10);
        t.Sort.SetSort("age", SortDirection.Desc);
        Assert.Equal(0, refreshes);
        t.RestoreRedraw();
        Assert.Equal(1, refreshes);
        Assert.Equal(new object?[] { 4, 3, 5, 1 }, t.Ids());
    }
}
