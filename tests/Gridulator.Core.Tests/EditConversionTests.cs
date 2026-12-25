using System.Data;
using Gridulator.Modules;

namespace Gridulator.Core.Tests;

/// <summary>
/// Editing a typed field with text that cannot be converted to the field's type (e.g. "abc" for an int).
/// Upstream has no typed fields, so this is Gridulator behaviour: the commit is refused like a blocking
/// validation failure (error "type"), whatever ValidationMode is, and the editor stays open.
/// </summary>
public class EditConversionTests
{
    public sealed class Item
    {
        public string Name { get; set; } = "Apple";

        public int Stock { get; set; } = 10;

        public DateTime Released { get; set; } = new(2024, 1, 2);
    }

    public sealed class Guarded
    {
        private int _stock = 1;

        public int Stock
        {
            get => _stock;
            set => _stock = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
        }
    }

    private static GridTable Table(string validationMode = "blocking", string editor = "input", System.Collections.IEnumerable? data = null) =>
        new(new TableOptions
        {
            Data = data ?? new List<Item> { new() },
            ValidationMode = validationMode,
            History = true,
            Columns = new List<ColumnDefinition>
            {
                new ColumnDefinition("Name", "Name") { Editor = "input" },
                new ColumnDefinition("Stock", "Stock") { Editor = editor },
                new ColumnDefinition("Released", "Released") { Editor = "input" },
            },
        });

    [Theory]
    [InlineData("blocking", "input")]
    [InlineData("blocking", "number")]
    [InlineData("highlight", "input")]
    [InlineData("highlight", "number")]
    [InlineData("manual", "number")]
    public void Unconvertible_text_is_refused_and_the_editor_stays_open(string mode, string editor)
    {
        var t = Table(mode, editor);
        ValidationFailedEventArgs? failed = null;
        var edited = false;
        t.ValidationFailed += (_, e) => failed = e;
        t.CellEdited += (_, _) => edited = true;
        var cell = t.GetRows()[0].GetCell("Stock")!;

        Assert.True(t.Edit.BeginEdit(cell));
        Assert.False(t.Edit.Commit("abc"));

        Assert.Same(cell, t.Edit.EditingCell);
        Assert.Equal(10, cell.Value);
        Assert.Equal(new[] { EditModule.TypeError }, cell.ValidationErrors);
        Assert.NotNull(failed);
        Assert.Equal("abc", failed!.Value);
        Assert.Equal(new[] { EditModule.TypeError }, failed.Errors);
        Assert.False(edited);
        Assert.Equal(0, t.History.UndoSize);
    }

    [Fact]
    public void A_valid_value_after_a_refused_one_commits_and_clears_the_error()
    {
        var t = Table();
        var cell = t.GetRows()[0].GetCell("Stock")!;
        t.Edit.BeginEdit(cell);
        Assert.False(t.Edit.Commit("abc"));

        Assert.True(t.Edit.Commit("25"));

        Assert.Null(t.Edit.EditingCell);
        Assert.Equal(25, cell.Value);
        Assert.True(cell.IsValid);
        Assert.Equal(1, t.History.UndoSize);
    }

    [Theory]
    [InlineData("blocking")]
    [InlineData("highlight")]
    public void Cancel_after_a_refused_value_clears_the_error(string mode)
    {
        var t = Table(mode);
        var cell = t.GetRows()[0].GetCell("Stock")!;
        t.Edit.BeginEdit(cell);
        Assert.False(t.Edit.Commit("abc"));

        t.Edit.Cancel();

        Assert.Null(t.Edit.EditingCell);
        Assert.True(cell.IsValid);
        Assert.Equal(10, cell.Value);
    }

    [Fact]
    public void Unparseable_dates_are_refused()
    {
        var t = Table();
        var cell = t.GetRows()[0].GetCell("Released")!;
        t.Edit.BeginEdit(cell);

        Assert.False(t.Edit.Commit("not a date"));

        Assert.Equal(new DateTime(2024, 1, 2), cell.Value);
        Assert.Same(cell, t.Edit.EditingCell);
    }

    [Fact]
    public void DataTable_columns_refuse_unconvertible_text()
    {
        var dt = new DataTable();
        dt.Columns.Add("Name", typeof(string));
        dt.Columns.Add("Stock", typeof(decimal));
        dt.Columns.Add("Released", typeof(DateTime));
        dt.Rows.Add("Apple", 10m, new DateTime(2024, 1, 2));
        var t = Table(data: dt.DefaultView);
        var cell = t.GetRows()[0].GetCell("Stock")!;
        t.Edit.BeginEdit(cell);

        Assert.False(t.Edit.Commit("abc"));

        Assert.Equal(10m, cell.Value);
        Assert.Equal(10m, dt.Rows[0]["Stock"]);
    }

    [Fact]
    public void Exceptions_from_the_items_own_setter_are_not_swallowed()
    {
        var t = new GridTable(new TableOptions
        {
            Data = new List<Guarded> { new() },
            Columns = new List<ColumnDefinition> { new ColumnDefinition("Stock", "Stock") { Editor = "number" } },
        });
        var cell = t.GetRows()[0].GetCell("Stock")!;
        t.Edit.BeginEdit(cell);

        // Reflection wraps the setter's exception; it must not be turned into a "type" validation error.
        var ex = Assert.Throws<System.Reflection.TargetInvocationException>(() => t.Edit.Commit("-5"));
        Assert.IsType<ArgumentOutOfRangeException>(ex.InnerException);
    }
}
