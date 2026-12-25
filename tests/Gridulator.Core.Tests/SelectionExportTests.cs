using Gridulator.Layout;
using Gridulator.Input;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

// Header checkbox of the rowSelection formatter (Tabulator src/js/modules/SelectRow/extensions/formatters/rowSelection.js).
public class HeaderSelectionCheckboxTests
{
    private static (GridTable T, GridController C) Setup(Func<Row, bool>? check = null)
    {
        var t = TestData.PeopleTable(o =>
        {
            o.SelectableRows = true;
            if (check is not null) o.SelectableRowsCheck = check;
            o.Columns.Insert(0, new ColumnDefinition("", null) { Formatter = "rowSelection", HeaderSort = false });
            foreach (var c in o.Columns) c.Width = 100;
        });
        var v = new GridView(t);
        v.SetViewport(800, 400);
        return (t, new GridController(v, new FakeHost()));
    }

    private static void ClickHeaderCheckbox(GridController c)
    {
        c.PointerDown(50, 5, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerUp(50, 5, PointerButton.Left, KeyModifiers.None);
    }

    [Fact]
    public void Header_checkbox_selects_all_then_deselects_all()
    {
        var (t, c) = Setup();
        ClickHeaderCheckbox(c);
        Assert.Equal(5, t.Selection.SelectedRows.Count);
        Assert.True(t.Selection.HeaderCheckState());
        ClickHeaderCheckbox(c);
        Assert.Empty(t.Selection.SelectedRows);
    }

    [Fact]
    public void Header_checkbox_deselects_when_unselectable_rows_keep_it_indeterminate()
    {
        // #21. Upstream: the header checkbox calls deselectRow() when selectedRows.length > 0, otherwise selectRow().
        // With selectableRowsCheck blocking a row, "select all" leaves the checkbox indeterminate (upstream compares
        // with all rows), and the next click must clear the selection rather than select all again.
        var (t, c) = Setup(row => !Equals(row.Index, 3));
        ClickHeaderCheckbox(c);
        Assert.Equal(4, t.Selection.SelectedRows.Count);
        Assert.Null(t.Selection.HeaderCheckState());
        ClickHeaderCheckbox(c);
        Assert.Empty(t.Selection.SelectedRows);
        Assert.False(t.Selection.HeaderCheckState());
    }

    [Fact]
    public void Header_checkbox_deselects_when_only_some_rows_are_selected()
    {
        // Upstream: any selection (indeterminate) is cleared by the header checkbox.
        var (t, c) = Setup();
        t.Selection.Select(t.GetRow(2)!);
        ClickHeaderCheckbox(c);
        Assert.Empty(t.Selection.SelectedRows);
    }
}

// Tabulator src/js/modules/Download/defaults/downloaders/json.js: the JSON downloader writes the same export columns as
// the CSV one (Export.columnVisCheck: visible columns with a field, unless the "download" column option says otherwise).
public class JsonExportColumnTests
{
    [Fact]
    public void Json_export_omits_hidden_columns_and_download_false_columns_like_csv()
    {
        // #42
        var t = TestData.PeopleTable(o =>
        {
            o.Columns[2].Download = false; // col
            o.Columns[3].Visible = false;  // dob
        });
        t.Filter.SetFilter("id", "=", 1);
        Assert.Equal("[{\"name\":\"Oli Bob\",\"age\":12,\"rating\":5}]", t.Export.ToJson(indent: false));
        Assert.Equal("\"Name\",\"Age\",\"Rating\"\n\"Oli Bob\",\"12\",\"5\"", t.Export.ToCsv());
    }

    [Fact]
    public void Json_export_follows_runtime_hide_and_show_and_column_order()
    {
        var t = TestData.PeopleTable();
        t.Filter.SetFilter("id", "=", 1);
        t.GetColumn("name")!.Hide();
        t.MoveColumn(t.GetColumn("rating")!, t.GetColumn("age")!, after: false);
        Assert.Equal("[{\"rating\":5,\"age\":12,\"col\":\"red\",\"dob\":\"14/05/1982\"}]", t.Export.ToJson(indent: false));
        t.GetColumn("name")!.Show();
        Assert.Contains("\"name\":\"Oli Bob\"", t.Export.ToJson(indent: false));
    }

    [Fact]
    public void Json_export_skips_columns_without_a_field()
    {
        var t = TestData.PeopleTable(o => o.Columns.Insert(0, new ColumnDefinition("", null) { Formatter = "rowSelection" }));
        t.Filter.SetFilter("id", "=", 1);
        Assert.StartsWith("[{\"name\":", t.Export.ToJson(indent: false));
    }
}

// Tabulator src/js/core/column/Column.js show(): a column without a width yet calls reinitializeWidth().
public class ShowColumnWidthTests
{
    [Theory]
    [InlineData(LayoutMode.FitData)]
    [InlineData(LayoutMode.FitDataStretch)]
    [InlineData(LayoutMode.FitColumns)]
    public void Showing_a_column_defined_hidden_gives_it_a_width(LayoutMode layout)
    {
        var t = TestData.PeopleTable(o =>
        {
            o.Layout = layout;
            o.Columns[2].Visible = false;
        });
        var v = new GridView(t);
        v.SetViewport(1000, 400);
        var name = t.GetColumn("name")!.Width;
        t.GetColumn("col")!.Show();
        Assert.True(t.GetColumn("col")!.Width > 0);
        if (layout == LayoutMode.FitData) Assert.Equal(name, t.GetColumn("name")!.Width); // other widths are not recomputed
    }
}
