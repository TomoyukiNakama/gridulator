using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.Immutable;
using Gridulator.Rendering;

namespace Gridulator.Avalonia;

/// <summary><see cref="IGridCanvas"/> on an Avalonia <see cref="DrawingContext"/>. Coordinates are DIPs.</summary>
internal sealed class AvaloniaCanvas : IGridCanvas
{
    private readonly DrawingContext _dc;
    private readonly AvaloniaResources _resources;
    private readonly double _scale;
    private readonly Stack<DrawingContext.PushedState> _clips = new();

    /// <summary>Wraps a drawing context; <paramref name="renderScaling"/> is used for pixel snapping.</summary>
    public AvaloniaCanvas(DrawingContext context, AvaloniaResources resources, double renderScaling)
    {
        _dc = context ?? throw new ArgumentNullException(nameof(context));
        _resources = resources ?? throw new ArgumentNullException(nameof(resources));
        _scale = renderScaling <= 0 ? 1 : renderScaling;
    }

    private double Snap(double v) => Math.Round(v * _scale) / _scale;

    private Rect SnapRect(GridRect r)
    {
        var x0 = Snap(r.X);
        var y0 = Snap(r.Y);
        return new Rect(x0, y0, Math.Max(0, Snap(r.Right) - x0), Math.Max(0, Snap(r.Bottom) - y0));
    }

    private static StreamGeometry Polygon(IReadOnlyList<GridPoint> points)
    {
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            ctx.BeginFigure(new Point(points[0].X, points[0].Y), true);
            for (var i = 1; i < points.Count; i++) ctx.LineTo(new Point(points[i].X, points[i].Y));
            ctx.EndFigure(true);
        }

        return geometry;
    }

    /// <inheritdoc />
    public double MeasureWidth(string text, GridFont font) => _resources.MeasureWidth(text, font);

    /// <inheritdoc />
    public double LineHeight(GridFont font) => _resources.LineHeight(font);

    /// <inheritdoc />
    public double MeasureTextHeight(string text, GridFont font, double maxWidth) => _resources.MeasureTextHeight(text, font, maxWidth);

    /// <inheritdoc />
    public void FillRectangle(GridRect rect, GridColor color)
    {
        if (color.IsTransparent || rect.Width <= 0 || rect.Height <= 0) return;
        var r = SnapRect(rect);
        if (r.Width <= 0 || r.Height <= 0) r = new Rect(r.X, r.Y, Math.Max(r.Width, 1 / _scale), Math.Max(r.Height, 1 / _scale));
        _dc.FillRectangle(_resources.Brush(color), r);
    }

    /// <inheritdoc />
    public void DrawRectangle(GridRect rect, GridColor color, double thickness)
    {
        var t = thickness;
        FillRectangle(new GridRect(rect.X, rect.Y, rect.Width, t), color);
        FillRectangle(new GridRect(rect.X, rect.Bottom - t, rect.Width, t), color);
        FillRectangle(new GridRect(rect.X, rect.Y + t, t, rect.Height - (2 * t)), color);
        FillRectangle(new GridRect(rect.Right - t, rect.Y + t, t, rect.Height - (2 * t)), color);
    }

    /// <inheritdoc />
    public void DrawLine(GridPoint startPoint, GridPoint endPoint, GridColor color, double thickness) =>
        _dc.DrawLine(_resources.Pen(color, thickness), new Point(startPoint.X, startPoint.Y), new Point(endPoint.X, endPoint.Y));

    /// <inheritdoc />
    public void FillPolygon(IReadOnlyList<GridPoint> points, GridColor color)
    {
        if (points is null || points.Count < 3) return;
        _dc.DrawGeometry(_resources.Brush(color), null, Polygon(points));
    }

    /// <inheritdoc />
    public void DrawPolygon(IReadOnlyList<GridPoint> points, GridColor color, double thickness)
    {
        if (points is null || points.Count < 2) return;
        _dc.DrawGeometry(null, _resources.Pen(color, thickness), Polygon(points));
    }

    /// <inheritdoc />
    public void FillEllipse(GridRect rect, GridColor color) =>
        _dc.DrawEllipse(_resources.Brush(color), null, new Rect(rect.X, rect.Y, rect.Width, rect.Height));

    /// <inheritdoc />
    public void FillRoundedRectangle(GridRect rect, double radius, GridColor color)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        _dc.DrawRectangle(_resources.Brush(color), null, SnapRect(rect), radius, radius);
    }

    /// <inheritdoc />
    public void DrawText(string text, GridFont font, GridColor color, GridRect bounds, HorizontalAlign horizontal, VerticalAlign vertical, bool wrap = false, bool underline = false)
    {
        if (string.IsNullOrEmpty(text) || bounds.Width <= 0 || bounds.Height <= 0) return;
        var ft = _resources.Format(text, font, _resources.Brush(color));
        ft.MaxTextWidth = bounds.Width;
        ft.Trimming = TextTrimming.CharacterEllipsis;
        if (wrap) ft.MaxTextHeight = Math.Max(1, bounds.Height);
        else ft.MaxLineCount = 1;
        ft.TextAlignment = horizontal switch
        {
            HorizontalAlign.Center => TextAlignment.Center,
            HorizontalAlign.Right => TextAlignment.Right,
            _ => TextAlignment.Left,
        };
        if (underline) ft.SetTextDecorations(TextDecorations.Underline);
        var y = vertical switch
        {
            VerticalAlign.Top => bounds.Y,
            VerticalAlign.Bottom => bounds.Bottom - ft.Height,
            _ => bounds.Y + ((bounds.Height - ft.Height) / 2),
        };
        using (_dc.PushClip(new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height)))
        {
            _dc.DrawText(ft, new Point(bounds.X, Snap(y)));
        }
    }

    /// <inheritdoc />
    public bool TryGetImageSize(string key, byte[] data, out double width, out double height) => _resources.TryGetImageSize(key, data, out width, out height);

    /// <inheritdoc />
    public void DrawImage(string key, byte[] data, GridRect bounds)
    {
        if (_resources.Image(key, data) is { } image) _dc.DrawImage(image, new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height));
    }

    /// <inheritdoc />
    public void PushClip(GridRect rect) => _clips.Push(_dc.PushClip(SnapRect(rect)));

    /// <inheritdoc />
    public void PopClip()
    {
        if (_clips.Count > 0) _clips.Pop().Dispose();
    }
}

