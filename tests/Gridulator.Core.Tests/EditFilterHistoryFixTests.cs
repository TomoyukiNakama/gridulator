using Gridulator.Data;
using Gridulator.Input;
using Gridulator.Layout;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

/// <summary>
/// tickCross editor <c>trueValue</c> / <c>falseValue</c> (#31). Upstream (Edit/defaults/editors/tickCross.js)
/// returns <c>trueValue</c> for a checked box and <c>falseValue</c> for an unchecked one when those params are set,
/// otherwise a boolean; the box starts checked when the value is <c>trueValue</c> (or true / "true" / "True" / 1).
/// </summary>
public class TickCrossEditorTests
{
    private static (GridTable T, GridView V, GridController C) Setup(object? value, ParamBag? p)
    {
        var t = new GridTable(new TableOptions
        {
            Data = new[] { TestData.Row(("id", 1), ("ok", value)) },
            Columns = new List<ColumnDefinition> { new("OK", "ok") { Width = 80, Editor = "tickCross", EditorParams = p } },
        });
        var v = new GridView(t);
        v.SetViewport(400, 300);
        return (t, v, new GridController(v, new FakeHost()));
    }

    private static ParamBag YesNo() => new() { ["trueValue"] = "Y", ["falseValue"] = "N" };

    [Theory]
    [InlineData("N", "N")]
    [InlineData("Y", "Y")]
    [InlineData(false, "N")]
    [InlineData(true, "Y")]
    public void Commit_stores_trueValue_or_falseValue(object committed, string expected)
    {
        var (t, _, _) = Setup("Y", YesNo());
        var cell = t.GetRow(1)!.GetCell("ok")!;
        Assert.True(t.Edit.BeginEdit(cell));
        Assert.True(t.Edit.Commit(committed));
        Assert.Equal(expected, cell.Value);
    }

    [Fact]
    public void Commit_without_params_stores_a_boolean()
    {
        var (t, _, _) = Setup(true, null);
        var cell = t.GetRow(1)!.GetCell("ok")!;
        t.Edit.BeginEdit(cell);
        t.Edit.Commit(false);
        Assert.Equal(false, cell.Value);
    }

    [Fact]
    public void Only_falseValue_set_maps_unchecked_and_keeps_true_boolean()
    {
        var (t, _, _) = Setup(0, new ParamBag { ["falseValue"] = 0 });
        var cell = t.GetRow(1)!.GetCell("ok")!;
        t.Edit.BeginEdit(cell);
        t.Edit.Commit(true);
        Assert.Equal(true, cell.Value);
        t.Edit.BeginEdit(cell);
        t.Edit.Commit(false);
        Assert.Equal(0, cell.Value);
    }

    [Fact]
    public void Space_toggles_between_trueValue_and_falseValue()
    {
        var (t, v, c) = Setup("Y", YesNo());
        v.FocusedCell = t.GetRow(1)!.GetCell("ok");
        Assert.True(c.KeyDown(GridKey.Space, KeyModifiers.None));
        Assert.Equal("N", t.GetRow(1)!.GetValue("ok"));
        c.KeyDown(GridKey.Space, KeyModifiers.None);
        Assert.Equal("Y", t.GetRow(1)!.GetValue("ok"));
        Assert.Null(t.Edit.EditingCell);
    }

    [Fact]
    public void Toggle_with_only_trueValue_set_stores_false_when_unchecked()
    {
        // Upstream: unchecked with no falseValue returns the boolean false.
        var (t, v, c) = Setup("Y", new ParamBag { ["trueValue"] = "Y" });
        v.FocusedCell = t.GetRow(1)!.GetCell("ok");
        c.KeyDown(GridKey.Space, KeyModifiers.None);
        Assert.Equal(false, t.GetRow(1)!.GetValue("ok"));
        c.KeyDown(GridKey.Space, KeyModifiers.None);
        Assert.Equal("Y", t.GetRow(1)!.GetValue("ok"));
    }

    [Theory]
    [InlineData("true", false)]
    [InlineData(1, false)]
    [InlineData("yes", true)] // upstream: "yes" is not one of true / "true" / "True" / 1, so the box starts unchecked
    [InlineData(null, true)]
    public void Toggle_without_params_uses_upstream_checked_state(object? start, bool expected)
    {
        var (t, v, c) = Setup(start, null);
        v.FocusedCell = t.GetRow(1)!.GetCell("ok");
        c.KeyDown(GridKey.Space, KeyModifiers.None);
        Assert.Equal(expected, t.GetRow(1)!.GetValue("ok"));
    }
}

