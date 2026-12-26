using Gridulator.Data;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

// Upstream Row.normalizeHeight(): without the rowHeight option a row is as tall as its tallest cell, so wrapped text
// (textarea, multiline json) and images make their row taller; with rowHeight every row has that height.
public class AutoRowHeightTests
{
    private const string Long = "one two three four five six seven eight nine ten eleven twelve thirteen fourteen";

    private static (GridTable Table, GridView View) Create(Action<TableOptions>? configure = null, ITextMeasurer? measurer = null)
    {
        var o = new TableOptions
        {
            Columns = new List<ColumnDefinition>
            {
                new("Name", "name") { Width = 100 },
                new("Notes", "notes") { Formatter = "textarea", Width = 120 },
            },
            Data = new[]
            {
                new Dictionary<string, object?> { ["name"] = "a", ["notes"] = "short" },
                new Dictionary<string, object?> { ["name"] = "b", ["notes"] = Long },
                new Dictionary<string, object?> { ["name"] = "c", ["notes"] = null },
            },
        };
        configure?.Invoke(o);
        var t = new GridTable(o);
        var v = new GridView(t);
        if (measurer is not null) v.Measurer = measurer;
        v.SetViewport(600, 400);
        return (t, v);
    }

    private static Row RowAt(GridTable t, int i) => t.GetRows()[i];

    [Fact]
    public void Wrapped_text_makes_only_its_row_taller()
    {
        var (t, v) = Create();
        Assert.Equal(v.RowHeight, v.GetRowHeight(RowAt(t, 0)));
        Assert.True(v.GetRowHeight(RowAt(t, 1)) > v.RowHeight * 2);
        Assert.Equal(v.RowHeight, v.GetRowHeight(RowAt(t, 2)));
        Assert.Equal(v.GetRowOffset(1) + v.GetRowHeight(RowAt(t, 1)), v.GetRowOffset(2)); // the rows below move down
    }

    [Fact]
    public void RowHeight_option_fixes_every_row()
    {
        var (t, v) = Create(o => o.RowHeight = 30);
        Assert.All(t.GetRows(), r => Assert.Equal(30, v.GetRowHeight(r)));
    }

    [Fact]
    public void Narrower_column_makes_the_row_taller_again()
    {
        var (t, v) = Create();
        var before = v.GetRowHeight(RowAt(t, 1));
        t.GetColumn("notes")!.SetWidth(60);
        v.Update();
        Assert.True(v.GetRowHeight(RowAt(t, 1)) > before);
    }

    [Fact]
    public void Editing_the_value_measures_the_row_again()
    {
        var (t, v) = Create();
        RowAt(t, 0).GetCell("notes")!.SetValue(Long);
        Assert.True(v.GetRowHeight(RowAt(t, 0)) > v.RowHeight * 2);
        RowAt(t, 1).GetCell("notes")!.SetValue("x");
        Assert.Equal(v.RowHeight, v.GetRowHeight(RowAt(t, 1)));
    }

    [Fact]
    public void Tables_without_growing_columns_keep_the_default_height()
    {
        var (t, v) = Create(o => o.Columns[1].Formatter = null);
        Assert.All(t.GetRows(), r => Assert.Equal(v.RowHeight, v.GetRowHeight(r)));
    }

    [Fact]
    public void Single_line_json_does_not_grow()
    {
        var (t, v) = Create(o =>
        {
            o.Columns[1].Formatter = "json";
            o.Columns[1].FormatterParams = new ParamBag().With("multiline", false);
        });
        Assert.All(t.GetRows(), r => Assert.Equal(v.RowHeight, v.GetRowHeight(r)));
    }

    [Fact]
    public void Images_make_the_row_as_tall_as_the_image()
    {
        // RecordingCanvas decodes 2-byte images: width and height in pixels.
        var tall = "data:image/png;base64," + Convert.ToBase64String(new byte[] { 20, 60 });
        var (t, v) = Create(o =>
        {
            o.Columns[1] = new ColumnDefinition("Photo", "photo") { Formatter = "image", Width = 120 };
            o.Data = new[]
            {
                new Dictionary<string, object?> { ["photo"] = tall },
                new Dictionary<string, object?> { ["photo"] = "missing.png" },
            };
        }, new RecordingCanvas());
        var expected = Math.Ceiling(60 + (2 * t.Theme.CellPaddingY) + 1);
        Assert.Equal(expected, v.GetRowHeight(RowAt(t, 0)));
        Assert.Equal(v.RowHeight, v.GetRowHeight(RowAt(t, 1)));

        // A height parameter that fits the row keeps the default height.
        t.GetColumn("photo")!.Definition.FormatterParams = new ParamBag().With("height", 10);
        t.Redraw(force: true);
        v.Update();
        Assert.Equal(v.RowHeight, v.GetRowHeight(RowAt(t, 0)));
    }

    [Fact]
    public void Painted_text_gets_the_whole_taller_row()
    {
        var (t, v) = Create(measurer: new RecordingCanvas());
        var cell = RowAt(t, 1).GetCell("notes")!;
        Assert.Equal(v.GetRowHeight(RowAt(t, 1)), v.GetCellRect(cell).Height);
    }
}
