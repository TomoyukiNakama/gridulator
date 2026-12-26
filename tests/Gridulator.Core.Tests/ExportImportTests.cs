using System.IO.Compression;
using System.Text;
using Gridulator.Modules;

namespace Gridulator.Core.Tests;

// Export list, HTML, JSON Lines and xlsx (Tabulator src/js/modules/Export/Export.js, Download/defaults/downloaders/)
// and import (src/js/modules/Import/Import.js, defaults/importers/).
public class ExportListTests
{
    private static GridTable Grouped(Action<TableOptions>? configure = null) => TestData.PeopleTable(o =>
    {
        o.Columns = new List<ColumnDefinition>
        {
            new("Name", "name"),
            new("Details", null)
            {
                Columns = new List<ColumnDefinition> { new("Age", "age") { BottomCalc = "sum" }, new("Color", "col") },
            },
        };
        configure?.Invoke(o);
    });

    [Fact]
    public void Column_groups_make_two_header_rows_with_spans()
    {
        // Upstream headersToExportRows: the group title spans its columns; a column beside a group spans both rows.
        var list = Grouped().Export.GetExportList();
        var headers = list.Where(r => r.Kind == ExportRowKind.Header).ToList();
        Assert.Equal(2, headers.Count);
        Assert.Equal("Name", headers[0].Cells[0]!.Text);
        Assert.Equal(2, headers[0].Cells[0]!.RowSpan);
        Assert.Equal("Details", headers[0].Cells[1]!.Text);
        Assert.Equal(2, headers[0].Cells[1]!.ColumnSpan);
        Assert.Equal(2, headers[0].Cells[1]!.Depth);
        Assert.Null(headers[0].Cells[2]);
        Assert.Null(headers[1].Cells[0]);
        Assert.Equal("Age", headers[1].Cells[1]!.Text);
        Assert.Equal("Color", headers[1].Cells[2]!.Text);
    }

    [Fact]
    public void ColumnGroups_false_uses_one_header_row_of_column_titles()
    {
        var list = Grouped().Export.GetExportList(new ExportOptions { ColumnGroups = false });
        var header = Assert.Single(list, r => r.Kind == ExportRowKind.Header);
        Assert.Equal(new[] { "Name", "Age", "Color" }, header.Cells.Select(c => c!.Text));
    }

    [Fact]
    public void Body_has_data_rows_and_the_bottom_calc_row()
    {
        var list = Grouped().Export.GetExportList(new ExportOptions { ColumnHeaders = false });
        Assert.Equal(6, list.Count);
        Assert.All(list.Take(5), r => Assert.Equal(ExportRowKind.Row, r.Kind));
        Assert.Equal("Oli Bob", list[0].Cells[0]!.Value);
        Assert.Equal(12, list[0].Cells[1]!.Value);
        Assert.Equal(ExportRowKind.Calc, list[5].Kind);
        Assert.Equal(196.0, Convert.ToDouble(list[5].Cells[1]!.Value, System.Globalization.CultureInfo.InvariantCulture));
        Assert.DoesNotContain(Grouped().Export.GetExportList(new ExportOptions { ColumnHeaders = false, ColumnCalcs = false }),
            r => r.Kind == ExportRowKind.Calc);
    }

    [Fact]
    public void Row_groups_add_a_group_row_spanning_every_column()
    {
        // Upstream bodyToExportRows: a group row is one cell with width = the number of columns; its value is the key.
        var t = TestData.PeopleTable(o => o.GroupBy = new List<string> { "rating" });
        var list = t.Export.GetExportList(new ExportOptions { ColumnHeaders = false });
        var group = list[0];
        Assert.Equal(ExportRowKind.Group, group.Kind);
        Assert.Equal(5, group.Cells[0]!.Value);
        Assert.Equal(5, group.Cells[0]!.ColumnSpan);
        Assert.Contains("5", group.Cells[0]!.Text, StringComparison.Ordinal);
        Assert.Null(group.Cells[1]);
        Assert.Equal(ExportRowKind.Row, list[1].Kind);
        Assert.DoesNotContain(t.Export.GetExportList(new ExportOptions { RowGroups = false }), r => r.Kind == ExportRowKind.Group);
    }

