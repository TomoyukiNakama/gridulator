using Gridulator.Data;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

public class GroupTests
{
    [Fact]
    public void Groups_rows_in_first_seen_order_with_default_header()
    {
        var t = TestData.PeopleTable(o => o.GroupBy = new[] { "rating" });
        var groups = t.Groups.Groups;
        Assert.Equal(new object?[] { 5, 4, 1, 3 }, groups.Select(g => g.Key)); // first-seen order of the data
        Assert.Equal("4 (2 items)", groups[1].HeaderText);
        Assert.Equal("5 (1 item)", groups[0].HeaderText);
        Assert.Equal(DisplayRowKind.Group, t.RowManager.DisplayRows[0].Kind);
        Assert.Equal(9, t.RowManager.DisplayRows.Count); // 4 headers + 5 rows
    }

    [Fact]
    public void SetGroupBy_without_arguments_stops_grouping()
    {
        // Upstream setGroupBy(false) disables grouping. SetGroupBy() must compile (no ambiguity between the params overloads).
        var t = TestData.PeopleTable(o => o.GroupBy = new[] { "rating" });
        t.Groups.SetGroupBy();
        Assert.False(t.Groups.IsEnabled);
        Assert.Equal(5, t.RowManager.DisplayRows.Count);
        Assert.All(t.RowManager.DisplayRows, r => Assert.Equal(DisplayRowKind.Data, r.Kind));

        t.Groups.SetGroupBy(d => "x");
        Assert.True(t.Groups.IsEnabled);
        t.Groups.SetGroupBy();
        Assert.False(t.Groups.IsEnabled);
        Assert.Equal(5, t.RowManager.DisplayRows.Count);
    }

    [Fact]
    public void Collapsing_a_group_hides_its_rows_and_survives_refresh()
    {
        var t = TestData.PeopleTable(o => o.GroupBy = new[] { "rating" });
        var g = t.Groups.Groups[1];
        g.Hide();
        Assert.Equal(7, t.RowManager.DisplayRows.Count);
        t.Sort.SetSort("age", SortDirection.Asc); // regrouping keeps the collapsed state
        Assert.False(t.Groups.Groups.Single(x => Equals(x.Key, 4)).IsVisible);
    }

    [Fact]
    public void Nested_groups_and_group_calcs()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.GroupBy = new[] { "rating", "col" };
            o.ColumnCalcs = ColumnCalcsMode.Both; // the table-level row too while grouped
            o.Columns[1].BottomCalc = "sum";
        });
        var four = t.Groups.Groups[1];
        Assert.Equal(2, four.SubGroups.Count);
        Assert.Equal(2, four.AllRows.Count());
        var calc = four.SubGroups[0].BottomCalc!;
        Assert.Equal(1d, calc.GetValue(t.GetColumn("age")!)); // Mary May age 1
        Assert.NotNull(t.Calcs.BottomRow);
        Assert.Equal(196d, t.Calcs.BottomRow!.GetValue(t.GetColumn("age")!));
    }
}

public class PageTests
{
    [Fact]
    public void Local_pagination_slices_rows()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.Pagination = true;
            o.PaginationSize = 2;
        });
        Assert.Equal(3, t.Pages.MaxPage);
        Assert.Equal(new object?[] { 1, 2 }, t.Ids());
        Assert.True(t.Pages.NextPage());
        Assert.Equal(new object?[] { 3, 4 }, t.Ids());
        Assert.True(t.Pages.SetPage(3));
        Assert.Equal(new object?[] { 5 }, t.Ids());
        Assert.False(t.Pages.NextPage());
        t.Filter.SetFilter("age", "<", 20); // 3 rows -> 2 pages, page clamps to 2
        Assert.Equal(2, t.Pages.Page);
        Assert.True(t.Pages.SetPageToRow(t.GetRow(1)!));
        Assert.Equal(1, t.Pages.Page);
        t.Pages.SetPageSize(0);
        Assert.Equal(3, t.Ids().Count);
    }
}

