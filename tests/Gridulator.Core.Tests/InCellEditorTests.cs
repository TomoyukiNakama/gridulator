using Gridulator.Data;
using Gridulator.Input;
using Gridulator.Modules;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

// Upstream star.js: the editor draws the cell's stars (the star formatter's count, else 5). Hovering star i shows i
// stars, a click on star i commits i, a click beside the stars commits 0, ArrowLeft/ArrowRight change the value,
// Enter commits, Escape and blur cancel.
// Upstream progress.js: a bar from min to max (editorParams, else the progress formatter's, else 0..100) in whole
// percent; dragging the handle changes it, mouseup commits (max - min) / 100 * percent + min; ArrowLeft/ArrowRight
// move it one percent; Enter and Tab commit; Escape and blur cancel.
// Upstream range.js: input type="range" with min/max/step; the value is converted to a number.
public class InCellEditorTests
{
    private sealed class Fixture
    {
        public Fixture(ColumnDefinition column, object? value)
        {
            column.Width = 200;
            T = new GridTable(new TableOptions
            {
                Columns = new List<ColumnDefinition> { column, new("Other", "other") { Editor = "input", Width = 100 } },
                Data = new[] { new Dictionary<string, object?> { [column.Field!] = value, ["other"] = "x" } },
            });
            V = new GridView(T);
            V.SetViewport(800, 400);
            Host = new FakeHost();
            C = new GridController(V, Host);
            Cell = T.GetRows()[0].GetCell(column.Field!)!;
        }

        public GridTable T { get; }

        public GridView V { get; }

        public FakeHost Host { get; }

        public GridController C { get; }

        public Cell Cell { get; }

        public InCellEditor Editor => T.Edit.Current!.InCell!;

        public GridRect Rect => V.GetCellRect(Cell);

        public double MidY => Rect.Y + (Rect.Height / 2);

        // Centre of star index (0-based), where the star formatter draws it.
        public double StarX(int index) => GridPainter.StarBox(V, Cell.Column, Rect, Editor.StarCount).X + (index * GridPainter.StarPitch) + 7;

        public void Click(double x, double y)
        {
            C.PointerDown(x, y, PointerButton.Left, KeyModifiers.None, 1);
            C.PointerUp(x, y, PointerButton.Left, KeyModifiers.None);
        }
    }

    private static Fixture Stars(object? value, int? stars = null)
    {
        var column = new ColumnDefinition("Rating", "rating") { Editor = "star" };
        if (stars is { } n)
        {
            column.Formatter = "star";
            column.FormatterParams = new ParamBag().With("stars", n);
        }

        return new Fixture(column, value);
    }

    private static Fixture Progress(object? value, ParamBag? editorParams = null) =>
        new(new ColumnDefinition("Done", "done") { Editor = "progress", EditorParams = editorParams }, value);

    [Fact]
    public void Star_and_progress_editors_open_without_a_platform_control()
    {
        var f = Stars(3);
        Assert.True(f.T.Edit.BeginEdit(f.Cell));
        Assert.True(f.T.Edit.Current!.HasNoControl);
        Assert.Equal(EditorKind.Star, f.T.Edit.Current.Kind);
        Assert.Equal(3, f.Editor.Value);
        Assert.Equal(5, f.Editor.StarCount);
        Assert.Equal(EditorKind.Range, EditorRequest.KindOf("range"));
        Assert.Equal(EditorKind.Number, EditorRequest.KindOf("number"));
    }

    [Fact]
    public void Star_count_comes_from_the_star_formatter()
    {
        var f = Stars(9, stars: 10);
        f.T.Edit.BeginEdit(f.Cell);
        Assert.Equal(10, f.Editor.StarCount);
        Assert.Equal(9, f.Editor.Value);
    }

    [Fact]
    public void Hovering_a_star_shows_it_and_clicking_commits_it_as_the_original_type()
    {
        var f = Stars(1);
        f.C.BeginEdit(f.Cell, null);
        f.C.PointerMove(f.StarX(3), f.MidY, false, KeyModifiers.None);
        Assert.Equal(4, f.Editor.Shown);
        Assert.Equal(1, f.Editor.Value); // hovering does not change the value
        Assert.Equal(GridCursor.Hand, f.Host.Cursor);
        f.Click(f.StarX(3), f.MidY);
        Assert.Null(f.T.Edit.EditingCell);
        Assert.Equal(4, f.Cell.Value);
        Assert.IsType<int>(f.Cell.Value);
    }