    [Fact]
    public void Active_range_covers_every_page_and_Display_only_the_current_one()
    {
        // Upstream rowLookups.active: getDisplayRows(displayRows.length - 2) skips the page stage.
        var t = TestData.PeopleTable(o =>
        {
            o.Pagination = true;
            o.PaginationSize = 2;
        });
        Assert.Equal(5, t.Export.GetExportList(new ExportOptions { ColumnHeaders = false }).Count);
        Assert.Equal(2, t.Export.GetExportList(new ExportOptions { ColumnHeaders = false, Range = ExportRowRange.Display }).Count);
    }

    [Fact]
    public void Selected_and_All_ranges()
    {
        var t = TestData.PeopleTable(o => o.SelectableRows = true);
        t.Filter.SetFilter("age", ">", 20);
        t.Selection.Select(t.GetRow(5)!);
        var selected = t.Export.GetExportList(new ExportOptions { ColumnHeaders = false, Range = ExportRowRange.Selected });
        Assert.Equal("Margret Marmajuke", Assert.Single(selected).Cells[0]!.Value);
        Assert.Equal(5, t.Export.GetExportList(new ExportOptions { ColumnHeaders = false, Range = ExportRowRange.All }).Count);
        Assert.Equal(2, t.Export.GetExportList(new ExportOptions { ColumnHeaders = false }).Count);
    }

    [Fact]
    public void Frozen_rows_are_exported_first()
    {
        // Differs from upstream: the FrozenRows display handler removes frozen rows, so upstream leaves them out.
        var t = TestData.PeopleTable(o => o.FrozenRows = 1);
        var list = t.Export.GetExportList(new ExportOptions { ColumnHeaders = false });
        Assert.Equal(5, list.Count);
        Assert.Equal("Oli Bob", list[0].Cells[0]!.Value);
    }

    [Fact]
    public void Text_is_the_formatter_output_and_Value_the_accessed_value()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.Columns[1].Formatter = "money";
            o.Columns[1].FormatterParams = new Gridulator.Data.ParamBag { ["symbol"] = "$" };
            o.Columns[0].Accessor = (v, d, type, p, c) => type == "download" ? "x" + v : v;
        });
        var row = t.Export.GetExportList(new ExportOptions { ColumnHeaders = false })[0];
        Assert.Equal("xOli Bob", row.Cells[0]!.Value);
        Assert.Equal(12, row.Cells[1]!.Value);
        Assert.Equal("$12.00", row.Cells[1]!.Text);
    }

    [Fact]
    public void Tree_children_are_indented_and_DataTree_false_leaves_them_out()
    {
        var t = new GridTable(new TableOptions
        {
            DataTree = true,
            DataTreeStartExpanded = true,
            Columns = new List<ColumnDefinition> { new("Name", "name") },
            Data = new List<Dictionary<string, object?>>
            {
                TestData.Row(("name", "parent"), ("_children", new List<object> { TestData.Row(("name", "child")) })),
            },
        });
        var list = t.Export.GetExportList(new ExportOptions { ColumnHeaders = false });
        Assert.Equal(2, list.Count);
        Assert.Equal(1, list[1].Indent);
        Assert.Single(t.Export.GetExportList(new ExportOptions { ColumnHeaders = false, DataTree = false }));
    }
}