/// <summary>Brush, typeface, measurement and image caches for the Avalonia control.</summary>
internal sealed class AvaloniaResources : ITextMeasurer
{
    private readonly Dictionary<GridColor, ImmutableSolidColorBrush> _brushes = new();
    private readonly Dictionary<(GridColor, double), ImmutablePen> _pens = new();
    private readonly Dictionary<GridFont, Typeface> _typefaces = new();
    private readonly Dictionary<GridFont, double> _lineHeights = new();
    private readonly Dictionary<(string, GridFont), double> _widths = new();
    private readonly Dictionary<string, (byte[] Data, Bitmap? Image)> _images = new(StringComparer.Ordinal);

    /// <summary>A shared immutable brush.</summary>
    public ImmutableSolidColorBrush Brush(GridColor c)
    {
        if (_brushes.TryGetValue(c, out var b)) return b;
        b = new ImmutableSolidColorBrush(Color.FromArgb(c.A, c.R, c.G, c.B));
        _brushes[c] = b;
        return b;
    }

    /// <summary>A shared immutable pen with round caps.</summary>
    public ImmutablePen Pen(GridColor c, double thickness)
    {
        if (_pens.TryGetValue((c, thickness), out var p)) return p;
        p = new ImmutablePen(Brush(c), thickness, null, PenLineCap.Round, PenLineJoin.Round);
        _pens[(c, thickness)] = p;
        return p;
    }

    /// <summary>The Avalonia typeface for a grid font.</summary>
    public Typeface Typeface(GridFont font)
    {
        if (font is null) throw new ArgumentNullException(nameof(font));
        if (_typefaces.TryGetValue(font, out var t)) return t;
        t = new Typeface(new FontFamily(font.Family), font.Italic ? FontStyle.Italic : FontStyle.Normal, font.Bold ? FontWeight.Bold : FontWeight.Normal);
        _typefaces[font] = t;
        return t;
    }

    /// <summary>Creates formatted text.</summary>
    public FormattedText Format(string text, GridFont font, IBrush brush) =>
        new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Typeface(font), font.Size, brush);

    /// <inheritdoc />
    public double MeasureWidth(string text, GridFont font)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        if (_widths.TryGetValue((text, font), out var w)) return w;
        w = Math.Ceiling(Format(text, font, Brushes.Black).WidthIncludingTrailingWhitespace);
        if (_widths.Count > 20000) _widths.Clear();
        _widths[(text, font)] = w;
        return w;
    }

    /// <inheritdoc />
    public double LineHeight(GridFont font)
    {
        if (font is null) throw new ArgumentNullException(nameof(font));
        if (_lineHeights.TryGetValue(font, out var h)) return h;
        h = Math.Ceiling(Format("Ag", font, Brushes.Black).Height);
        _lineHeights[font] = h;
        return h;
    }

    /// <inheritdoc />
    public double MeasureTextHeight(string text, GridFont font, double maxWidth)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        var ft = Format(text, font, Brushes.Black);
        ft.MaxTextWidth = Math.Max(1, maxWidth);
        return Math.Ceiling(ft.Height);
    }

    /// <inheritdoc />
    public bool TryGetImageSize(string key, byte[] data, out double width, out double height)
    {
        var image = Image(key, data);
        width = image?.PixelSize.Width ?? 0;
        height = image?.PixelSize.Height ?? 0;
        return image is not null;
    }

    /// <summary>Decodes (and caches by <paramref name="key"/>) the bytes of an image; null if it cannot be decoded.</summary>
    public Bitmap? Image(string key, byte[] data)
    {
        if (_images.TryGetValue(key, out var cached) && ReferenceEquals(cached.Data, data)) return cached.Image;
        cached.Image?.Dispose();
        Bitmap? image = null;
        try
        {
            using var stream = new MemoryStream(data);
            image = new Bitmap(stream);
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or NotSupportedException or InvalidOperationException)
        {
            image = null;
        }

        _images[key] = (data, image);
        return image;
    }
}
