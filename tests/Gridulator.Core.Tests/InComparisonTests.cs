using System.Diagnostics;
using Gridulator.Modules;

namespace Gridulator.Core.Tests;

// Upstream filters "in": filterVal.indexOf(rowVal) when filterVal is an array, else console.warn and false.
// Upstream validators "in": parameters ("a|b" split, or an array) .indexOf(value). Both use strict equality, and
// JavaScript has one number type; Gridulator compares numbers of different .NET types by value.
public class InComparisonTests
{
    private sealed class Product
    {
        public string Name { get; set; } = "";

        public decimal Price { get; set; }
    }

    private static GridTable Products() => new(new TableOptions
    {
        Columns = new List<ColumnDefinition> { new("Name", "Name"), new("Price", "Price") },
        Data = new List<Product>
        {
            new() { Name = "Apple", Price = 100m },
            new() { Name = "Pear", Price = 150m },
            new() { Name = "Plum", Price = 200m },
        },
    });

    private static string[] Names(GridTable t) => t.GetRows(RowRange.Active).Select(r => (string)r.GetValue("Name")!).ToArray();

    [Fact]
    public void In_filter_matches_numbers_of_another_type_by_value()
    {
        var t = Products();
        t.Filter.SetFilter("Price", "in", new[] { 100, 200 }); // int[] against a decimal column
        Assert.Equal(new[] { "Apple", "Plum" }, Names(t));
        t.Filter.SetFilter("Price", "in", new object[] { 150.0 });
        Assert.Equal(new[] { "Pear" }, Names(t));
    }

    [Fact]
    public void In_filter_still_tells_text_from_numbers_like_upstream()
    {
        var t = Products();
        t.Filter.SetFilter("Price", "in", new[] { "100" });
        Assert.Empty(Names(t));
    }

    [Fact]
    public void In_filter_with_a_text_value_warns_and_lets_no_row_pass()
    {
        var marker = "in-filter-" + Guid.NewGuid().ToString("N");
        var messages = new List<string>();
        var listener = new Capture(marker, messages);
        Trace.Listeners.Add(listener);
        try
        {
            var t = Products();
            t.Filter.SetFilter(marker, "in", "Apple|Plum");
            Assert.Empty(Names(t));
        }
        finally
        {
            Trace.Listeners.Remove(listener);
        }

        Assert.Single(messages);
        Assert.Contains("not a list", messages[0]);
    }

    [Fact]
    public void In_validator_compares_numbers_by_value_but_not_text_with_numbers()
    {
        var t = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("Code", "Code") { Validators = new List<string> { "in:1|2" } } },
            Data = new[] { new Dictionary<string, object?> { ["Code"] = "x" } },
        });
        var cell = t.GetRows()[0].GetCell("Code")!;
        Assert.Empty(t.Validate.Validate(cell, "1"));
        Assert.NotEmpty(t.Validate.Validate(cell, 1)); // upstream: "1" !== 1

        // A list of numbers as the parameter (from code): numbers of other .NET types match by value.
        var inList = ValidateModule.Validators["in"];
        Assert.True(inList(cell, 200m, new object[] { 100, 200 }));
        Assert.False(inList(cell, 150m, new object[] { 100, 200 }));
    }

    [Fact]
    public void Float_validator_rejects_integers_like_upstream()
    {
        var t = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("Price", "Price") { Validators = new List<string> { "float" } } },
            Data = new[] { new Dictionary<string, object?> { ["Price"] = 1.5 } },
        });
        var cell = t.GetRows()[0].GetCell("Price")!;
        Assert.Empty(t.Validate.Validate(cell, 5.5));
        Assert.NotEmpty(t.Validate.Validate(cell, 5));
    }

    private sealed class Capture : TraceListener
    {
        private readonly string _marker;
        private readonly List<string> _messages;

        public Capture(string marker, List<string> messages)
        {
            _marker = marker;
            _messages = messages;
        }

        public override void Write(string? message) => Add(message);

        public override void WriteLine(string? message) => Add(message);

        private void Add(string? message)
        {
            if (message is null || !message.Contains(_marker)) return;
            lock (_messages) _messages.Add(message);
        }
    }
}