/// <summary>Filter API fixes (#32, #39).</summary>
public class FilterFixTests
{
    [Fact]
    public void SetFilter_with_unknown_type_throws_and_keeps_current_filters()
    {
        // Gridulator throws for an unknown type (upstream logs an error and skips the filter); the check now runs
        // before the current filters are replaced, so the table stays as it was.
        var t = TestData.PeopleTable();
        t.Filter.SetFilter("age", ">", 20);
        Assert.Throws<ArgumentException>(() => t.Filter.SetFilter("age", "nope", 1));
        Assert.Single(t.Filter.GetFilters());
        Assert.Equal(">", t.Filter.GetFilters()[0].Type);
        Assert.Equal(new object?[] { 3, 4 }, t.Ids());
    }

    [Fact]
    public void SetFilter_list_with_one_unknown_type_changes_nothing()
    {
        var t = TestData.PeopleTable();
        t.Filter.SetFilter("age", ">", 20);
        var filters = new[] { new FilterSpec("age", "<", 100), new FilterSpec("name", "bad", "x") };
        Assert.Throws<ArgumentException>(() => t.Filter.SetFilter(filters));
        Assert.Equal(new object?[] { 3, 4 }, t.Ids());
        Assert.Single(t.Filter.GetFilters());
    }

    [Fact]
    public void AddFilter_with_unknown_type_keeps_current_filters()
    {
        var t = TestData.PeopleTable();
        t.Filter.SetFilter("age", ">", 20);
        Assert.Throws<ArgumentException>(() => t.Filter.AddFilter("age", "nope", 1));
        Assert.Single(t.Filter.GetFilters());
    }

    [Fact]
    public void DataFiltered_is_raised_whenever_the_filter_stage_runs_like_upstream()
    {
        // Upstream Filter.filter() is a data pipeline handler that dispatches "dataFiltered" every time it runs:
        // on setData, addRow (refreshActiveData(false)) and every refreshFilter, even if nothing changed.
        var t = TestData.PeopleTable();
        var count = 0;
        t.DataFiltered += (_, _) => count++;
        t.AddRow(TestData.Row(("id", 9), ("name", "New"), ("age", 3)));
        Assert.Equal(1, count);
        t.SetData(TestData.People());
        Assert.Equal(2, count);
        t.Filter.RemoveFilter("age", "=", 1); // no such filter
        Assert.Equal(3, count);
    }

    [Fact]
    public void Header_filter_cancel_restores_the_value_from_before_the_editor_opened()
    {
        // Esc in a header filter box: Gridulator discards the typed text even if live filtering already applied it.
        // Upstream's header filter cancel() is a no-op and the browser's search box clears itself on Esc.
        var (t, v, c, h) = ControllerSetup(o => o.Columns[0].HeaderFilter = "input");
        t.Filter.SetHeaderFilterValue(t.GetColumn("name")!, "mar");
        Click(c, 50, v.HeaderHeight - 5);
        var col = h.HeaderFilterShown!;
        c.UpdateHeaderFilterValue(col, "oli"); // live filter while typing
        Assert.Equal(new object?[] { 1 }, t.Ids());
        c.CancelHeaderFilterEdit(col);
        Assert.Equal("mar", col.HeaderFilterValue);
        Assert.Equal(new object?[] { 2, 5 }, t.Ids());
    }

    [Fact]
    public void Header_filter_update_treats_empty_text_as_no_filter_and_skips_same_value()
    {
        var (t, v, c, h) = ControllerSetup(o => o.Columns[0].HeaderFilter = "input");
        Click(c, 50, v.HeaderHeight - 5);
        var col = h.HeaderFilterShown!;
        var count = 0;
        t.DataFiltered += (_, _) => count++;
        c.UpdateHeaderFilterValue(col, "mar");
        c.UpdateHeaderFilterValue(col, "mar");
        Assert.Equal(1, count);
        c.UpdateHeaderFilterValue(col, string.Empty);
        Assert.Null(col.HeaderFilterValue);
        Assert.Equal(5, t.Ids().Count);
    }

