using Gridulator.Input;
using Gridulator.Layout;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

public class FitDataTableTests
{
    private static GridTable Table(Action<TableOptions>? configure = null) => TestData.PeopleTable(o =>
    {
        o.Layout = LayoutMode.FitDataTable;
        configure?.Invoke(o);
    });

    [Fact]
    public void Table_width_shrinks_to_columns_and_rest_of_view_is_empty()
    {
        // Upstream fitDataTable: columns fit their data and the table element is only as wide as the columns.
        var t = Table();
        var v = new GridView(t);
        v.SetViewport(2000, 300);
        var content = t.Columns.VisibleLeaves.Sum(c => c.Width);
        Assert.True(content < 2000);
        Assert.Equal(content, v.TableWidth);
        Assert.Equal(content, v.HeaderRect.Width);
        Assert.Equal(content, v.BodyRect.Width);
        Assert.Equal(HitArea.None, v.HitTest(content + 5, v.BodyRect.Y + 3).Area);
        Assert.Equal(HitArea.Cell, v.HitTest(content - 5, v.BodyRect.Y + 3).Area);
    }

    [Fact]
    public void Table_width_is_the_view_when_columns_are_wider()
    {
        var t = Table();
        var v = new GridView(t);
        v.SetViewport(100, 300);
        Assert.Equal(100, v.TableWidth);
        Assert.True(v.MaxScrollX > 0);
    }

    [Fact]
    public void FitData_keeps_the_full_view_width()
    {
        var t = TestData.PeopleTable();
        var v = new GridView(t);
        v.SetViewport(2000, 300);
        Assert.Equal(2000, v.TableWidth);
    }

    [Fact]
    public void Desired_width_is_the_column_width_before_the_first_layout()
    {
        var t = Table();
        var v = new GridView(t);
        var desired = v.GetDesiredWidth(double.PositiveInfinity);
        Assert.True(desired > 0);
        Assert.Equal(t.Columns.VisibleLeaves.Sum(c => c.Width), desired);
    }

    [Fact]
    public void Desired_width_changed_is_raised_when_columns_change()
    {
        var t = Table();
        var v = new GridView(t);
        v.SetViewport(2000, 300);
        var raised = 0;
        v.DesiredWidthChanged += (_, _) => raised++;
        t.GetColumn("name")!.SetWidth(300);
        v.Update();
        Assert.Equal(1, raised);
        Assert.Equal(t.Columns.VisibleLeaves.Sum(c => c.Width), v.TableWidth);
    }

    [Fact]
    public void Painter_fills_only_the_table_width()
    {
        var t = Table();
        var v = new GridView(t);
        v.SetViewport(2000, 300);
        var canvas = new BoundsCanvas();
        GridPainter.Paint(canvas, v);
        Assert.True(canvas.MaxRight <= v.TableWidth + 0.5, $"painted up to {canvas.MaxRight}, table {v.TableWidth}");
    }

    private sealed class BoundsCanvas : IGridCanvas
    {
        public double MaxRight { get; private set; }

        public double MeasureWidth(string text, GridFont font) => ApproximateTextMeasurer.Instance.MeasureWidth(text, font);

        public double LineHeight(GridFont font) => ApproximateTextMeasurer.Instance.LineHeight(font);

        public void FillRectangle(GridRect rect, GridColor color) => MaxRight = Math.Max(MaxRight, rect.Right);

        public void DrawRectangle(GridRect rect, GridColor color, double thickness) => MaxRight = Math.Max(MaxRight, rect.Right);

        public void DrawLine(GridPoint startPoint, GridPoint endPoint, GridColor color, double thickness) { }

        public void FillPolygon(IReadOnlyList<GridPoint> points, GridColor color) { }

        public void DrawPolygon(IReadOnlyList<GridPoint> points, GridColor color, double thickness) { }

        public void FillEllipse(GridRect rect, GridColor color) { }

        public void FillRoundedRectangle(GridRect rect, double radius, GridColor color) { }

