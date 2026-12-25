using Gridulator.Data;
using Gridulator.Layout;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

/// <summary>
/// Calc row formatting. Upstream ColumnCalcs.generateRow gives every calc cell a mock column whose formatter is the
/// column's <c>topCalcFormatter</c>/<c>bottomCalcFormatter</c> (looked up like <c>formatter</c>, params from
/// <c>*CalcFormatterParams</c> or {}), and otherwise "plaintext": the column's own <c>formatter</c> is not used.
/// </summary>
public class CalcFormatterTests
{
    private static readonly ParamBag Dollars = new ParamBag().With("symbol", "$").With("thousand", ",").With("precision", 2);

    private static List<string> PaintedTexts(GridTable t)
    {
        var v = new GridView(t);
        v.SetViewport(900, 400);
        var canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        return canvas.Texts;
    }

    [Fact]
    public void Calc_rows_do_not_use_the_column_formatter_by_default()
    {
        // Upstream: without bottomCalcFormatter the calc cell uses "plaintext", even when the column has a formatter.
        var t = TestData.PeopleTable(o =>
        {
            o.Columns[1].Formatter = "money";
            o.Columns[1].FormatterParams = Dollars;
            o.Columns[1].BottomCalc = "sum";
        });

        var content = t.Format.FormatCalc(t.Calcs.BottomRow!, t.GetColumn("age")!);
        Assert.Equal("196", content.PlainText);
        Assert.Contains("196", PaintedTexts(t));
        Assert.Contains("$12.00", PaintedTexts(t)); // data cells keep the column formatter
    }

    [Fact]
    public void Bottom_calc_formatter_by_name_with_params_formats_the_calc_value()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.Columns[1].BottomCalc = "sum";
            o.Columns[1].BottomCalcFormatter = "money";
            o.Columns[1].BottomCalcFormatterParams = Dollars;
        });

        Assert.Equal("$196.00", t.Format.FormatCalc(t.Calcs.BottomRow!, t.GetColumn("age")!).PlainText);
        var texts = PaintedTexts(t);
        Assert.Contains("$196.00", texts);
        Assert.DoesNotContain("196", texts);
        Assert.Equal(196.0, Convert.ToDouble(t.Calcs.BottomRow!.GetValue(t.GetColumn("age")!), System.Globalization.CultureInfo.InvariantCulture)); // the value stays raw
    }

    [Fact]
    public void Top_and_bottom_calc_formatters_are_independent()
    {
        // Upstream generateRow(pos) reads column.definition[pos + "CalcFormatter"].
        var t = TestData.PeopleTable(o =>
        {
            o.Columns[1].TopCalc = "max";
            o.Columns[1].BottomCalc = "sum";
            o.Columns[1].BottomCalcFormatter = "money";
        });
        var age = t.GetColumn("age")!;

        Assert.Equal("125", t.Format.FormatCalc(t.Calcs.TopRow!, age).PlainText);
        Assert.Equal("196.00", t.Format.FormatCalc(t.Calcs.BottomRow!, age).PlainText); // money without params: precision 2
    }

    [Fact]
    public void Calc_formatter_function_gets_a_calc_cell_and_takes_precedence_over_the_name()
    {
        // Upstream lookupFormatter accepts a function; it is called with a cell component of the calc row, whose
        // getValue() is the calc value and getData() the calc row data.
        Cell? seen = null;
        ParamBag? seenParams = null;
        var t = TestData.PeopleTable(o =>
        {
            o.Columns[1].TopCalc = "sum";
            o.Columns[1].TopCalcFormatter = "money";
            o.Columns[1].TopCalcFormatterParams = new ParamBag().With("unit", "years");
            o.Columns[1].TopCalcFormatterFunction = (cell, p) =>
            {
                seen = cell;
                seenParams = p;
                return CellContent.FromText($"Total {cell.Value} {p.GetString("unit")}");
            };
        });
        var age = t.GetColumn("age")!;
        var top = t.Calcs.TopRow!;

        Assert.Equal("Total 196 years", t.Format.FormatCalc(top, age).PlainText);
        Assert.Same(top, seen!.CalcRow);
        Assert.Same(age, seen.Column);
        Assert.Equal("years", seenParams!.GetString("unit"));
        var data = Assert.IsAssignableFrom<IDictionary<string, object?>>(seen.Row.Data);
        Assert.Equal(top.GetValue(age), data["age"]);
        Assert.Null(t.GetRow(1)!.GetCell(age).CalcRow); // data cells are not calc cells
        Assert.DoesNotContain(t.GetRows(), r => r == seen.Row); // the stand-in row is not a table row
    }

    [Fact]
    public void Calc_formatter_runs_for_columns_without_a_calculation()
    {
        // Upstream generateRow creates a cell (and formats it) for every column; a column without a calc has an
        // undefined value.
        var t = TestData.PeopleTable(o =>
        {
            o.Columns[1].BottomCalc = "sum";
            o.Columns[0].BottomCalcFormatterFunction = (cell, p) => CellContent.FromText(cell.Value is null ? "Total" : "?");
        });

        Assert.Equal("Total", t.Format.FormatCalc(t.Calcs.BottomRow!, t.GetColumn("name")!).PlainText);
        Assert.Contains("Total", PaintedTexts(t));
        Assert.Equal(string.Empty, t.Format.FormatCalc(t.Calcs.BottomRow!, t.GetColumn("col")!).PlainText);
    }

    [Fact]
    public void Group_calc_rows_use_the_calc_formatter()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.GroupBy = new[] { "rating" };
            o.ColumnCalcs = ColumnCalcsMode.Group;
            o.Columns[1].BottomCalc = "sum";
            o.Columns[1].BottomCalcFormatter = "money";
            o.Columns[1].BottomCalcFormatterParams = Dollars;
        });

        var four = t.Groups.AllGroups().Single(g => Equals(g.Key, 4));
        Assert.Equal("$43.00", t.Format.FormatCalc(four.BottomCalc!, t.GetColumn("age")!).PlainText);
        Assert.Contains("$43.00", PaintedTexts(t));
    }

    [Fact]
    public void Calc_value_change_updates_the_formatted_text()
    {
        var t = TestData.PeopleTable(o =>
        {
            o.Columns[1].BottomCalc = "sum";
            o.Columns[1].BottomCalcFormatter = "money";
            o.Columns[1].BottomCalcFormatterParams = Dollars;
        });
        t.GetRow(1)!.GetCell("age")!.SetValue(1012);

        Assert.Equal("$1,196.00", t.Format.FormatCalc(t.Calcs.BottomRow!, t.GetColumn("age")!).PlainText);
    }

    [Fact]
    public void Fit_to_data_measures_the_formatted_calc_text_in_bold()
    {
        // Upstream fitToData measures the rendered calc cells (formatted, bold .tabulator-calcs).
        var t = new GridTable(new TableOptions
        {
            Layout = LayoutMode.FitData,
            Data = Enumerable.Range(1, 5).Select(i => TestData.Row(("id", i), ("v", 999))).ToList(),
            Columns = new List<ColumnDefinition>
            {
                new("V", "v") { BottomCalc = "sum", BottomCalcFormatter = "money", BottomCalcFormatterParams = Dollars },
            },
        });
        ColumnLayout.Apply(t, 800, ApproximateTextMeasurer.Instance, force: true);

        var bold = ApproximateTextMeasurer.Instance.MeasureWidth("$4,995.00", t.Theme.CellFont.With(bold: true));
        Assert.Equal(Math.Ceiling(bold + (2 * t.Theme.CellPaddingX) + 1), t.GetColumn("v")!.Width);
    }
}