    [Fact]
    public void Clicking_beside_the_stars_commits_zero()
    {
        var f = Stars(3);
        f.C.BeginEdit(f.Cell, null);
        f.Click(f.Rect.Right - 5, f.MidY);
        Assert.Equal(0, f.Cell.Value);
    }

    [Fact]
    public void Arrow_keys_change_the_stars_and_Enter_commits()
    {
        var f = Stars(2);
        f.C.BeginEdit(f.Cell, null);
        Assert.True(f.C.KeyDown(GridKey.Right, KeyModifiers.None));
        Assert.True(f.C.KeyDown(GridKey.Right, KeyModifiers.None));
        Assert.True(f.C.KeyDown(GridKey.Left, KeyModifiers.None));
        Assert.Equal(3, f.Editor.Value);
        Assert.Equal(2, f.Cell.Value);
        Assert.True(f.C.KeyDown(GridKey.Enter, KeyModifiers.None));
        Assert.Equal(3, f.Cell.Value);
        Assert.Null(f.T.Edit.EditingCell);
    }

    [Fact]
    public void Arrow_keys_stay_within_zero_and_the_star_count()
    {
        // Differs from upstream: upstream changeValue does not clamp (the stars shown stop at the ends anyway).
        var f = Stars(5);
        f.C.BeginEdit(f.Cell, null);
        f.C.KeyDown(GridKey.Right, KeyModifiers.None);
        Assert.Equal(5, f.Editor.Value);
        for (var i = 0; i < 7; i++) f.C.KeyDown(GridKey.Left, KeyModifiers.None);
        Assert.Equal(0, f.Editor.Value);
    }

    [Fact]
    public void Escape_cancels_and_a_click_on_another_cell_cancels_like_upstream_blur()
    {
        var f = Stars(2);
        f.C.BeginEdit(f.Cell, null);
        f.C.KeyDown(GridKey.Right, KeyModifiers.None);
        f.C.KeyDown(GridKey.Escape, KeyModifiers.None);
        Assert.Null(f.T.Edit.EditingCell);
        Assert.Equal(2, f.Cell.Value);

        f.C.BeginEdit(f.Cell, null);
        f.C.KeyDown(GridKey.Right, KeyModifiers.None);
        var other = f.V.GetCellRect(f.T.GetRows()[0].GetCell("other")!);
        f.Click(other.X + 10, f.MidY);
        Assert.Equal(2, f.Cell.Value);
        Assert.Equal("other", f.T.Edit.EditingCell?.Field); // the clicked cell's editor opens instead

        f.T.Edit.Cancel();
        f.C.BeginEdit(f.Cell, null);
        f.C.FocusLost();
        Assert.Null(f.T.Edit.EditingCell);
    }

    [Fact]
    public void Up_and_Down_cancel_and_move_the_focus()
    {
        var f = Stars(2);
        f.C.BeginEdit(f.Cell, null);
        f.C.KeyDown(GridKey.Right, KeyModifiers.None);
        f.C.KeyDown(GridKey.Down, KeyModifiers.None);
        Assert.Null(f.T.Edit.EditingCell);
        Assert.Equal(2, f.Cell.Value);
    }

    [Fact]
    public void Painter_draws_the_editor_stars_in_blue()
    {
        var f = Stars(2);
        f.C.BeginEdit(f.Cell, null);
        var canvas = new PolygonCanvas();
        GridPainter.Paint(canvas, f.V);
        Assert.Equal(2, canvas.Fills.Count(c => c == GridColor.Parse("#488CE9")));
        f.C.PointerMove(f.StarX(4), f.MidY, false, KeyModifiers.None);
        canvas.Fills.Clear();
        GridPainter.Paint(canvas, f.V);
        Assert.Equal(5, canvas.Fills.Count(c => c == GridColor.Parse("#488CE9")));
    }

    [Fact]
    public void Dragging_the_progress_bar_commits_on_release()
    {
        var f = Progress(20);
        f.C.BeginEdit(f.Cell, null);
        Assert.Equal(20, f.Editor.Value);
        var track = GridPainter.ProgressTrack(f.V, f.Rect);
        f.C.PointerDown(track.X + (track.Width * 0.5), f.MidY, PointerButton.Left, KeyModifiers.None, 1);
        f.C.PointerMove(track.X + (track.Width * 0.75), f.MidY, true, KeyModifiers.None);
        Assert.Equal(75, f.Editor.Value);
        Assert.Equal(20, f.Cell.Value);
        f.C.PointerUp(track.X + (track.Width * 0.75), f.MidY, PointerButton.Left, KeyModifiers.None);
        Assert.Equal(75, f.Cell.Value);
        Assert.IsType<int>(f.Cell.Value);
    }