        public void DrawText(string text, GridFont font, GridColor color, GridRect bounds, HorizontalAlign horizontal, VerticalAlign vertical, bool wrap = false, bool underline = false) { }

        public bool TryGetImageSize(string key, byte[] data, out double width, out double height)
        {
            width = height = 0;
            return false;
        }

        public void DrawImage(string key, byte[] data, GridRect bounds) { }

        public double MeasureTextHeight(string text, GridFont font, double maxWidth) => ApproximateTextMeasurer.Instance.MeasureTextHeight(text, font, maxWidth);

        public void PushClip(GridRect rect) { }

        public void PopClip() { }
    }
}

public class PercentWidthTests
{
    private static GridTable Table(LayoutMode mode) => TestData.PeopleTable(o =>
    {
        o.Layout = mode;
        o.Columns[2].Width = "10%";
    });

    [Fact]
    public void Percent_is_taken_of_the_whole_width_including_the_scroll_bar()
    {
        // Upstream Column.setWidthActual: Math.floor(table.element.clientWidth / 100 * percent); the table element
        // includes the vertical scroll bar of the row holder.
        var t = Table(LayoutMode.FitData);
        var v = new GridView(t);
        v.SetViewport(983, 300, 1000);
        Assert.Equal(100, t.GetColumn("col")!.Width);
    }

    [Fact]
    public void FitColumns_takes_percent_of_the_width_without_the_scroll_bar()
    {
        // Upstream fitColumns.js: totalWidth is the row holder width minus the vertical scroll bar.
        var t = Table(LayoutMode.FitColumns);
        var v = new GridView(t);
        v.SetViewport(900, 300, 1000);
        Assert.Equal(90, t.GetColumn("col")!.Width);
    }

    [Theory]
    [InlineData(LayoutMode.FitDataFill)]
    [InlineData(LayoutMode.FitDataTable)]
    [InlineData(LayoutMode.FitColumns)]
    public void Percent_follows_the_table_width_in_modes_that_relayout_every_time(LayoutMode mode)
    {
        // Upstream fitDataGeneral.js (fitDataFill, fitDataTable) calls reinitializeWidth() on every layout, and
        // fitColumns.js recomputes every width, so a percentage width follows a table resize.
        var t = Table(mode);
        var v = new GridView(t);
        v.SetViewport(1000, 300);
        Assert.Equal(100, t.GetColumn("col")!.Width);
        v.SetViewport(2000, 300);
        v.Update();
        Assert.Equal(200, t.GetColumn("col")!.Width);
    }

    [Theory]
    [InlineData(LayoutMode.FitData)]
    [InlineData(LayoutMode.FitDataStretch)]
    public void Percent_is_taken_once_in_FitData_and_FitDataStretch(LayoutMode mode)
    {
        // Upstream fitData.js only reinitializes widths when forced; fitDataStretch.js skips columns whose width was set
        // (setWidth marks them widthFixed). A table resize keeps the first width.
        var t = Table(mode);
        var v = new GridView(t);
        v.SetViewport(1000, 300);
        Assert.Equal(100, t.GetColumn("col")!.Width);
        v.SetViewport(2000, 300);
        v.Update();
        Assert.Equal(100, t.GetColumn("col")!.Width);
    }

    [Fact]
    public void Forced_layout_recomputes_percent_in_FitData()
    {
        var t = Table(LayoutMode.FitData);
        var v = new GridView(t);
        v.SetViewport(1000, 300);
        v.SetViewport(2000, 300);
        t.Redraw(force: true);
        v.Update();
        Assert.Equal(200, t.GetColumn("col")!.Width);
    }

    [Fact]
    public void User_resized_percent_column_keeps_its_width_in_FitDataFill()
    {
        // Differs from Tabulator: upstream fitDataFill resets every column (also user-resized ones) on a table resize.
        var t = Table(LayoutMode.FitDataFill);
        var v = new GridView(t);
        v.SetViewport(1000, 300);
        t.GetColumn("col")!.SetWidth(150);
        v.SetViewport(2000, 300);
        v.Update();
        Assert.Equal(150, t.GetColumn("col")!.Width);
    }
}

