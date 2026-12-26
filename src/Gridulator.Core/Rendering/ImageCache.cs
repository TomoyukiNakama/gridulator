using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;

namespace Gridulator.Rendering;

/// <summary>The state of an image the <c>image</c> formatter asked for.</summary>
internal enum ImageLoadState
{
    /// <summary>The bytes are ready.</summary>
    Loaded,

    /// <summary>A download is running; the table repaints when it ends.</summary>
    Loading,

    /// <summary>The source could not be read.</summary>
    Failed,
}

/// <summary>
/// Reads the bytes of the images shown by the <c>image</c> formatter, once per source, for one table. The platform
/// canvases only decode the bytes and draw them.
/// </summary>
/// <remarks>
/// A source is one of: a local file path (absolute, or relative to the current directory), a <c>file://</c> URI,
/// an <c>http://</c> or <c>https://</c> URL (downloaded in the background, like the browser loads an <c>img</c>), or a
/// <c>data:</c> URI with base64 content. Local files and data URIs are read at once.
/// </remarks>
internal sealed class ImageCache
{
    private static readonly Lazy<HttpClient> SharedClient = new(() => new HttpClient { Timeout = TimeSpan.FromSeconds(30) });

    private readonly GridTable _table;
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly object _gate = new();

    internal ImageCache(GridTable table) => _table = table;

    /// <summary>Downloads http(s) sources. Tests replace it; null means the shared <see cref="HttpClient"/>.</summary>
    internal Func<Uri, Task<byte[]>>? Download { get; set; }

    /// <summary>Gets the bytes of <paramref name="source"/>, starting a download the first time it is asked for.</summary>
    internal ImageLoadState Get(string source, out byte[]? data)
    {
        data = null;
        if (string.IsNullOrEmpty(source)) return ImageLoadState.Failed;
        Entry entry;
        lock (_gate)
        {
            if (!_entries.TryGetValue(source, out entry!))
            {
                entry = new Entry();
                _entries[source] = entry;
                Start(source, entry);
            }

            data = entry.Data;
            return entry.State;
        }
    }

    /// <summary>
    /// The size to draw an image of <paramref name="naturalWidth"/> x <paramref name="naturalHeight"/> pixels in a
    /// cell's content area. As with the CSS width and height of an <c>img</c>: both given = that size, one given = the
    /// other follows the aspect ratio, none = the natural size.
    /// </summary>
    /// <remarks>
    /// Rows grow to fit images (upstream row.normalizeHeight() when the image loads), so <paramref name="maxHeight"/>
    /// only limits an image when <see cref="TableOptions.RowHeight"/> fixes the row height; an image larger than the
    /// content area is then scaled down, keeping its aspect ratio (upstream clips it).
    /// </remarks>
    internal static (double Width, double Height) Fit(double? width, double? height, double naturalWidth, double naturalHeight, double maxWidth, double maxHeight)
    {
        if (naturalWidth <= 0 || naturalHeight <= 0) return (0, 0);
        double w, h;
        if (width is { } fw && height is { } fh) (w, h) = (fw, fh);
        else if (width is { } ow) (w, h) = (ow, naturalHeight * ow / naturalWidth);
        else if (height is { } oh) (w, h) = (naturalWidth * oh / naturalHeight, oh);
        else (w, h) = (naturalWidth, naturalHeight);

        if (w <= 0 || h <= 0) return (0, 0);
        var scale = Math.Min(1, Math.Min(Math.Max(0, maxWidth) / w, Math.Max(0, maxHeight) / h));
        return (w * scale, h * scale);
    }

    /// <summary>Completes when the download of <paramref name="source"/> (if any) has ended. For tests.</summary>
    internal Task WhenLoaded(string source)
    {
        lock (_gate) return _entries.TryGetValue(source, out var entry) && entry.Task is { } task ? task : Task.CompletedTask;
    }

    /// <summary>Forgets every image, so the next paint reads them again.</summary>
    internal void Clear()
    {
        lock (_gate) _entries.Clear();
    }

    private void Start(string source, Entry entry)
    {
        if (source.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            Finish(entry, DecodeDataUri(source));
            return;
        }

        if (Uri.TryCreate(source, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            entry.State = ImageLoadState.Loading;
            entry.Task = DownloadAsync(uri, entry);
            return;
        }

        var path = uri is { IsFile: true } ? uri.LocalPath : source;
        Finish(entry, ReadFile(path));
    }

    private async Task DownloadAsync(Uri uri, Entry entry)
    {
        byte[]? bytes;
        try
        {
            bytes = await (Download is { } download ? download(uri) : SharedClient.Value.GetByteArrayAsync(uri)).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or IOException or InvalidOperationException)
        {
            bytes = null;
        }

        lock (_gate) Finish(entry, bytes);

        // Repaint on the UI thread (upstream: the img "load" event re-renders the row).
        void Repaint() => _table.Invalidate(InvalidationKind.Rows); // Rows: the row can grow to the image
        if (_table.ReactiveData.PostToUi is { } post) post(Repaint);
    }

    private static void Finish(Entry entry, byte[]? bytes)
    {
        entry.Data = bytes is { Length: > 0 } ? bytes : null;
        entry.State = entry.Data is null ? ImageLoadState.Failed : ImageLoadState.Loaded;
    }

    private static byte[]? ReadFile(string path)
    {
        try
        {
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return null;
        }
    }

    // data:[<mediatype>][;base64],<data> - only base64 content is an image.
    private static byte[]? DecodeDataUri(string source)
    {
        var comma = source.IndexOf(',');
        if (comma < 0 || source.LastIndexOf(";base64", comma, StringComparison.OrdinalIgnoreCase) < 0) return null;
        try
        {
            return Convert.FromBase64String(source.Substring(comma + 1));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private sealed class Entry
    {
        public ImageLoadState State { get; set; } = ImageLoadState.Failed;

        public byte[]? Data { get; set; }

        public Task? Task { get; set; }
    }
}