public class CalcTests
{
    [Fact]
    public void Built_in_calcs_match_upstream_output()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.Columns[1].TopCalc = "avg";
            o.Columns[1].BottomCalc = "max";
            o.Columns[4].BottomCalc = "count";
            o.Columns[2].BottomCalc = "unique";
        });
        var age = t.GetColumn("age")!;
        Assert.Equal("39.2", t.Calcs.TopRow!.GetValue(age));
        Assert.Equal(125d, t.Calcs.BottomRow!.GetValue(age));
        Assert.Equal(5, t.Calcs.BottomRow.GetValue(t.GetColumn("rating")!));
        Assert.Equal(5, t.Calcs.BottomRow.GetValue(t.GetColumn("col")!));
        t.Filter.SetFilter("age", "<", 13);
        Assert.Equal("6.5", t.Calcs.TopRow!.GetValue(age));
    }

    [Fact]
    public void Sum_with_precision_and_recalc_after_edit()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.Columns[1].BottomCalc = "sum";
            o.Columns[1].BottomCalcParams = new ParamBag { ["precision"] = 1 };
        });
        Assert.Equal("196.0", t.Calcs.BottomRow!.GetValue(t.GetColumn("age")!));
        t.GetRow(1)!.GetCell("age")!.SetValue(13);
        Assert.Equal("197.0", t.Calcs.BottomRow!.GetValue(t.GetColumn("age")!));
    }
}

// Tabulator GroupRows.setGroupBy(groups): when grouping is turned off and columnCalcs === true, it calls
// columnCalcs.reinitializeCalcs(), which puts the table-level top/bottom calc rows back (configureGroupSetup removed
// them while grouped: removeCalcs() unless columnCalcs is "table" or "both"). Gridulator's ColumnCalcsMode.Group is
// upstream's columnCalcs: true (table rows only while not grouped); Both = "both" and Table = "table" never remove them.
public class CalcGroupToggleTests
{
    private static GridTable Table(ColumnCalcsMode mode) => TestData.PeopleTable(o =>
    {
        o.ColumnCalcs = mode;
        o.Columns[1].TopCalc = "sum";
        o.Columns[1].BottomCalc = "max";
    });

    [Fact]
    public void Default_is_group_like_upstream_columnCalcs_true()
    {
        // Upstream ColumnCalcs.registerTableOption("columnCalcs", true): table calc rows are hidden while grouped.
        Assert.Equal(ColumnCalcsMode.Group, new TableOptions().ColumnCalcs);
        var t = TestData.PeopleTable(o => o.Columns[1].BottomCalc = "sum");
        t.Groups.SetGroupBy("rating");
        Assert.Null(t.Calcs.BottomRow);
        Assert.NotNull(t.Groups.Groups[0].BottomCalc);
    }

    [Fact]
    public void Group_mode_like_upstream_true_removes_table_calcs_while_grouped_and_restores_them_after_SetGroupBy()
    {
        var t = Table(ColumnCalcsMode.Group);
        var age = t.GetColumn("age")!;
        Assert.Equal(196d, t.Calcs.TopRow!.GetValue(age));

        t.Groups.SetGroupBy("rating");
        Assert.Null(t.Calcs.TopRow);
        Assert.Null(t.Calcs.BottomRow);
        Assert.NotNull(t.Groups.Groups[0].TopCalc);

        t.Groups.SetGroupBy(); // reinitializeCalcs
        Assert.Equal(196d, t.Calcs.TopRow!.GetValue(age));
        Assert.Equal(125d, t.Calcs.BottomRow!.GetValue(age));
        Assert.Empty(t.Groups.Groups);
        Assert.DoesNotContain(t.RowManager.DisplayRows, r => r is CalcRow);
    }

