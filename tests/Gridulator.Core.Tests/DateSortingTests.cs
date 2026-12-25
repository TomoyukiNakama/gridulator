using Gridulator.Data;
using Gridulator.Modules;

namespace Gridulator.Core.Tests;

/// <summary>
/// Sorting and formatting of typed date values. Upstream rows hold plain JS values and never guess a date sorter;
/// guessing "datetime" for DateTime/DateTimeOffset is a Gridulator addition (issues #10, #12, #14).
/// </summary>
public class DateSortingTests
{
    private static GridTable Table(ColumnDefinition col, params object?[] values) => new(new TableOptions
    {
        Columns = new List<ColumnDefinition> { col },
        Data = values.Select((v, i) => TestData.Row(("id", i + 1), ("v", v))).ToArray(),
    });

    [Fact]
    public void DateTime_column_without_sorter_sorts_by_full_date_not_only_year()
    {
        // #10: 2020-12-01 (1), 2020-01-01 (2), 2019-06-01 (3). Comparing only the year gave 3, 1, 2.
        var t = Table(new ColumnDefinition("V", "v"), new DateTime(2020, 12, 1), new DateTime(2020, 1, 1), new DateTime(2019, 6, 1));
        Assert.Equal("datetime", SortModule.GuessSorter(t.GetColumn("v")!, t.GetRow(1)));
        t.Sort.SetSort("v", SortDirection.Asc);
        Assert.Equal(new object?[] { 3, 2, 1 }, t.Ids());
        t.Sort.SetSort("v", SortDirection.Desc);
        Assert.Equal(new object?[] { 1, 2, 3 }, t.Ids());
    }