public class HtmlJsonLinesExportTests
{
    [Fact]
    public void Html_has_a_header_and_encoded_cells()
    {
        var t = TestData.PeopleTable();
        t.UpdateRow(t.GetRow(1)!, new Dictionary<string, object?> { ["name"] = "<b>&" });
        var html = t.Export.ToHtml();
        Assert.StartsWith("<table class=\"tabulator-print-table\"><thead><tr><th>Name</th><th>Age</th>", html, StringComparison.Ordinal);
        Assert.Contains("<tr class=\"tabulator-print-table-row\"><td>&lt;b&gt;&amp;</td><td>12</td>", html, StringComparison.Ordinal);
        Assert.EndsWith("</tbody></table>", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Html_writes_column_group_spans_and_group_rows()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.GroupBy = new List<string> { "rating" };
            o.Columns = new List<ColumnDefinition>
            {
                new("Name", "name"),
                new("Details", null) { Columns = new List<ColumnDefinition> { new("Age", "age"), new("Color", "col") } },
            };
        });
        var html = t.Export.ToHtml();
        Assert.Contains("<th rowspan=\"2\">Name</th><th colspan=\"2\">Details</th></tr><tr><th>Age</th><th>Color</th>", html, StringComparison.Ordinal);
        Assert.Contains("<tr class=\"tabulator-print-table-row tabulator-print-table-group tabulator-group-level-0 tabulator-group-visible\"><td colspan=\"3\">", html, StringComparison.Ordinal);
    }

    [Fact]
    public void Html_FormatCells_false_writes_values()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.Columns[1].Formatter = "money";
        });
        Assert.Contains("<td>12.00</td>", t.Export.ToHtml(), StringComparison.Ordinal);
        Assert.Contains("<td>12</td>", t.Export.ToHtml(new ExportOptions { FormatCells = false }), StringComparison.Ordinal);
    }

    [Fact]
    public void Json_lines_writes_one_object_per_line()
    {
        var t = TestData.PeopleTable();
        var lines = t.Export.ToJsonLines().Split('\n');
        Assert.Equal(5, lines.Length);
        Assert.Equal("{\"name\":\"Oli Bob\",\"age\":12,\"col\":\"red\",\"dob\":\"14/05/1982\",\"rating\":5}", lines[0]);
    }
}

public class XlsxExportTests
{
    private static Dictionary<string, string> Unzip(byte[] bytes)
    {
        using var zip = new ZipArchive(new MemoryStream(bytes), ZipArchiveMode.Read);
        return zip.Entries.ToDictionary(e => e.FullName, e =>
        {
            using var r = new StreamReader(e.Open(), Encoding.UTF8);
            return r.ReadToEnd();
        });
    }

    [Fact]
    public void Workbook_has_the_parts_Excel_needs()
    {
        var parts = Unzip(TestData.PeopleTable().Export.ToXlsx(sheetName: "People"));
        Assert.Contains("[Content_Types].xml", parts.Keys);
        Assert.Contains("_rels/.rels", parts.Keys);
        Assert.Contains("xl/_rels/workbook.xml.rels", parts.Keys);
        Assert.Contains("xl/styles.xml", parts.Keys);
        Assert.Contains("<sheet name=\"People\" sheetId=\"1\" r:id=\"rId1\"/>", parts["xl/workbook.xml"], StringComparison.Ordinal);
        foreach (var xml in parts.Values) System.Xml.Linq.XDocument.Parse(xml);
    }