public class FitDataStretchResizeTests
{
    private static (GridTable T, GridView V) Setup()
    {
        var t = TestData.PeopleTable(o => o.Layout = LayoutMode.FitDataStretch);
        var v = new GridView(t);
        v.SetViewport(1000, 300);
        return (t, v);
    }

    [Fact]
    public void User_resize_of_the_last_column_is_kept_until_the_table_width_changes()
    {
        // Upstream ResizeColumns does not run the layout, so the last column keeps the user's width.
        var (t, v) = Setup();
        var last = t.GetColumn("rating")!;
        last.SetWidth(80);
        v.Update();
        Assert.Equal(80, last.Width);

        // On the next layout (a table resize) fitDataStretch.js stretches the last column again: gap > 0 -> setWidth(gap).
        v.SetViewport(1200, 300);
        v.Update();
        Assert.Equal(1200, t.Columns.VisibleLeaves.Sum(c => c.Width));
    }

    [Fact]
    public void Last_column_returns_to_its_data_width_when_there_is_no_gap()
    {
        // fitDataStretch.js: when gap <= 0, lastCol.reinitializeWidth() (back to the data width, even after a user resize).
        var (t, v) = Setup();
        var last = t.GetColumn("rating")!;
        var dataWidth = ColumnLayout.InitialWidth(t, last, 1000, ApproximateTextMeasurer.Instance);
        last.SetWidth(500);
        t.GetColumn("name")!.SetWidth(990);
        v.SetViewport(900, 300);
        v.Update();
        Assert.Equal(dataWidth, last.Width);
        Assert.False(last.WidthFixed);
    }

    [Fact]
    public void Other_user_resized_columns_keep_their_width()
    {
        var (t, v) = Setup();
        t.GetColumn("name")!.SetWidth(250);
        v.SetViewport(1300, 300);
        v.Update();
        Assert.Equal(250, t.GetColumn("name")!.Width);
        Assert.Equal(1300, t.Columns.VisibleLeaves.Sum(c => c.Width));
    }
}

public class PageResetTests
{
    private static GridTable Table(Action<TableOptions>? configure = null) => TestData.PeopleTable(o =>
    {
        o.Pagination = true;
        o.PaginationSize = 2;
        configure?.Invoke(o);
    });

    [Fact]
    public void SetPageSize_goes_to_page_1_and_raises_PageLoaded()
    {
        // Upstream userSetPageSize(): setPageSize(size); setPage(1) -> trigger() -> "pageLoaded".
        var t = Table();
        t.Pages.SetPage(3);
        var loaded = new List<int>();
        t.PageLoaded += (_, _) => loaded.Add(t.Pages.Page);
        t.Pages.SetPageSize(1);
        Assert.Equal(1, t.Pages.Page);
        Assert.Equal(new[] { 1 }, loaded);
        Assert.Equal(new object?[] { 1 }, t.Ids());
    }

    [Fact]
    public void Sorting_and_filtering_keep_the_page_without_PageLoaded()
    {
        // Upstream Sort.refreshSort() and Filter.refreshFilter() call refreshData(true) (render in position), so the
        // Page display handler restOnRenderBefore() does not reset to page 1 and no "pageLoaded" is raised.
        var t = Table();
        t.Pages.SetPage(2);
        var loaded = 0;
        t.PageLoaded += (_, _) => loaded++;
        t.Sort.SetSort("age", SortDirection.Desc);
        Assert.Equal(2, t.Pages.Page);
        t.Filter.SetFilter("age", ">", 10);
        Assert.Equal(2, t.Pages.Page);
        Assert.Equal(0, loaded);
    }

