using Gridulator.Data;
using Gridulator.Rendering;

namespace Gridulator.Core.Tests;

// Upstream formatters/image.js: an <img> whose src is urlPrefix + value + urlSuffix, so the browser loads local and
// remote (http/https, data:) sources alike, in the background; width/height become the CSS size of the img.
public class ImageFormatterTests
{
    private static readonly byte[] TwoByOne = { 20, 10 }; // RecordingCanvas: 20 x 10 pixels, small enough for a row

    private static GridTable Table(string value, ParamBag? p = null) => new(new TableOptions
    {
        Columns = new List<ColumnDefinition> { new("Photo", "photo") { Formatter = "image", FormatterParams = p, Width = 200 } },
        Data = new[] { new Dictionary<string, object?> { ["photo"] = value } },
    });

    private static RecordingCanvas Paint(GridTable t)
    {
        var v = new GridView(t);
        v.SetViewport(400, 300);
        var canvas = new RecordingCanvas();
        GridPainter.Paint(canvas, v);
        return canvas;
    }

    [Fact]
    public void Local_file_is_read_at_once()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(path, TwoByOne);
            var canvas = Paint(Table(path));
            Assert.Single(canvas.Images);
            Assert.Equal(path, canvas.Images[0].Key);
            Assert.Equal(20, canvas.Images[0].Bounds.Width);
            Assert.Equal(10, canvas.Images[0].Bounds.Height);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void File_uri_and_data_uri_are_read()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(path, TwoByOne);
            Assert.Single(Paint(Table(new Uri(path).AbsoluteUri)).Images);
        }
        finally
        {
            File.Delete(path);
        }

        Assert.Single(Paint(Table("data:image/png;base64," + Convert.ToBase64String(TwoByOne))).Images);
        Assert.Contains("data:image/png,plain", Paint(Table("data:image/png,plain")).Texts); // not base64: not an image
    }

    [Fact]
    public async Task Http_url_is_downloaded_in_the_background_and_repainted_when_loaded()
    {
        var t = Table("photo.png", new ParamBag().With("urlPrefix", "https://example.test/img/"));
        var download = new TaskCompletionSource<byte[]>();
        Uri? asked = null;
        t.Images.Download = uri =>
        {
            asked = uri;
            return download.Task;
        };
        var posted = new List<Action>();
        t.ReactiveData.PostToUi = posted.Add;

        var first = Paint(t);
        Assert.Equal(new Uri("https://example.test/img/photo.png"), asked);
        Assert.Empty(first.Images);
        Assert.DoesNotContain("https://example.test/img/photo.png", first.Texts); // nothing while loading, like an img

        download.SetResult(TwoByOne);
        await t.Images.WhenLoaded("https://example.test/img/photo.png");
        var repaints = 0;
        t.Invalidated += (_, _) => repaints++;
        foreach (var post in posted) post();
        Assert.Equal(1, repaints);
        Assert.Single(Paint(t).Images);
    }

    [Fact]
    public async Task Failed_download_shows_the_source_in_gray()
    {
        var t = Table("https://example.test/missing.png");
        t.Images.Download = _ => Task.FromException<byte[]>(new IOException("404"));
        Paint(t);
        await t.Images.WhenLoaded("https://example.test/missing.png");
        Assert.Contains("https://example.test/missing.png", Paint(t).Texts);
    }

    [Fact]
    public void Missing_file_and_undecodable_bytes_show_the_source()
    {
        Assert.Contains("no-such-file.png", Paint(Table("no-such-file.png")).Texts);
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(path, new byte[] { 1, 2, 3 }); // RecordingCanvas cannot decode it
            Assert.Contains(path, Paint(Table(path)).Texts);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Theory]
    [InlineData(null, null, 40, 20)] // natural size
    [InlineData(30.0, 30.0, 30, 30)] // both: that size, as the CSS width and height
    [InlineData(20.0, null, 20, 10)] // width only: height follows the aspect ratio
    [InlineData(null, 10.0, 20, 10)] // height only: width follows
    [InlineData(400.0, null, 100, 50)] // Differs from upstream: too big for the cell (100 x 50) = scaled down to fit
    public void Fit_follows_css_sizing_and_scales_down_to_the_cell(double? width, double? height, double expectedWidth, double expectedHeight)
    {
        var (w, h) = ImageCache.Fit(width, height, 40, 20, 100, 50);
        Assert.Equal(expectedWidth, w, 3);
        Assert.Equal(expectedHeight, h, 3);
    }

    [Fact]
    public async Task Real_http_download_from_a_local_server()
    {
        // The shared HttpClient (also on .NET Framework, where Core's netstandard2.0 build binds to System.Net.Http).
        // A random port can be in use: try others.
        var random = new Random();
        System.Net.HttpListener? started = null;
        var prefix = "";
        for (var attempt = 0; started is null; attempt++)
        {
            prefix = $"http://localhost:{random.Next(49152, 65000)}/";
            var candidate = new System.Net.HttpListener();
            candidate.Prefixes.Add(prefix);
            try
            {
                candidate.Start();
                started = candidate;
            }
            catch (System.Net.HttpListenerException) when (attempt < 20)
            {
                candidate.Close();
            }
        }

        using var listener = started;
        var serve = Task.Run(() =>
        {
            var context = listener.GetContext();
            context.Response.OutputStream.Write(TwoByOne, 0, TwoByOne.Length);
            context.Response.Close();
        });

        var t = Table(prefix + "photo.png");
        Assert.Empty(Paint(t).Images);
        var loaded = t.Images.WhenLoaded(prefix + "photo.png");
        Assert.Same(loaded, await Task.WhenAny(loaded, Task.Delay(TimeSpan.FromSeconds(10))));
        await serve;
        Assert.Single(Paint(t).Images);
    }
}
