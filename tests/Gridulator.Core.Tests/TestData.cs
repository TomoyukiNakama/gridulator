namespace Gridulator.Core.Tests;

public sealed class Person
{
    public int Id { get; set; }

    public string? Name { get; set; }

    public int Age { get; set; }

    public string? Color { get; set; }

    public bool Active { get; set; }

    public double Score { get; set; }
}

internal static class TestData
{
    public static Dictionary<string, object?> Row(params (string Key, object? Value)[] fields)
    {
        var d = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var (k, v) in fields) d[k] = v;
        return d;
    }

    public static List<Dictionary<string, object?>> People() => new()
    {
        Row(("id", 1), ("name", "Oli Bob"), ("age", 12), ("col", "red"), ("dob", "14/05/1982"), ("rating", 5)),
        Row(("id", 2), ("name", "Mary May"), ("age", 1), ("col", "blue"), ("dob", "14/05/1982"), ("rating", 4)),
        Row(("id", 3), ("name", "Christine Lobowski"), ("age", 42), ("col", "green"), ("dob", "22/05/1982"), ("rating", 4)),
        Row(("id", 4), ("name", "Brendon Philips"), ("age", 125), ("col", "orange"), ("dob", "01/08/1980"), ("rating", 1)),
        Row(("id", 5), ("name", "Margret Marmajuke"), ("age", 16), ("col", "yellow"), ("dob", "31/01/1999"), ("rating", 3)),
    };

    public static List<ColumnDefinition> PeopleColumns() => new()
    {
        new ColumnDefinition("Name", "name"),
        new ColumnDefinition("Age", "age") { Sorter = "number", HozAlign = HorizontalAlign.Right },
        new ColumnDefinition("Color", "col"),
        new ColumnDefinition("DOB", "dob") { Sorter = "date" },
        new ColumnDefinition("Rating", "rating"),
    };

    public static GridTable PeopleTable(Action<TableOptions>? configure = null)
    {
        var o = new TableOptions { Columns = PeopleColumns(), Data = People() };
        configure?.Invoke(o);
        return new GridTable(o);
    }

    public static List<object?> Ids(this GridTable t) =>
        t.RowManager.DisplayRows.OfType<Gridulator.Row>().Select(r => r.Index).ToList();

    public static List<object?> ActiveIds(this GridTable t) => t.RowManager.ActiveRows.Select(r => r.Index).ToList();
}