    [Fact]
    public void TickCross_header_filter_box_shows_tick_or_cross_not_true_false()
    {
        var t = new GridTable(new TableOptions
        {
            Data = new[] { TestData.Row(("id", 1), ("ok", true)), TestData.Row(("id", 2), ("ok", false)) },
            Columns = new List<ColumnDefinition> { new("OK", "ok") { HeaderFilter = "tickCross", Formatter = "tickCross" } },
        });
        var col = t.GetColumn("ok")!;
        t.Filter.SetHeaderFilterValue(col, false);
        Assert.Equal("\u2718", FilterModule.HeaderFilterDisplayText(col));
        t.Filter.SetHeaderFilterValue(col, true);
        Assert.Equal("\u2714", FilterModule.HeaderFilterDisplayText(col));
        t.Filter.SetHeaderFilterValue(col, null);
        Assert.Equal(string.Empty, FilterModule.HeaderFilterDisplayText(col));
    }

    private static (GridTable T, GridView V, GridController C, FakeHost H) ControllerSetup(Action<TableOptions> configure)
    {
        var t = TestData.PeopleTable(o =>
        {
            foreach (var c in o.Columns) c.Width = 100;
            configure(o);
        });
        var v = new GridView(t);
        v.SetViewport(800, 400);
        var h = new FakeHost();
        return (t, v, new GridController(v, h), h);
    }

    private static void Click(GridController c, double x, double y)
    {
        c.PointerDown(x, y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerUp(x, y, PointerButton.Left, KeyModifiers.None);
    }
}

/// <summary>Cell.ClearValidation (#33): upstream cell.clearValidation() calls Validate.clearValidation(cell).</summary>
public class CellClearValidationTests
{
    [Fact]
    public void Cell_ClearValidation_removes_the_cell_from_InvalidCells_and_redraws()
    {
        var t = TestData.PeopleTable(o => o.Columns[1].Validators = new List<string> { "max:20" });
        var invalid = t.Validate.ValidateTable();
        Assert.Equal(2, invalid.Count);
        var cell = t.GetRow(3)!.GetCell("age")!;
        var renders = 0;
        t.Invalidated += (_, e) => { if (e.Kind.HasFlag(InvalidationKind.Render)) renders++; };
        cell.ClearValidation();
        Assert.True(cell.IsValid);
        Assert.DoesNotContain(cell, t.Validate.InvalidCells);
        Assert.Single(t.Validate.InvalidCells);
        Assert.True(renders > 0);
    }
}

/// <summary>
/// History counts and History.Changed (#34). Upstream moves its index after the undoer runs, so dataChanged
/// handlers see stale counts there; Gridulator moves it first. Upstream raises historyUndo / historyRedo only;
/// Gridulator's History.Changed is raised for record, undo, redo and clear.
/// </summary>
public class HistoryFixTests
{
    private static GridTable Table() =>
        new(new TableOptions
        {
            History = true,
            Data = new[] { TestData.Row(("id", 1), ("name", "a")) },
            Columns = new List<ColumnDefinition> { new("Name", "name") },
        });

    [Fact]
    public void DataChanged_during_undo_and_redo_sees_updated_counts()
    {
        var t = Table();
        t.GetRow(1)!.GetCell("name")!.SetValue("b");
        (int Undo, int Redo)? seen = null;
        t.DataChanged += (_, _) => seen = (t.History.UndoSize, t.History.RedoSize);
        t.History.Undo();
        Assert.Equal((0, 1), seen);
        t.History.Redo();
        Assert.Equal((1, 0), seen);
    }

    [Fact]
    public void DataChanged_during_undo_of_row_add_and_delete_sees_updated_counts()
    {
        var t = Table();
        var row = t.AddRow(TestData.Row(("id", 2), ("name", "x")));
        t.DeleteRow(row);
        var seen = new List<(int, int)>();
        t.DataChanged += (_, _) => seen.Add((t.History.UndoSize, t.History.RedoSize));
        t.History.Undo();
        t.History.Undo();
        Assert.Equal(new[] { (1, 1), (0, 2) }, seen);
    }

    [Fact]
    public void Changed_is_raised_for_record_undo_redo_and_clear()
    {
        var t = Table();
        var log = new List<(int, int)>();
        t.History.Changed += (_, _) => log.Add((t.History.UndoSize, t.History.RedoSize));
        t.GetRow(1)!.GetCell("name")!.SetValue("b");
        t.History.Undo();
        t.History.Redo();
        t.History.Clear();
        t.History.Clear(); // already empty: nothing changes, no event
        Assert.Equal(new[] { (1, 0), (0, 1), (1, 0), (0, 0) }, log);
    }