    [Fact]
    public void Group_mode_restores_table_calcs_when_grouping_by_functions_is_cleared()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.ColumnCalcs = ColumnCalcsMode.Group;
            o.Columns[1].BottomCalc = "sum";
            o.GroupByFunctions = new List<Func<object, object?>> { d => ((IDictionary<string, object?>)d)["rating"] };
        });
        Assert.Null(t.Calcs.BottomRow);
        t.Groups.SetGroupBy(Array.Empty<Func<object, object?>>());
        Assert.Equal(196d, t.Calcs.BottomRow!.GetValue(t.GetColumn("age")!));
    }

    [Fact]
    public void Toggling_grouping_repeatedly_does_not_stack_calc_rows()
    {
        // Upstream issue #4540: toggling grouping added a blank line above the table each time.
        var t = Table(ColumnCalcsMode.Group);
        var v = new GridView(t);
        v.SetViewport(800, 400);
        var height = v.TopCalcHeight;
        Assert.True(height > 0);
        for (var i = 0; i < 2; i++)
        {
            t.Groups.SetGroupBy("rating");
            v.SetViewport(800, 400);
            Assert.Equal(0, v.TopCalcHeight);
            t.Groups.SetGroupBy();
            v.SetViewport(800, 400);
            Assert.Equal(height, v.TopCalcHeight);
        }
    }

    [Theory]
    [InlineData(ColumnCalcsMode.Both)]
    [InlineData(ColumnCalcsMode.Table)]
    public void Both_and_table_keep_table_calcs_while_grouped_and_after_SetGroupBy(ColumnCalcsMode mode)
    {
        var t = Table(mode);
        t.Groups.SetGroupBy("rating");
        Assert.NotNull(t.Calcs.TopRow);
        Assert.Equal(mode == ColumnCalcsMode.Both, t.Groups.Groups[0].TopCalc is not null);
        t.Groups.SetGroupBy();
        Assert.Equal(196d, t.Calcs.TopRow!.GetValue(t.GetColumn("age")!));
    }

    [Fact]
    public void Edits_after_ungrouping_update_restored_table_calcs()
    {
        var t = Table(ColumnCalcsMode.Group);
        t.Groups.SetGroupBy("rating");
        t.Groups.SetGroupBy();
        t.GetRow(1)!.GetCell("age")!.SetValue(13);
        Assert.Equal(197d, t.Calcs.TopRow!.GetValue(t.GetColumn("age")!));
    }
}

public class SelectionTests
{
    [Fact]
    public void Select_respects_max_with_rolling_selection()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.SelectableRows = true;
            o.SelectableRowsMax = 2;
        });
        t.Selection.Select(t.GetRow(1)!);
        t.Selection.Select(t.GetRow(2)!);
        t.Selection.Select(t.GetRow(3)!);
        Assert.Equal(new object?[] { 2, 3 }, t.Selection.SelectedRows.Select(r => r.Index));
    }

    [Fact]
    public void Click_mode_shift_selects_range_and_ctrl_toggles()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.SelectableRows = true;
            o.SelectableRowsRangeMode = "click";
        });
        RowSelectionChangedEventArgs? last = null;
        t.RowSelectionChanged += (_, e) => last = e;
        t.Selection.HandleRowClick(t.GetRow(2)!, false, false);
        t.Selection.HandleRowClick(t.GetRow(4)!, shift: true, ctrl: false);
        Assert.Equal(new object?[] { 2, 3, 4 }, t.Selection.SelectedRows.Select(r => r.Index));
        t.Selection.HandleRowClick(t.GetRow(3)!, false, ctrl: true);
        Assert.Equal(new object?[] { 2, 4 }, t.Selection.SelectedRows.Select(r => r.Index));
        Assert.NotNull(last);
        t.Selection.HandleRowClick(t.GetRow(5)!, false, false);
        Assert.Equal(new object?[] { 5 }, t.Selection.SelectedRows.Select(r => r.Index));
    }

    [Fact]
    public void Drag_mode_click_toggles_and_disabled_does_nothing()
    {
        var t = TestData.PeopleTable(o => o.SelectableRows = true);
        var r = t.GetRow(1)!;
        t.Selection.HandleRowClick(r, false, false);
        Assert.True(r.IsSelected);
        t.Selection.HandleRowClick(r, false, false);
        Assert.False(r.IsSelected);

        var off = TestData.PeopleTable();
        off.Selection.HandleRowClick(off.GetRow(1)!, false, false);
        Assert.Empty(off.Selection.SelectedRows);
    }

    [Fact]
    public void Deleting_a_row_deselects_it_and_check_function_blocks()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.SelectableRows = true;
            o.SelectableRowsCheck = row => !Equals(row.Index, 3);
        });
        t.Selection.SelectAll();
        Assert.Equal(4, t.Selection.SelectedRows.Count);
        t.DeleteRow(t.GetRow(1)!);
        Assert.Equal(3, t.Selection.SelectedRows.Count);
    }
}

public class EditValidateHistoryTests
{
    private static GridTable EditableTable(string validationMode = "blocking") => TestData.PeopleTable(o =>
    {
        o.History = true;
        o.ValidationMode = validationMode;
        o.Columns[0].Editor = "input";
        o.Columns[0].Validators = new[] { "required", "maxLength:10" };
        o.Columns[1].Editor = "number";
        o.Columns[1].Validators = new[] { "min:0", "max:150" };
    });