    [Fact]
    public void SetData_goes_to_page_1_without_PageLoaded()
    {
        // Upstream setData() refreshes "not in position": restOnRenderBefore() -> reset() -> page 1, no "pageLoaded".
        var t = Table();
        t.Pages.SetPage(3);
        var loaded = 0;
        t.PageLoaded += (_, _) => loaded++;
        t.SetData(TestData.People());
        Assert.Equal(1, t.Pages.Page);
        Assert.Equal(0, loaded);
    }

    [Fact]
    public void SetGroupBy_goes_to_page_1_without_PageLoaded()
    {
        // Upstream GroupRows.setGroupBy() -> refreshData() (not in position) -> Page restOnRenderBefore() -> reset().
        var t = Table();
        t.Pages.SetPage(3);
        var loaded = 0;
        t.PageLoaded += (_, _) => loaded++;
        t.Groups.SetGroupBy("col");
        Assert.Equal(1, t.Pages.Page);
        Assert.Equal(0, loaded);
        t.Pages.SetPage(2); // raises PageLoaded itself
        loaded = 0;
        t.Groups.SetGroupBy();
        Assert.Equal(1, t.Pages.Page);
        Assert.Equal(0, loaded);
    }

    [Fact]
    public void Initial_page_is_kept_on_the_first_load()
    {
        // Upstream reset() does nothing during the initial load (initialLoad flag).
        var t = Table(o => o.PaginationInitialPage = 2);
        Assert.Equal(2, t.Pages.Page);
    }
}

public class PageSizeSelectorTests
{
    private static (GridTable T, GridView V, GridController C) Setup(IList<int>? sizes, int size = 2)
    {
        var t = TestData.PeopleTable(o =>
        {
            foreach (var c in o.Columns) c.Width = 100;
            o.Pagination = true;
            o.PaginationSize = size;
            o.PaginationSizeSelector = sizes;
        });
        var v = new GridView(t);
        v.SetViewport(900, 400);
        return (t, v, new GridController(v, new FakeHost()));
    }

    [Fact]
    public void No_selector_by_default()
    {
        var (_, v, _) = Setup(null);
        Assert.True(v.PageSizeSelectorRect.IsEmpty);
        Assert.Empty(v.PageSizes);
    }

    [Fact]
    public void List_adds_the_current_size_in_front_when_missing()
    {
        // Upstream generatePageSizeSelectList(): pageSizes.unshift(this.size) when the size is not in the array.
        var (_, v, _) = Setup(new[] { 5, 10, 0 }, size: 2);
        Assert.Equal(new[] { 2, 5, 10, 0 }, v.PageSizes);
        Assert.Equal("All", v.PageSizeText(0));
        Assert.Equal("Page Size", v.PageSizeLabel);
        Assert.False(v.PageSizeSelectorRect.IsEmpty);
        Assert.True(v.PageSizeSelectorRect.Right <= v.FooterButtons[0].Bounds.X);
    }

    [Fact]
    public void Empty_list_uses_multiples_of_the_page_size()
    {
        // Upstream paginationSizeSelector: true -> [size, size*2, size*3, size*4], kept while the size is one of them.
        var (t, v, _) = Setup(new List<int>(), size: 2);
        Assert.Equal(new[] { 2, 4, 6, 8 }, v.PageSizes);
        t.Pages.SetPageSize(6);
        v.Update();
        Assert.Equal(new[] { 2, 4, 6, 8 }, v.PageSizes);
    }

    [Fact]
    public void Clicking_the_selector_opens_the_list_and_picking_an_item_sets_the_size_and_page_1()
    {
        var (t, v, c) = Setup(new[] { 2, 3, 0 });
        t.Pages.SetPage(3);
        var loaded = 0;
        t.PageLoaded += (_, _) => loaded++;
        var box = v.PageSizeSelectorRect;
        Click(c, box.X + 3, box.Y + 3);
        Assert.True(v.PageSizeMenuOpen);
        Assert.Equal(0, v.PageSizeMenuHighlight);

        var item = v.GetPageSizeMenuItemRect(1);
        Assert.True(item.Bottom <= box.Y + 0.5); // the list opens above the selector
        Assert.Equal(HitArea.PageSizeMenuItem, v.HitTest(item.X + 3, item.Y + 3).Area);
        Click(c, item.X + 3, item.Y + 3);
        Assert.False(v.PageSizeMenuOpen);
        Assert.Equal(3, t.Pages.Size);
        Assert.Equal(1, t.Pages.Page);
        Assert.Equal(1, loaded);
    }

