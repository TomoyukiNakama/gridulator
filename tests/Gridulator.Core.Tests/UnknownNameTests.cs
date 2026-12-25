using System.Diagnostics;

namespace Gridulator.Core.Tests;

/// <summary>
/// Unknown names in the options (issue #15). Upstream writes a console.warn and goes on without the feature or with a
/// default; Gridulator does the same and writes the warning with Trace.TraceWarning, once, when the column is created.
/// Names passed to methods (SetFilter, AddFilter) throw instead.
/// </summary>
public class UnknownNameTests
{
    /// <summary>Collects the Gridulator warnings that mention a marker (other tests may run at the same time).</summary>
    private sealed class Warnings : TraceListener
    {
        private readonly string _marker;
        private readonly List<string> _messages = new();

        public Warnings(string marker)
        {
            _marker = marker;
            Trace.Listeners.Add(this);
        }

        public IReadOnlyList<string> Messages
        {
            get
            {
                lock (_messages) return _messages.ToList();
            }
        }

        public override void Write(string? message) => Add(message);

        public override void WriteLine(string? message) => Add(message);

        private void Add(string? message)
        {
            if (message is null || !message.Contains(_marker)) return;
            lock (_messages) _messages.Add(message);
        }

        protected override void Dispose(bool disposing)
        {
            Trace.Listeners.Remove(this);
            base.Dispose(disposing);
        }
    }

    private static GridTable Table(params ColumnDefinition[] columns) => new(new TableOptions
    {
        Columns = columns.ToList(),
        Data = TestData.People(),
    });

    [Fact]
    public void Unknown_formatter_warns_and_uses_plaintext()
    {
        // Upstream Format.lookupFormatter: console.warn, then formatters.plaintext.
        using var warnings = new Warnings("fmt-x1");
        var t = Table(new ColumnDefinition("Name", "name") { Formatter = "fmt-x1" });
        Assert.Equal("Oli Bob", t.Format.FormatText(t.GetRows()[0].GetCell("name")!));
        var message = Assert.Single(warnings.Messages);
        Assert.Contains("Gridulator: No such formatter found: 'fmt-x1' (column 'Name')", message);
    }

    [Fact]
    public void Unknown_calc_formatter_warns_and_uses_plaintext()
    {
        // Upstream ColumnCalcs.generateRow -> Format.lookupFormatter: console.warn, then plaintext.
        using var warnings = new Warnings("calcfmt-x1");
        var t = Table(new ColumnDefinition("Age", "age") { BottomCalc = "sum", BottomCalcFormatter = "calcfmt-x1" });
        Assert.Equal("196", t.Format.FormatCalc(t.Calcs.BottomRow!, t.GetColumn("age")!).PlainText);
        var message = Assert.Single(warnings.Messages);
        Assert.Contains("No such formatter found: 'calcfmt-x1' (column 'Age', BottomCalcFormatter)", message);
    }

    [Fact]
    public void Unknown_sorter_warns_and_is_chosen_from_the_data()
    {
        // Upstream Sort.initializeColumn: console.warn and no sorter, so sortList guesses one (findSorter: number).
        using var warnings = new Warnings("sort-x1");
        var t = Table(new ColumnDefinition("Age", "age") { Sorter = "sort-x1" });
        t.Sort.SetSort("age", SortDirection.Asc);
        Assert.Equal(new object?[] { 2, 1, 5, 3, 4 }, t.Ids()); // 1, 12, 16, 42, 125: numeric, not text order
        Assert.Single(warnings.Messages);
    }

    [Fact]
    public void Unknown_editor_warns_and_the_column_is_not_editable()
    {
        // Upstream Edit.lookupEditor: console.warn and no editor, so the column is not editable.
        using var warnings = new Warnings("edit-x1");
        var t = Table(new ColumnDefinition("Name", "name") { Editor = "edit-x1" });
        var cell = t.GetRows()[0].GetCell("name")!;
        Assert.False(t.Edit.IsEditable(cell));
        Assert.False(t.Edit.BeginEdit(cell));
        Assert.Single(warnings.Messages);
    }

    [Fact]
    public void Known_editor_names_are_not_reported()
    {
        using var warnings = new Warnings("Gridulator:");
        var names = new[] { "input", "textarea", "number", "range", "date", "time", "datetime", "list", "star", "progress", "tickCross", "adaptable", "select", "autocomplete" };
        var t = Table(names.Select(n => new ColumnDefinition(n, "name") { Editor = n, HeaderFilter = n }).ToArray());
        Assert.All(t.GetColumns(), c => Assert.True(t.Edit.IsEditable(t.GetRows()[0].GetCell(c)!)));
        Assert.DoesNotContain(warnings.Messages, m => names.Any(n => m.Contains("'" + n + "'")));
    }