    [Fact]
    public void Editing_commits_and_raises_cellEdited()
    {
        var t = EditableTable();
        CellValueChangedEventArgs? edited = null;
        t.CellEdited += (_, e) => edited = e;
        var cell = t.GetRow(1)!.GetCell("age")!;
        Assert.True(t.Edit.BeginEdit(cell));
        Assert.True(t.Edit.Commit("30"));
        Assert.Equal(30, cell.Value); // number editor keeps the original int type
        Assert.True(cell.IsEdited);
        Assert.Equal(12, edited!.OldValue);
        Assert.Null(t.Edit.EditingCell);
    }

    [Fact]
    public void Blocking_validation_keeps_editor_open()
    {
        var t = EditableTable();
        ValidationFailedEventArgs? failed = null;
        t.ValidationFailed += (_, e) => failed = e;
        var cell = t.GetRow(1)!.GetCell("name")!;
        t.Edit.BeginEdit(cell);
        Assert.False(t.Edit.Commit(string.Empty));
        Assert.Equal(new[] { "required" }, failed!.Errors);
        Assert.Same(cell, t.Edit.EditingCell);
        Assert.False(cell.IsValid);
        t.Edit.Cancel();
        Assert.True(cell.IsValid);
        Assert.Equal("Oli Bob", cell.Value);
    }

    [Fact]
    public void Highlight_validation_commits_and_marks()
    {
        var t = EditableTable("highlight");
        var cell = t.GetRow(1)!.GetCell("age")!;
        t.Edit.BeginEdit(cell);
        Assert.True(t.Edit.Commit("200"));
        Assert.Equal(200, cell.Value);
        Assert.Contains("max:150", cell.ValidationErrors);
        Assert.Contains(cell, t.Validate.InvalidCells);
    }

    [Fact]
    public void Non_editable_cells_do_not_start_editing()
    {
        var t = EditableTable();
        Assert.False(t.Edit.BeginEdit(t.GetRow(1)!.GetCell("col")!));
    }

    [Fact]
    public void Validators_match_upstream_rules()
    {
        var t = TestData.PeopleTable();
        var cell = t.GetRow(1)!.GetCell("name")!;
        IReadOnlyList<string> V(object? value, params string[] validators)
        {
            t.GetColumn("name")!.Definition.Validators = validators;
            return t.Validate.Validate(cell, value);
        }

        Assert.Empty(V("12", "integer"));
        Assert.NotEmpty(V("1.5", "integer"));
        Assert.Empty(V("1.5", "float"));
        Assert.NotEmpty(V("2", "float"));
        Assert.Empty(V(string.Empty, "integer", "min:5")); // empty passes everything but required
        Assert.Empty(V("abc", "string"));
        Assert.NotEmpty(V("12", "string"));
        Assert.Empty(V("ab1", "alphanumeric"));
        Assert.Empty(V("red", "in:red|green"));
        Assert.NotEmpty(V("blue", "in:red|green"));
        Assert.NotEmpty(V("Mary May", "unique"));
        Assert.Empty(V("Someone", "unique"));
        Assert.Empty(V("Hello", "starts:he", "ends:LO", "regex:^H"));
    }

    [Fact]
    public void Undo_redo_cell_edits_and_row_add_delete()
    {
        var t = EditableTable();
        var cell = t.GetRow(1)!.GetCell("name")!;
        cell.SetValue("X");
        Assert.True(t.History.Undo());
        Assert.Equal("Oli Bob", t.GetRow(1)!.GetValue("name"));
        Assert.True(t.History.Redo());
        Assert.Equal("X", t.GetRow(1)!.GetValue("name"));

        t.AddRow(TestData.Row(("id", 99)));
        Assert.Equal(6, t.GetDataCount());
        t.History.Undo();
        Assert.Equal(5, t.GetDataCount());
        t.History.Redo();
        Assert.Equal(6, t.GetDataCount());

        t.DeleteRow(t.GetRow(3)!);
        t.History.Undo();
        Assert.Equal(new object?[] { 1, 2, 3, 4, 5, 99 }, t.Ids());
        // The restored row is a new object; history still works on it.
        t.GetRow(3)!.GetCell("name")!.SetValue("Y");
        t.History.Undo();
        Assert.Equal("Christine Lobowski", t.GetRow(3)!.GetValue("name"));
        Assert.True(t.History.CanRedo);
    }

    [Fact]
    public void SetData_clears_history()
    {
        var t = EditableTable();
        t.GetRow(1)!.GetCell("name")!.SetValue("X");
        t.SetData(TestData.People());
        Assert.False(t.History.CanUndo);
    }
}