    [Fact]
    public void Changed_is_raised_when_SetData_clears_a_non_empty_history()
    {
        var t = Table();
        t.GetRow(1)!.GetCell("name")!.SetValue("b");
        var raised = 0;
        t.History.Changed += (_, _) => raised++;
        t.SetData(new[] { TestData.Row(("id", 1), ("name", "z")) });
        Assert.Equal(1, raised);
        Assert.False(t.History.CanUndo);
    }
}

/// <summary>
/// tickCross editor <c>tristate</c> (Edit/defaults/editors/tickCross.js). Upstream starts the checkbox indeterminate
/// when the value is undefined, <c>indeterminateValue</c> (default null) or <c>""</c>. Its change handler then cycles
/// checked → unchecked → indeterminate (returns <c>indeterminateValue</c>) → checked. Gridulator commits one step per
/// click / Space, like one upstream change event.
/// </summary>
public class TickCrossTristateTests
{
    private static (GridTable T, GridController C) Setup(object? value, ParamBag? p, bool history = false)
    {
        var t = new GridTable(new TableOptions
        {
            History = history,
            Data = new[] { TestData.Row(("id", 1), ("ok", value)) },
            Columns = new List<ColumnDefinition> { new("OK", "ok") { Width = 80, Editor = "tickCross", Formatter = "tickCross", EditorParams = p } },
        });
        var v = new GridView(t);
        v.SetViewport(400, 300);
        v.FocusedCell = t.GetRow(1)!.GetCell("ok");
        return (t, new GridController(v, new FakeHost()));
    }

    private static object? Press(GridTable t, GridController c)
    {
        c.KeyDown(GridKey.Space, KeyModifiers.None);
        return t.GetRow(1)!.GetValue("ok");
    }

    [Fact]
    public void Tristate_cycles_true_false_null_true()
    {
        var (t, c) = Setup(true, new ParamBag { ["tristate"] = true });
        Assert.Equal(false, Press(t, c));
        Assert.Null(Press(t, c));
        Assert.Equal(true, Press(t, c));
        Assert.Equal(false, Press(t, c));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")] // upstream: value === "" starts indeterminate too
    public void Tristate_indeterminate_start_goes_to_checked(object? start)
    {
        var (t, c) = Setup(start, new ParamBag { ["tristate"] = true });
        Assert.Equal(true, Press(t, c));
    }

    [Fact]
    public void Tristate_uses_indeterminateValue_and_trueValue_falseValue()
    {
        var p = new ParamBag { ["tristate"] = true, ["indeterminateValue"] = "?", ["trueValue"] = "Y", ["falseValue"] = "N" };
        var (t, c) = Setup("Y", p);
        Assert.Equal("N", Press(t, c));
        Assert.Equal("?", Press(t, c));
        Assert.Equal("Y", Press(t, c));
    }

    [Fact]
    public void Without_tristate_null_toggles_to_true_and_never_back_to_null()
    {
        // Upstream: no tristate -> a plain checkbox; null is unchecked.
        var (t, c) = Setup(null, null);
        Assert.Equal(true, Press(t, c));
        Assert.Equal(false, Press(t, c));
        Assert.Equal(true, Press(t, c));
    }

    [Fact]
    public void Tristate_null_shows_empty_with_allowEmpty_formatter()
    {
        // Upstream tickCross formatter: allowEmpty shows nothing (aria-checked "mixed") for null / "" / undefined.
        var p = new ParamBag { ["tristate"] = true };
        var (t, c) = Setup(false, p);
        t.GetColumn("ok")!.Definition.FormatterParams = new ParamBag { ["allowEmpty"] = true };
        Press(t, c);
        var content = (TickCrossContent)t.Format.Format(t.GetRow(1)!.GetCell("ok")!);
        Assert.Null(content.Value);
    }

    [Fact]
    public void Tristate_commit_from_edit_api_keeps_indeterminate_value()
    {
        var (t, _) = Setup(true, new ParamBag { ["tristate"] = true, ["falseValue"] = 0 });
        var cell = t.GetRow(1)!.GetCell("ok")!;
        Assert.True(t.Edit.BeginEdit(cell));
        Assert.True(t.Edit.Commit(null));
        Assert.Null(cell.Value); // not mapped to falseValue
    }

    [Fact]
    public void Tristate_step_can_be_undone()
    {
        var (t, c) = Setup(false, new ParamBag { ["tristate"] = true }, history: true);
        Press(t, c);
        Assert.Null(t.GetRow(1)!.GetValue("ok"));
        t.History.Undo();
        Assert.Equal(false, t.GetRow(1)!.GetValue("ok"));
    }
}
