using System.Diagnostics;
using Gridulator.Rendering;
using Xunit.Abstractions;

namespace Gridulator.Core.Tests;

/// <summary>Coarse guards (generous limits) so that virtualization regressions show up; timings are printed.</summary>
public class PerformanceTests
{
    private readonly ITestOutputHelper _output;

    public PerformanceTests(ITestOutputHelper output) => _output = output;

    [Fact]
    public void Hundred_thousand_rows_stay_interactive()
    {
        var data = Enumerable.Range(1, 100_000)
            .Select(i => TestData.Row(("id", i), ("name", "Name " + (i * 7919 % 100_000)), ("age", i % 97), ("score", i * 0.5)))
            .ToList();
        var sw = Stopwatch.StartNew();
        var t = new GridTable(new TableOptions
        {
            Data = data,
            Columns = new List<ColumnDefinition> { new("Name", "name"), new("Age", "age"), new("Score", "score") { Formatter = "money" } },
        });
        var build = sw.ElapsedMilliseconds;

        sw.Restart();
        var view = new GridView(t);
        view.SetViewport(1200, 800);
        var layout = sw.ElapsedMilliseconds;

        sw.Restart();
        t.Sort.SetSort("name", SortDirection.Asc);
        view.Update();
        var sort = sw.ElapsedMilliseconds;

        sw.Restart();
        for (var i = 0; i < 50; i++) view.SetScroll(0, i * 20_000);
        var scroll = sw.ElapsedMilliseconds;

        sw.Restart();
        var canvas = new RecordingCanvas();
        for (var i = 0; i < 20; i++) GridPainter.Paint(canvas, view);
        var paint = sw.ElapsedMilliseconds / 20.0;

        _output.WriteLine($"build {build} ms, first layout {layout} ms, sort {sort} ms, 50 scrolls {scroll} ms, paint {paint:0.0} ms/frame");
        Assert.True(paint < 100, $"paint {paint} ms");
        Assert.True(scroll < 1000, $"scroll {scroll} ms");
        Assert.True(sort < 5000, $"sort {sort} ms");
    }
}