public class ClipboardExportTests
{
    [Fact]
    public void Copy_uses_selected_rows_when_present_and_escapes()
    {
        var t = TestData.PeopleTable(o => o.SelectableRows = true);
        t.GetRow(2)!.Select();
        Assert.Equal("Name\tAge\tColor\tDOB\tRating\nMary May\t1\tblue\t14/05/1982\t4", t.Clipboard.CopyText());
        t.GetRow(2)!.Update(new Dictionary<string, object?> { ["name"] = "a\tb" });
        Assert.StartsWith("Name", t.Clipboard.CopyText());
        Assert.Contains("\"a\tb\"", t.Clipboard.CopyText());
    }

    [Fact]
    public void Parse_tsv_handles_quotes()
    {
        var rows = Gridulator.Modules.ClipboardModule.ParseTsv("a\t\"b\tc\"\n\"x\"\"y\"\tz");
        Assert.Equal(new[] { "a", "b\tc" }, rows[0]);
        Assert.Equal(new[] { "x\"y", "z" }, rows[1]);
    }

    [Fact]
    public void Paste_insert_maps_headers_and_update_matches_index()
    {
        var t = TestData.PeopleTable();
        var added = t.Clipboard.Paste("Name\tAge\nZed\t33\nAmy\t44");
        Assert.Equal(2, added.Count);
        Assert.Equal("Zed", t.RowManager.Rows[5].GetValue("name")); // upstream addData(data): AddRowPos, default bottom
        Assert.Equal(7, t.GetDataCount());

        var t2 = TestData.PeopleTable(o =>
        {
            o.ClipboardPasteAction = "update";
            o.Columns.Insert(0, new ColumnDefinition("ID", "id"));
        });
        t2.Clipboard.Paste("id\tname\n2\tChanged");
        Assert.Equal("Changed", t2.GetRow(2)!.GetValue("name"));
    }

    [Fact]
    public void Paste_into_poco_table_creates_poco_rows()
    {
        var t = new GridTable(new TableOptions
        {
            AutoColumns = true,
            Data = new[] { new Person { Id = 1, Name = "a", Age = 1 } },
        });
        t.Clipboard.Paste("Id\tName\tAge\n2\tb\t20");
        var p = Assert.IsType<Person>(t.RowManager.Rows[1].Data);
        Assert.Equal(20, p.Age);
    }

    [Fact]
    public void Paste_range_writes_from_focused_cell()
    {
        var t = TestData.PeopleTable(o => o.ClipboardPasteAction = "range");
        var start = t.GetRow(2)!.GetCell("name")!;
        t.Clipboard.Paste("A\t5\nB\t6", start);
        Assert.Equal("A", t.GetRow(2)!.GetValue("name"));
        Assert.Equal(5, t.GetRow(2)!.GetValue("age")); // converted to the existing int type
        Assert.Equal("B", t.GetRow(3)!.GetValue("name"));
    }

    [Fact]
    public void Csv_and_json_export()
    {
        var t = TestData.PeopleTable();
        t.Filter.SetFilter("id", "=", 1);
        Assert.Equal("\"Name\",\"Age\",\"Color\",\"DOB\",\"Rating\"\n\"Oli Bob\",\"12\",\"red\",\"14/05/1982\",\"5\"", t.Export.ToCsv());
        Assert.Equal("[{\"name\":\"Oli Bob\",\"age\":12,\"col\":\"red\",\"dob\":\"14/05/1982\",\"rating\":5}]", t.Export.ToJson(indent: false));
    }

    [Fact]
    public void Accessors_apply_on_export()
    {
        var t = TestData.PeopleTable(o => o.Columns[1].Accessor = (v, d, type, p, c) => type + ":" + JsValue.ToDisplayString(v));
        t.Filter.SetFilter("id", "=", 1);
        Assert.Contains("\"download:12\"", t.Export.ToCsv());
    }
}