    [Fact]
    public void Cells_keep_their_types()
    {
        var t = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("Text", "s"), new("Number", "n"), new("Flag", "b"), new("Date", "d"), new("When", "w") },
            Data = new List<Dictionary<string, object?>>
            {
                TestData.Row(("s", "a<b"), ("n", 1.5), ("b", true), ("d", new DateTime(2024, 1, 2)), ("w", new DateTime(2024, 1, 2, 12, 0, 0))),
            },
        });
        var sheet = Unzip(t.Export.ToXlsx())["xl/worksheets/sheet1.xml"];
        Assert.Contains("<c r=\"A1\" t=\"inlineStr\"><is><t xml:space=\"preserve\">Text</t></is></c>", sheet, StringComparison.Ordinal);
        Assert.Contains("<c r=\"A2\" t=\"inlineStr\"><is><t xml:space=\"preserve\">a&lt;b</t></is></c>", sheet, StringComparison.Ordinal);
        Assert.Contains("<c r=\"B2\"><v>1.5</v></c>", sheet, StringComparison.Ordinal);
        Assert.Contains("<c r=\"C2\" t=\"b\"><v>1</v></c>", sheet, StringComparison.Ordinal);
        Assert.Contains("<c r=\"D2\" s=\"1\"><v>45293</v></c>", sheet, StringComparison.Ordinal);
        Assert.Contains("<c r=\"E2\" s=\"2\"><v>45293.5</v></c>", sheet, StringComparison.Ordinal);
    }

    [Fact]
    public void Spanning_header_cells_are_merged()
    {
        var t = TestData.PeopleTable(o => o.Columns = new List<ColumnDefinition>
        {
            new("Name", "name"),
            new("Details", null) { Columns = new List<ColumnDefinition> { new("Age", "age"), new("Color", "col") } },
        });
        var sheet = Unzip(t.Export.ToXlsx())["xl/worksheets/sheet1.xml"];
        Assert.Contains("<mergeCells count=\"2\"><mergeCell ref=\"A1:A2\"/><mergeCell ref=\"B1:C1\"/></mergeCells>", sheet, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a/b")]
    [InlineData("12345678901234567890123456789012")]
    public void Bad_sheet_names_throw(string name) =>
        Assert.Throws<ArgumentException>(() => TestData.PeopleTable().Export.ToXlsx(sheetName: name));

    [Theory]
    [InlineData(0, 0, "A1")]
    [InlineData(25, 9, "Z10")]
    [InlineData(26, 0, "AA1")]
    [InlineData(701, 0, "ZZ1")]
    [InlineData(702, 0, "AAA1")]
    public void Cell_references(int column, int row, string expected) => Assert.Equal(expected, XlsxWriter.Ref(column, row));
}

public class ImportTests
{
    [Fact]
    public void Csv_with_the_title_row_maps_values_to_columns_by_position()
    {
        // Upstream structureArrayToColumns: the first row is dropped when its first value is the first column's title.
        var t = TestData.PeopleTable();
        Assert.True(t.Import.Import("Name,Age\r\n\"Smith, J\",30\nLee,\"4\"\"1\"\n"));
        Assert.Equal(2, t.GetDataCount());
        var first = (IDictionary<string, object?>)t.GetData()[0];
        Assert.Equal("Smith, J", first["name"]);
        Assert.Equal("30", first["age"]);
        Assert.Equal("4\"1", ((IDictionary<string, object?>)t.GetData()[1])["age"]);
    }

    [Fact]
    public void Csv_headers_that_name_columns_map_values_by_name()
    {
        // Differs from upstream (always by position): a header row naming columns maps values to those columns.
        var t = TestData.PeopleTable(o => o.Columns.Insert(0, new ColumnDefinition("", null) { Formatter = "rowSelection" }));
        Assert.True(t.Import.Import("Color,Name\nred,Ann"));
        var row = (IDictionary<string, object?>)Assert.Single(t.GetData());
        Assert.Equal("Ann", row["name"]);
        Assert.Equal("red", row["col"]);
        Assert.True(t.Import.Import("col,age\nblue,4"));
        Assert.Equal("blue", ((IDictionary<string, object?>)Assert.Single(t.GetData()))["col"]);
    }

    [Fact]
    public void Csv_without_the_title_row_keeps_the_first_row()
    {
        var t = TestData.PeopleTable();
        Assert.True(t.Import.Import("Smith,30\nLee,41"));
        Assert.Equal(2, t.GetDataCount());
    }

    [Fact]
    public void Csv_with_AutoColumns_uses_the_first_row_as_fields()
    {
        var t = new GridTable(new TableOptions { AutoColumns = true });
        Assert.True(t.Import.Import("\ufeffcity,pop\nTokyo,14\n\nOsaka,2.7\n"));
        Assert.Equal(new[] { "city", "pop" }, t.Columns.Leaves.Select(c => c.Field));
        Assert.Equal(2, t.GetDataCount());
    }

    [Fact]
    public void Header_and_value_transforms_are_applied()
    {
        var t = new GridTable(new TableOptions
        {
            AutoColumns = true,
            ImportHeaderTransform = (h, all) => ((string)h!).ToLowerInvariant(),
            ImportValueTransform = (v, row) => ((string)v!).Trim(),
        });
        Assert.True(t.Import.Import("CITY\n Tokyo "));
        Assert.Equal("Tokyo", ((IDictionary<string, object?>)t.GetData()[0])["city"]);
    }

    [Fact]
    public void Json_array_of_objects()
    {
        var t = TestData.PeopleTable();
        Assert.True(t.Import.Import("[{\"name\":\"A\",\"age\":3},{\"name\":\"B\"}]", "json"));
        Assert.Equal(2, t.GetDataCount());
        Assert.Equal(3, ((IDictionary<string, object?>)t.GetData()[0])["age"]);
    }

    [Fact]
    public void Invalid_json_raises_ImportError_and_keeps_the_data()
    {
        var t = TestData.PeopleTable();
        string? error = null;
        t.Import.ImportError += (_, e) => error = e;
        Assert.False(t.Import.Import("{\"name\":", "json"));
        Assert.Contains("invalid JSON", error, StringComparison.Ordinal);
        Assert.Equal(5, t.GetDataCount());
        Assert.False(t.Import.Import("{\"name\":\"A\"}", "json"));
        Assert.Contains("array", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Validator_can_reject_the_rows()
    {
        var t = TestData.PeopleTable(o => o.ImportDataValidator = rows => rows.Count > 1 ? "too many" : null);
        string? error = null;
        t.Import.ImportError += (_, e) => error = e;
        Assert.False(t.Import.Import("a,1\nb,2"));
        Assert.Equal("too many", error);
        Assert.Equal(5, t.GetDataCount());
        IReadOnlyList<object>? imported = null;
        t.Import.Imported += (_, d) => imported = d;
        Assert.True(t.Import.Import("a,1"));
        Assert.Single(imported!);
    }

    [Fact]
    public void Typed_table_gets_objects_with_converted_values()
    {
        var t = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("Name", "Name"), new("Age", "Age") },
            Data = new List<Person> { new() { Name = "x", Age = 1 } },
        });
        Assert.True(t.Import.Import("Name,Age\nAnn,33"));
        var p = Assert.IsType<Person>(Assert.Single(t.GetData()));
        Assert.Equal("Ann", p.Name);
        Assert.Equal(33, p.Age);
    }

    [Fact]
    public void ImportArray_reads_rows_like_csv()
    {
        var t = TestData.PeopleTable();
        Assert.True(t.Import.ImportArray(new[] { new object?[] { "Name", "Age" }, new object?[] { "Ann", 33 } }));
        Assert.Equal(33, ((IDictionary<string, object?>)Assert.Single(t.GetData()))["age"]);
    }

    [Fact]
    public void Unknown_format_throws() =>
        Assert.Throws<ArgumentException>(() => TestData.PeopleTable().Import.Import("x", "xml"));

    [Fact]
    public void Exported_csv_imports_back()
    {
        var t = TestData.PeopleTable();
        var csv = t.Export.ToCsv(bom: true);
        var u = TestData.PeopleTable(o => o.Data = null);
        Assert.True(u.Import.Import(csv));
        Assert.Equal(5, u.GetDataCount());
        Assert.Equal("Oli Bob", ((IDictionary<string, object?>)u.GetData()[0])["name"]);
    }
}
