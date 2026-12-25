using Gridulator.Input;
using Gridulator.Layout;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

/// <summary>
/// Fitting a column to its data: the resize handle double-click (upstream modules/ResizeColumns, handle "dblclick" →
/// column.reinitializeWidth(true)) and what Column.fitToData measures.
/// </summary>
public class ColumnFitTests
{
    private static (GridTable T, GridView V, GridController C) Setup(Action<TableOptions> configure)
    {
        var t = TestData.PeopleTable(configure);
        var v = new GridView(t);
        v.SetViewport(800, 300);
        v.Update();
        return (t, v, new GridController(v, new FakeHost()));
    }

    private static double DataFit(GridTable t, string field) =>
        ColumnLayout.InitialWidth(t, t.GetColumn(field)!, 1000, ApproximateTextMeasurer.Instance, force: true);

    private static void DoubleClickHandle(GridView v, GridController c, Column column)
    {
        var x = v.GetColumnViewX(column) + column.Width - 1;
        Assert.Equal(HitArea.ColumnResizeHandle, v.HitTest(x, 5).Area);
        c.PointerDown(x, 5, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerUp(x, 5, PointerButton.Left, KeyModifiers.None);
        c.PointerDown(x, 5, PointerButton.Left, KeyModifiers.None, 2);
        c.PointerUp(x, 5, PointerButton.Left, KeyModifiers.None);
    }

    [Theory]
    [InlineData(LayoutMode.FitData)]
    [InlineData(LayoutMode.FitDataTable)]
    public void Double_click_on_the_resize_handle_fits_a_percentage_column_to_its_data(LayoutMode mode)
    {
        // Upstream reinitializeWidth(true): with force the definition width is ignored and fitToData(true) calls
        // setWidth(widest cell + 1), so a percentage column gets its data width, not its percentage again.
        var (t, v, c) = Setup(o =>
        {
            o.Layout = mode;
            o.Columns[0].Width = "40%";
        });
        var name = t.GetColumn("name")!;
        Assert.Equal(Math.Floor(v.PercentBaseWidth * 0.4), name.Width);
        var resized = 0;
        t.ColumnResized += (_, _) => resized++;

        DoubleClickHandle(v, c, name);

        var expected = Math.Ceiling(ApproximateTextMeasurer.Instance.MeasureWidth("Christine Lobowski", t.Theme.CellFont) + 9);
        Assert.Equal(expected, name.Width);
        Assert.True(name.WidthFixed);
        Assert.Equal(1, resized);

        // setWidth marks the width fixed: a later layout (table resize) no longer applies the percentage.
        v.SetViewport(1200, 300);
        v.Update();
        Assert.Equal(expected, name.Width);
    }

    [Fact]
    public void Double_click_on_the_resize_handle_ignores_a_pixel_width_and_max_initial_width()
    {
        // Upstream: reinitializeWidth(true) skips setWidth(definition.width), and fitToData(force) skips maxInitialWidth.
        var (t, v, c) = Setup(o =>
        {
            o.Layout = LayoutMode.FitData;
            o.Columns[0].Width = 60;
            o.Columns[2].MaxInitialWidth = 45; // above the default MinWidth (40)
        });
        var name = t.GetColumn("name")!;
        DoubleClickHandle(v, c, name);
        Assert.Equal(DataFit(t, "name"), name.Width);
        Assert.True(name.Width > 60);

        var color = t.GetColumn("col")!;
        Assert.Equal(45, color.Width);
        DoubleClickHandle(v, c, color);
        Assert.Equal(DataFit(t, "col"), color.Width);
        Assert.True(color.Width > 45);
    }

    [Fact]
    public void Double_click_does_not_raise_column_resized_when_the_width_does_not_change()
    {
        // Upstream dispatches columnResized only if oldWidth !== getWidth().
        var (t, v, c) = Setup(o => o.Layout = LayoutMode.FitData);
        var name = t.GetColumn("name")!;
        var resized = 0;
        t.ColumnResized += (_, _) => resized++;
        DoubleClickHandle(v, c, name);
        Assert.Equal(0, resized);
        Assert.True(name.WidthFixed);
    }

    [Fact]
    public void Fit_to_data_measures_calc_values_in_bold()
    {
        // Upstream ColumnCalcs.generateRow pushes the calc cells into column.cells, so Column.fitToData measures them,
        // and .tabulator-calcs is font-weight: bold. Here the bottom sum (4995) is wider than any value (999).
        var t = new GridTable(new TableOptions
        {
            Layout = LayoutMode.FitData,
            Data = Enumerable.Range(1, 5).Select(i => TestData.Row(("id", i), ("v", 999))).ToList(),
            Columns = new List<ColumnDefinition> { new("V", "v") { BottomCalc = "sum" } },
        });
        ColumnLayout.Apply(t, 800, ApproximateTextMeasurer.Instance, force: true);

        var bold = ApproximateTextMeasurer.Instance.MeasureWidth("4995", t.Theme.CellFont.With(bold: true));
        Assert.True(bold > ApproximateTextMeasurer.Instance.MeasureWidth("4995", t.Theme.CellFont));
        Assert.Equal(Math.Ceiling(bold + (2 * t.Theme.CellPaddingX) + 1), t.GetColumn("v")!.Width);
    }

    [Fact]
    public void Fit_to_data_measures_frozen_rows()
    {
        // Upstream fitToData measures column.cells, which include the frozen rows' cells.
        var t = TestData.PeopleTable(o => o.Layout = LayoutMode.FitData);
        t.GetRow(3)!.Freeze(); // "Christine Lobowski", the widest name
        ColumnLayout.Apply(t, 800, ApproximateTextMeasurer.Instance, force: true);

        var expected = Math.Ceiling(ApproximateTextMeasurer.Instance.MeasureWidth("Christine Lobowski", t.Theme.CellFont) + 9);
        Assert.Equal(expected, t.GetColumn("name")!.Width);
    }
}