public class FormatTests
{
    private static Cell CellWith(object? value, string formatter, ParamBag? p = null)
    {
        var t = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("V", "v") { Formatter = formatter, FormatterParams = p } },
            Data = new[] { TestData.Row(("id", 1), ("v", value), ("other", "label")) },
        });
        return t.GetRow(1)!.GetCell("v")!;
    }

    private static CellContent F(object? value, string formatter, ParamBag? p = null)
    {
        var c = CellWith(value, formatter, p);
        return c.Table.Format.Format(c);
    }

    [Fact]
    public void Money_formatter()
    {
        Assert.Equal("1,234,567.89", F(1234567.891, "money").PlainText);
        Assert.Equal("-£12.50", F(-12.5, "money", new ParamBag { ["symbol"] = "£" }).PlainText);
        Assert.Equal("1.234,50 €", F("1234.5", "money", new ParamBag { ["decimal"] = ",", ["thousand"] = ".", ["symbol"] = " €", ["symbolAfter"] = true }).PlainText);
        Assert.Equal("1235", F(1234.5, "money", new ParamBag { ["precision"] = 0, ["thousand"] = false }).PlainText);
        Assert.Equal("abc", F("abc", "money").PlainText);
    }

    [Fact]
    public void TickCross_formatter()
    {
        Assert.True(((TickCrossContent)F(true, "tickCross")).Value);
        Assert.True(((TickCrossContent)F("1", "tickCross")).Value);
        Assert.False(((TickCrossContent)F(0, "tickCross")).Value);
        Assert.Null(((TickCrossContent)F(null, "tickCross", new ParamBag { ["allowEmpty"] = true })).Value);
        Assert.True(((TickCrossContent)F("yes", "tickCross", new ParamBag { ["allowTruthy"] = true })).Value);
    }

    [Fact]
    public void Progress_star_traffic_formatters()
    {
        var p = (ProgressContent)F(75, "progress", new ParamBag { ["legend"] = true, ["color"] = new[] { "red", "orange", "green" } });
        Assert.Equal(0.75, p.Fraction);
        Assert.Equal("75", p.Legend);
        Assert.Equal(GridColor.Parse("green"), p.Color);
        var s = (StarContent)F(3, "star");
        Assert.Equal(3, s.Value);
        Assert.Equal(5, s.Stars);
        Assert.Equal(5, ((StarContent)F(9, "star")).Value);
        Assert.Equal(GridColor.Parse("red"), ((TrafficLightContent)F(10, "traffic")).Color);
    }

    [Fact]
    public void Link_lookup_datetime_html_array_json()
    {
        var link = (TextContent)F("example.com", "link", new ParamBag { ["urlPrefix"] = "https://", ["labelField"] = "other" });
        Assert.Equal("label", link.Text);
        Assert.Equal("https://example.com", link.Url);
        Assert.Equal("High", F("h", "lookup", new ParamBag { ["h"] = "High" }).PlainText);
        Assert.Equal("05/14/1982", F("1982-05-14 10:00:00", "datetime", new ParamBag { ["outputFormat"] = "MM/dd/yyyy" }).PlainText);
        Assert.Equal("bad", F("x", "datetime", new ParamBag { ["invalidPlaceholder"] = "bad" }).PlainText);
        Assert.Equal("Bold & co", F("<b>Bold</b> &amp; co", "html").PlainText);
        Assert.Equal("1|2", F(new[] { 1, 2 }, "array", new ParamBag { ["delimiter"] = "|" }).PlainText);
        Assert.Equal("[1,2]", F(new[] { 1, 2 }, "json", new ParamBag { ["multiline"] = false }).PlainText);
    }

    [Fact]
    public void Custom_formatter_function_wins()
    {
        var t = TestData.PeopleTable(o => o.Columns[0].FormatterFunction = (c, p) => CellContent.FromText("X" + c.Value));
        Assert.Equal("XOli Bob", t.Format.FormatText(t.GetRow(1)!.GetCell("name")!));
    }
}

public class MutatorLocalizeTests
{
    [Fact]
    public void Mutator_runs_on_load_and_edit()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.Columns[0].Mutator = (v, d, type, p, c) => JsValue.ToDisplayString(v).ToUpperInvariant();
            o.Columns[0].Editor = "input";
        });
        Assert.Equal("OLI BOB", t.GetRow(1)!.GetValue("name"));
        var cell = t.GetRow(1)!.GetCell("name")!;
        t.Edit.BeginEdit(cell);
        t.Edit.Commit("abc");
        Assert.Equal("ABC", cell.Value);
    }

    [Fact]
    public void Locale_strings_fall_back()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.Locale = "ja-JP";
            o.GroupBy = new[] { "rating" };
        });
        Assert.Equal("ja", t.Localize.Locale);
        Assert.Equal("次へ", t.Localize.Text("pagination|next"));
        Assert.Equal("4 (2 件)", t.Groups.Groups[1].HeaderText);
        t.Localize.SetLocale("fr");
        Assert.Equal("Next", t.Localize.Text("pagination|next"));
    }
}