    [Fact]
    public void DateTimeOffset_column_without_sorter_sorts_by_instant()
    {
        var t = Table(new ColumnDefinition("V", "v"),
            new DateTimeOffset(2020, 12, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2020, 1, 1, 9, 0, 0, TimeSpan.FromHours(9)), // 2020-01-01T00:00Z
            new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.FromHours(-1))); // 2020-01-01T01:00Z
        t.Sort.SetSort("v", SortDirection.Asc);
        Assert.Equal(new object?[] { 2, 3, 1 }, t.Ids());
    }

    [Fact]
    public void Guessed_datetime_sorter_puts_null_dates_first_ascending()
    {
        var t = Table(new ColumnDefinition("V", "v"), new DateTime(2020, 12, 1), null, new DateTime(2020, 1, 1));
        t.Sort.SetSort("v", SortDirection.Asc);
        Assert.Equal(new object?[] { 2, 3, 1 }, t.Ids());
    }

    [Fact]
    public void Number_sorter_compares_DateTime_by_epoch_ms_not_leading_year()
    {
        // Sorter = "number" on a DateTime column used to parse the ISO text, i.e. only the year.
        var t = Table(new ColumnDefinition("V", "v") { Sorter = "number" }, new DateTime(2020, 12, 1), new DateTime(2020, 1, 1), new DateTime(2019, 6, 1));
        t.Sort.SetSort("v", SortDirection.Asc);
        Assert.Equal(new object?[] { 3, 2, 1 }, t.Ids());
    }

    [Fact]
    public void TimeSpan_column_without_sorter_sorts_by_duration()
    {
        // TimeSpan text "1.02:00:00" would parse as 1.02 and "23:00:00" as 23; compare total time instead.
        var t = Table(new ColumnDefinition("V", "v"), TimeSpan.FromHours(26), TimeSpan.FromHours(23), TimeSpan.FromMinutes(5));
        Assert.Equal("number", SortModule.GuessSorter(t.GetColumn("v")!, t.GetRow(1)));
        t.Sort.SetSort("v", SortDirection.Asc);
        Assert.Equal(new object?[] { 3, 2, 1 }, t.Ids());
    }

    private sealed class Event
    {
        public string Name { get; set; } = "";
        public DateTime When { get; set; }
        public DateTimeOffset? At { get; set; }
        public TimeSpan Length { get; set; }
    }

    [Fact]
    public void AutoColumns_give_date_properties_the_datetime_sorter()
    {
        // #12: upstream autoColumns guesses "string" for JS Date objects; typed .NET dates get "datetime".
        var t = new GridTable(new TableOptions
        {
            AutoColumns = true,
            Data = new[]
            {
                new Event { Name = "a", When = new DateTime(2020, 12, 1) },
                new Event { Name = "b", When = new DateTime(2020, 1, 1) },
                new Event { Name = "c", When = new DateTime(2019, 6, 1) },
            },
        });
        Assert.Equal("datetime", t.GetColumn("When")!.Definition.Sorter);
        Assert.Equal("datetime", t.GetColumn("At")!.Definition.Sorter);
        Assert.Equal("number", t.GetColumn("Length")!.Definition.Sorter);
        Assert.Null(t.GetColumn("When")!.Definition.Formatter); // no named formatter: display uses FormatterFunction
        t.Sort.SetSort("When", SortDirection.Asc);
        Assert.Equal(new[] { "c", "b", "a" }, t.GetRows(RowRange.Display).Select(r => ((Event)r.Data).Name));
    }

    [Fact]
    public void AutoColumns_show_dates_without_time_and_date_times_with_seconds()
    {
        // Gridulator decision: AutoColumns DateTime/DateTimeOffset columns show yyyy-MM-dd when the time is 00:00:00,
        // otherwise yyyy-MM-dd HH:mm:ss (per value), instead of the ISO 8601 round-trip text. Exports keep raw values.
        var t = new GridTable(new TableOptions
        {
            AutoColumns = true,
            Data = new[]
            {
                new Event { Name = "a", When = new DateTime(2020, 2, 17), At = new DateTimeOffset(2021, 3, 4, 5, 6, 7, TimeSpan.FromHours(9)) },
                new Event { Name = "b", When = new DateTime(2020, 2, 17, 13, 45, 30, 500), At = new DateTimeOffset(2021, 3, 4, 0, 0, 0, TimeSpan.Zero) },
                new Event { Name = "c", When = new DateTime(2020, 2, 17, 0, 0, 0, 1) },
            },
        });
        var rows = t.GetRows();
        string Text(int i, string field) => t.Format.FormatText(rows[i].GetCell(field)!);
        Assert.Equal("2020-02-17", Text(0, "When"));
        Assert.Equal("2020-02-17 13:45:30", Text(1, "When"));
        Assert.Equal("2020-02-17 00:00:00", Text(2, "When")); // not exactly midnight
        Assert.Equal("2021-03-04 05:06:07", Text(0, "At")); // own clock time, offset not shown
        Assert.Equal("2021-03-04", Text(1, "At"));
        Assert.Equal(string.Empty, Text(2, "At")); // null
        Assert.Equal("a", Text(0, "Name")); // other columns unchanged

        // Clipboard and CSV keep the raw value (ISO 8601 round-trip text), like upstream exports raw values.
        Assert.Contains("2020-02-17T13:45:30.5000000", t.Export.ToCsv(), StringComparison.Ordinal);
    }

    [Fact]
    public void Explicit_columns_keep_the_raw_DateTime_display()
    {
        var t = Table(new ColumnDefinition("V", "v"), new DateTime(2020, 2, 17));
        Assert.Equal("2020-02-17T00:00:00.0000000", t.Format.FormatText(t.GetRows()[0].GetCell("v")!));
    }

    [Theory]
    [InlineData("hh:mm a", "hh:mm tt")]
    [InlineData("'a' yyyy", "'a' yyyy")] // #14: "a" inside quotes is a literal
    [InlineData("\"at\" HH:mm a", "\"at\" HH:mm tt")]
    [InlineData("\\a yyyy", "\\a yyyy")] // backslash-escaped "a" stays literal
    [InlineData("HH:mm:ss.SSS", "HH:mm:ss.fff")]
    [InlineData("'SSS' SSS", "'SSS' fff")]
    [InlineData("h:mm aa", "h:mm tt")] // a run of "a" is one meridiem token
    public void Luxon_format_conversion_only_maps_tokens_outside_literals(string luxon, string expected)
    {
        Assert.Equal(expected, DateParsing.ToDotNetFormat(luxon));
    }

    [Fact]
    public void Datetime_output_format_keeps_quoted_a_literal()
    {
        var d = new DateTimeOffset(2020, 5, 14, 15, 30, 0, TimeSpan.Zero);
        Assert.Equal("a 2020", DateParsing.Format(d, "'a' yyyy"));
        Assert.Equal("at 03:30 PM", DateParsing.Format(d, "'at' hh:mm a"));
        Assert.Equal(d, DateParsing.TryParse("at 03:30 PM 14/05/2020", "'at' hh:mm a dd/MM/yyyy"));
    }
}