    [Fact]
    public void All_shows_every_row()
    {
        var (t, v, c) = Setup(new[] { 2, 0 });
        var box = v.PageSizeSelectorRect;
        Click(c, box.X + 3, box.Y + 3);
        var item = v.GetPageSizeMenuItemRect(1);
        Click(c, item.X + 3, item.Y + 3);
        Assert.Equal(0, t.Pages.Size);
        Assert.Equal(5, t.Ids().Count);
    }

    [Fact]
    public void Keys_move_pick_and_close_the_list()
    {
        var (t, v, c) = Setup(new[] { 2, 3, 4 });
        var box = v.PageSizeSelectorRect;
        Click(c, box.X + 3, box.Y + 3);
        Assert.True(c.KeyDown(GridKey.Down, KeyModifiers.None));
        Assert.True(c.KeyDown(GridKey.Down, KeyModifiers.None));
        Assert.Equal(2, v.PageSizeMenuHighlight);
        Assert.True(c.KeyDown(GridKey.Enter, KeyModifiers.None));
        Assert.Equal(4, t.Pages.Size);
        Assert.False(v.PageSizeMenuOpen);

        box = v.PageSizeSelectorRect; // fewer page buttons now, so the selector moved
        Click(c, box.X + 3, box.Y + 3);
        Assert.True(c.KeyDown(GridKey.Escape, KeyModifiers.None));
        Assert.False(v.PageSizeMenuOpen);
        Assert.Equal(4, t.Pages.Size);
    }

    [Fact]
    public void Clicking_outside_closes_the_list_without_acting()
    {
        var (t, v, c) = Setup(new[] { 2, 3 });
        var box = v.PageSizeSelectorRect;
        Click(c, box.X + 3, box.Y + 3);
        var next = v.FooterButtons.First(b => b.Text == "Next");
        Click(c, next.Bounds.X + 2, next.Bounds.Y + 2);
        Assert.False(v.PageSizeMenuOpen);
        Assert.Equal(1, t.Pages.Page); // the click only closed the list
        Assert.Equal(2, t.Pages.Size);
    }

    [Fact]
    public void Losing_focus_closes_the_list()
    {
        var (_, v, c) = Setup(new[] { 2, 3 });
        var box = v.PageSizeSelectorRect;
        Click(c, box.X + 3, box.Y + 3);
        v.HasFocus = false;
        Assert.False(v.PageSizeMenuOpen);
    }

    [Fact]
    public void Label_and_All_follow_the_locale()
    {
        var (t, v, _) = Setup(new[] { 2, 0 });
        t.Localize.SetLocale("ja");
        v.Update();
        Assert.Equal("表示件数", v.PageSizeLabel);
        Assert.Equal("すべて", v.PageSizeText(0));
    }

    [Fact]
    public void Painter_draws_the_selector_and_the_open_list()
    {
        var (_, v, c) = Setup(new[] { 2, 7 });
        var canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        Assert.Contains("Page Size", canvas.Texts);
        Assert.DoesNotContain("7", canvas.Texts);
        var box = v.PageSizeSelectorRect;
        Click(c, box.X + 3, box.Y + 3);
        canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        Assert.Contains("7", canvas.Texts);
        Assert.Equal(0, canvas.ClipDepth);
    }

    private static void Click(GridController c, double x, double y)
    {
        c.PointerDown(x, y, PointerButton.Left, KeyModifiers.None, 1);
        c.PointerUp(x, y, PointerButton.Left, KeyModifiers.None);
    }
}