    [Fact]
    public void Progress_uses_min_and_max_and_arrow_keys_move_one_percent()
    {
        var f = Progress(15.0, new ParamBag().With("min", 10).With("max", 20));
        f.C.BeginEdit(f.Cell, null);
        Assert.Equal(50, f.Editor.Value);
        f.C.KeyDown(GridKey.Right, KeyModifiers.None);
        f.C.KeyDown(GridKey.Right, KeyModifiers.None);
        f.C.KeyDown(GridKey.Tab, KeyModifiers.None); // upstream: Tab commits the progress editor
        Assert.Equal(15.2, (double)f.Cell.Value!, 6);
        Assert.Equal("other", f.T.Edit.EditingCell?.Field); // and moves on to the next editable cell
    }

    [Fact]
    public void Progress_takes_min_and_max_from_the_progress_formatter()
    {
        var column = new ColumnDefinition("Done", "done")
        {
            Editor = "progress",
            Formatter = "progress",
            FormatterParams = new ParamBag().With("max", 200),
        };
        var f = new Fixture(column, 50);
        f.C.BeginEdit(f.Cell, null);
        Assert.Equal(25, f.Editor.Value);
        Assert.Equal(200.0, f.Editor.Max);
    }

    [Theory]
    [InlineData(null, 0, 100, 1, 50)] // browser range input: no value starts in the middle
    [InlineData(150, 0, 100, 1, 100)]
    [InlineData(3, 0, 10, 0.5, 3)]
    public void Range_editor_value_and_steps(object? value, double min, double max, double step, double expected)
    {
        var p = new ParamBag().With("min", min).With("max", max).With("step", step);
        var req = new EditorRequest(Stars(1).Cell, "range", p, value);
        Assert.Equal(expected, req.RangeValue);
        Assert.Equal((int)((max - min) / step), req.RangeStepCount);
        Assert.Equal(expected, req.RangeValueOf(req.RangeStepOf(expected)));
    }

    [Fact]
    public void Range_editor_commits_a_number_of_the_original_type()
    {
        var f = new Fixture(new ColumnDefinition("Level", "level") { Editor = "range" }, 10);
        Assert.True(f.T.Edit.BeginEdit(f.Cell));
        Assert.True(f.T.Edit.Commit(42.0));
        Assert.Equal(42, f.Cell.Value);
        Assert.IsType<int>(f.Cell.Value);
    }

    private sealed class PolygonCanvas : IGridCanvas
    {
        public List<GridColor> Fills { get; } = new();

        public double MeasureWidth(string text, GridFont font) => ApproximateTextMeasurer.Instance.MeasureWidth(text, font);

        public double LineHeight(GridFont font) => ApproximateTextMeasurer.Instance.LineHeight(font);

        public double MeasureTextHeight(string text, GridFont font, double maxWidth) => ApproximateTextMeasurer.Instance.MeasureTextHeight(text, font, maxWidth);

        public bool TryGetImageSize(string key, byte[] data, out double width, out double height)
        {
            width = height = 0;
            return false;
        }

        public void FillRectangle(GridRect rect, GridColor color) { }

        public void DrawRectangle(GridRect rect, GridColor color, double thickness) { }

        public void DrawLine(GridPoint startPoint, GridPoint endPoint, GridColor color, double thickness) { }

        public void FillPolygon(IReadOnlyList<GridPoint> points, GridColor color) => Fills.Add(color);

        public void DrawPolygon(IReadOnlyList<GridPoint> points, GridColor color, double thickness) { }

        public void FillEllipse(GridRect rect, GridColor color) { }

        public void FillRoundedRectangle(GridRect rect, double radius, GridColor color) { }

        public void DrawText(string text, GridFont font, GridColor color, GridRect bounds, HorizontalAlign horizontal, VerticalAlign vertical, bool wrap = false, bool underline = false) { }

        public void DrawImage(string key, byte[] data, GridRect bounds) { }

        public void PushClip(GridRect rect) { }

        public void PopClip() { }
    }
}
