// Behaviour checked against Tabulator (MIT) src/js/modules/ResponsiveLayout/ResponsiveLayout.js (update,
// initializeResponsivity, generateCollapsedRowData) and the responsiveCollapse formatter.
using Gridulator.Input;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

public class ResponsiveLayoutTests
{
    // Columns name age col dob rating, 100 wide each (500 in all).
    private static (GridTable T, GridView V, GridController C) Setup(double width, Action<TableOptions>? configure = null)
    {
        var t = TestData.PeopleTable(o =>
        {
            foreach (var c in o.Columns) c.Width = 100;
            o.ResponsiveLayout = ResponsiveLayoutMode.Hide;
            configure?.Invoke(o);
        });
        var v = new GridView(t);
        v.SetViewport(width, 300);
        v.Update();
        return (t, v, new GridController(v, new FakeHost()));
    }

    private static string[] Visible(GridTable t) => t.Columns.VisibleLeaves.Select(c => c.Field ?? "-").ToArray();

    [Fact]
    public void Columns_are_hidden_from_the_last_while_they_do_not_fit_and_shown_again_with_room()
    {
        var (t, v, _) = Setup(350);
        Assert.Equal(new[] { "name", "age", "col" }, Visible(t));

        v.SetViewport(450, 300);
        v.Update();
        Assert.Equal(new[] { "name", "age", "col", "dob" }, Visible(t));

        v.SetViewport(800, 300);
        v.Update();
        Assert.Equal(new[] { "name", "age", "col", "dob", "rating" }, Visible(t));
    }

    [Fact]
    public void Higher_responsive_numbers_are_hidden_first_and_zero_never()
    {
        // Upstream sorts by responsive (highest first), then from the last column; responsive 0 is left out.
        var (t, _, _) = Setup(150, o =>
        {
            o.Columns[0].Responsive = 0;
            o.Columns[1].Responsive = 3;
        });
        Assert.Equal(new[] { "name" }, Visible(t));

        var (t2, _, _) = Setup(450, o => o.Columns[1].Responsive = 3);
        Assert.Equal(new[] { "name", "col", "dob", "rating" }, Visible(t2));
    }

    [Fact]
    public void A_column_the_user_shows_again_is_no_longer_hidden_by_the_layout()
    {
        var (t, v, _) = Setup(350);
        var events = new List<string>();
        t.ColumnVisibilityChanged += (_, e) => events.Add(e.Column.Field + ":" + e.Column.Visible);
        t.GetColumn("rating")!.Show();
        v.Update();
        Assert.Contains("rating", Visible(t));
        Assert.Equal(new[] { "rating:True" }, events);
    }

    [Fact]
    public void FitColumns_compares_the_minimum_widths_with_the_table_width()
    {
        // Upstream getFlexBaseWidth: each visible column needs max(width, minWidth).
        var (t, _, _) = Setup(350, o =>
        {
            o.Layout = LayoutMode.FitColumns;
            foreach (var c in o.Columns)
            {
                c.Width = null;
                c.MinWidth = 100;
            }
        });
        Assert.Equal(new[] { "name", "age", "col" }, Visible(t));
        Assert.Equal(350, t.Columns.VisibleLeaves.Sum(c => c.Width));
    }

    [Fact]
    public void Collapse_lists_the_hidden_columns_under_each_row_and_the_toggle_closes_it()
    {
        var (t, v, c) = Setup(380, o =>
        {
            o.ResponsiveLayout = ResponsiveLayoutMode.Collapse;
            o.Columns.Insert(0, new ColumnDefinition("", "toggle") { Formatter = "responsiveCollapse", Width = 30, Responsive = 0, HeaderSort = false });
        });
        Assert.Equal(new[] { "toggle", "name", "age", "col" }, Visible(t));
        var row = t.GetRow(1)!;
        Assert.Equal(v.RowHeight + (2 * v.RowHeight) + 11, v.GetRowHeight(row));
        Assert.Equal(v.RowHeight, v.GetCellHeight(row));

        // The list is below the cells: not a cell.
        var listY = v.GetRowViewTop(0) + v.RowHeight + 8;
        Assert.Equal(HitArea.EmptyBody, v.HitTest(150, listY).Area);

        var canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        Assert.Contains(canvas.Texts, x => x == "DOB");
        Assert.Contains(canvas.Texts, x => x == "14/05/1982");

        // The toggle closes the row's list.
        c.PointerDown(15, v.GetRowViewTop(0) + 5, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerUp(15, v.GetRowViewTop(0) + 5, PointerButton.Left, KeyModifiers.None);
        v.Update();
        Assert.Equal(v.RowHeight, v.GetRowHeight(row));
        Assert.IsType<GlyphContent>(t.Format.Format(row.GetCell("toggle")!));
        Assert.Equal(GlyphKind.Expand, ((GlyphContent)t.Format.Format(row.GetCell("toggle")!)).Kind);
    }

    [Fact]
    public void The_collapse_toggle_column_shows_only_while_columns_are_hidden()
    {
        var (t, v, _) = Setup(800, o =>
        {
            o.ResponsiveLayout = ResponsiveLayoutMode.Collapse;
            o.Columns.Insert(0, new ColumnDefinition("", "toggle") { Formatter = "responsiveCollapse", Width = 30, Responsive = 0 });
        });
        Assert.DoesNotContain("toggle", Visible(t));
        Assert.Equal(v.RowHeight, v.GetRowHeight(t.GetRow(1)!));

        v.SetViewport(300, 300);
        v.Update();
        Assert.Contains("toggle", Visible(t));
    }

    [Fact]
    public void Collapse_can_start_closed()
    {
        var (t, v, _) = Setup(380, o =>
        {
            o.ResponsiveLayout = ResponsiveLayoutMode.Collapse;
            o.ResponsiveLayoutCollapseStartOpen = false;
        });
        Assert.Equal(v.RowHeight, v.GetRowHeight(t.GetRow(1)!));
    }
}