    [Fact]
    public void Unknown_header_filter_warns_and_gives_no_header_filter()
    {
        // Upstream Filter.initializeColumn: console.warn "No such editor found" and no header filter is built.
        using var warnings = new Warnings("hf-x1");
        var t = Table(new ColumnDefinition("Name", "name") { HeaderFilter = "hf-x1" });
        Assert.False(Gridulator.Modules.FilterModule.HasHeaderFilter(t.GetColumn("name")!));
        Assert.Single(warnings.Messages);
    }

    [Fact]
    public void Unknown_header_filter_func_warns_and_uses_the_default_type()
    {
        // Upstream: console.warn "Matching filter function not found", then the default (partial match for input).
        using var warnings = new Warnings("hff-x1");
        var t = Table(new ColumnDefinition("Name", "name") { HeaderFilter = "input", HeaderFilterFunc = "hff-x1" });
        t.Filter.SetHeaderFilterValue(t.GetColumn("name")!, "ob");
        Assert.Equal(new object?[] { 1, 3 }, t.Ids()); // "Oli Bob", "Christine Lobowski": like
        Assert.Equal("like", t.Filter.GetHeaderFilters()[0].Type);
        Assert.Single(warnings.Messages);
    }

    [Fact]
    public void Unknown_validator_warns_and_is_ignored()
    {
        // Upstream Validate._buildValidator: console.warn and the validator is left out; the others still run.
        using var warnings = new Warnings("val-x1");
        var t = Table(new ColumnDefinition("Age", "age") { Validators = new List<string> { "val-x1:3", "max:100" } });
        var cell = t.GetRows()[0].GetCell("age")!;
        Assert.Empty(t.Validate.Validate(cell, 50));
        Assert.Equal(new[] { "max:100" }, t.Validate.Validate(cell, 500));
        Assert.Single(warnings.Messages);
    }

    [Fact]
    public void Unknown_calculation_warns_and_is_ignored()
    {
        // Upstream ColumnCalcs.initializeColumn: "No such calculation found, ignoring".
        using var warnings = new Warnings("calc-x1");
        var t = Table(
            new ColumnDefinition("Age", "age") { BottomCalc = "calc-x1", TopCalc = "calc-x1" },
            new ColumnDefinition("Rating", "rating") { BottomCalc = "sum" });
        Assert.Equal(17d, t.Calcs.BottomRow!.GetValue(t.GetColumn("rating")!));
        Assert.Null(t.Calcs.BottomRow.GetValue(t.GetColumn("age")!));
        Assert.Equal(2, warnings.Messages.Count); // TopCalc and BottomCalc
    }

    [Fact]
    public void A_function_takes_precedence_so_its_unused_name_is_not_reported()
    {
        using var warnings = new Warnings("unused-x1");
        Table(new ColumnDefinition("Name", "name")
        {
            Formatter = "unused-x1",
            FormatterFunction = (c, p) => Gridulator.Rendering.CellContent.FromText("f"),
            Sorter = "unused-x1",
            SorterFunction = (a, b, ra, rb, col, dir, p) => 0,
        });
        Assert.Empty(warnings.Messages);
    }

    [Fact]
    public void Unknown_page_counter_warns()
    {
        // Upstream Page.initializeCounter: "No such page counter found"; no counter is shown.
        using var warnings = new Warnings("counter-x1");
        _ = new GridTable(new TableOptions { Pagination = true, PaginationCounter = "counter-x1" });
        Assert.Single(warnings.Messages);
    }

    [Fact]
    public void Unknown_type_in_InitialFilter_warns_and_is_skipped()
    {
        // Upstream setFilter (initialFilter): "No such filter type found, ignoring". A restored state with a
        // filter type that no longer exists must not stop the table from loading.
        using var warnings = new Warnings("if-x1");
        var t = TestData.PeopleTable(o => o.InitialFilter = new List<FilterSpec>
        {
            new("age", ">", 15),
            new("age", "if-x1", 1),
            FilterSpec.Or(new FilterSpec("col", "=", "green"), new FilterSpec("col", "if-x1", "x")),
        });
        Assert.Equal(new object?[] { 3 }, t.Ids());
        Assert.Equal(2, t.Filter.GetFilters().Count);
        Assert.Equal(2, warnings.Messages.Count);
    }

    [Fact]
    public void Unknown_type_passed_to_SetFilter_still_throws()
    {
        // Method arguments throw (ArgumentException) rather than warn, so a typo in code fails where it is made.
        var t = TestData.PeopleTable();
        Assert.Throws<ArgumentException>(() => t.Filter.SetFilter("age", "nope", 1));
    }
}
