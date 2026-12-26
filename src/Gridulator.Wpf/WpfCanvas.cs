using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Gridulator.Rendering;

namespace Gridulator.Wpf;

/// <summary><see cref="IGridCanvas"/> on a WPF <see cref="DrawingContext"/>. Coordinates are DIPs.</summary>
internal sealed class WpfCanvas : IGridCanvas
{
    private readonly DrawingContext _dc;
    private readonly WpfResources _resources;
    private readonly double _scale;

    /// <summary>Wraps a drawing context. <paramref name="pixelsPerDip"/> is used for text and pixel snapping.</summary>
    public WpfCanvas(DrawingContext context, WpfResources resources, double pixelsPerDip)
    {
        _dc = context ?? throw new ArgumentNullException(nameof(context));
        _resources = resources ?? throw new ArgumentNullException(nameof(resources));
        _scale = pixelsPerDip <= 0 ? 1 : pixelsPerDip;
    }

    private double Snap(double v) => Math.Round(v * _scale) / _scale;

    private Rect SnapRect(GridRect r)
    {
        var x0 = Snap(r.X);
        var y0 = Snap(r.Y);
        return new Rect(x0, y0, Math.Max(0, Snap(r.Right) - x0), Math.Max(0, Snap(r.Bottom) - y0));
    }

    private static Point[] ToPoints(IReadOnlyList<GridPoint> points)
    {
        var result = new Point[points.Count];
        for (var i = 0; i < points.Count; i++) result[i] = new Point(points[i].X, points[i].Y);
        return result;
    }

    private static StreamGeometry Polygon(IReadOnlyList<GridPoint> points)
    {
        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            var pts = ToPoints(points);
            ctx.BeginFigure(pts[0], isFilled: true, isClosed: true);
            ctx.PolyLineTo(pts.Skip(1).ToList(), isStroked: true, isSmoothJoin: true);
        }

        geometry.Freeze();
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
        if (r.Width <= 0 || r.Height <= 0)
        {
            // Keep hairlines visible at fractional scales: at least one device pixel.
            r = new Rect(r.X, r.Y, Math.Max(r.Width, 1 / _scale), Math.Max(r.Height, 1 / _scale));
        }

        _dc.DrawRectangle(_resources.Brush(color), null, r);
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
        _dc.DrawEllipse(_resources.Brush(color), null, new Point(rect.X + (rect.Width / 2), rect.Y + (rect.Height / 2)), rect.Width / 2, rect.Height / 2);

    /// <inheritdoc />
    public void FillRoundedRectangle(GridRect rect, double radius, GridColor color)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        _dc.DrawRoundedRectangle(_resources.Brush(color), null, SnapRect(rect), radius, radius);
    }

    /// <inheritdoc />
    public void DrawText(string text, GridFont font, GridColor color, GridRect bounds, HorizontalAlign horizontal, VerticalAlign vertical, bool wrap = false, bool underline = false)
    {
        if (string.IsNullOrEmpty(text) || bounds.Width <= 0 || bounds.Height <= 0) return;
        var ft = _resources.Format(text, font, _resources.Brush(color), _scale);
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
        _dc.PushClip(new RectangleGeometry(new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height)));
        _dc.DrawText(ft, new Point(bounds.X, Snap(y)));
        _dc.Pop();
    }

    /// <inheritdoc />
    public bool TryGetImageSize(string key, byte[] data, out double width, out double height) => _resources.TryGetImageSize(key, data, out width, out height);

    /// <inheritdoc />
    public void DrawImage(string key, byte[] data, GridRect bounds)
    {
        if (_resources.Image(key, data) is { } image) _dc.DrawImage(image, new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height));
    }

    /// <inheritdoc />
    public void PushClip(GridRect rect) => _dc.PushClip(new RectangleGeometry(SnapRect(rect)));

    /// <inheritdoc />
    public void PopClip() => _dc.Pop();
}

/// <summary>Brush, typeface, measurement and image caches for the WPF control.</summary>
internal sealed class WpfResources : ITextMeasurer
{
    private readonly Dictionary<GridColor, SolidColorBrush> _brushes = new();
    private readonly Dictionary<(GridColor, double), Pen> _pens = new();
    private readonly Dictionary<GridFont, Typeface> _typefaces = new();
    private readonly Dictionary<(string, GridFont), double> _widths = new();
    private readonly Dictionary<string, (byte[] Data, BitmapSource? Image)> _images = new(StringComparer.Ordinal);

    /// <summary>Pixels per DIP used when measuring (set by the control from its DPI).</summary>
    public double PixelsPerDip { get; set; } = 1;

    /// <summary>A frozen brush.</summary>
    public SolidColorBrush Brush(GridColor c)
    {
        if (_brushes.TryGetValue(c, out var b)) return b;
        b = new SolidColorBrush(Color.FromArgb(c.A, c.R, c.G, c.B));
        b.Freeze();
        _brushes[c] = b;
        return b;
    }

    /// <summary>A frozen pen with round caps.</summary>
    public Pen Pen(GridColor c, double thickness)
    {
        if (_pens.TryGetValue((c, thickness), out var p)) return p;
        p = new Pen(Brush(c), thickness) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };
        p.Freeze();
        _pens[(c, thickness)] = p;
        return p;
    }

    /// <summary>The WPF typeface for a grid font.</summary>
    public Typeface Typeface(GridFont font)
    {
        if (font is null) throw new ArgumentNullException(nameof(font));
        if (_typefaces.TryGetValue(font, out var t)) return t;
        t = new Typeface(new FontFamily(font.Family), font.Italic ? FontStyles.Italic : FontStyles.Normal,
            font.Bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal);
        _typefaces[font] = t;
        return t;
    }

    /// <summary>Creates formatted text.</summary>
    public FormattedText Format(string text, GridFont font, Brush brush, double pixelsPerDip) =>
        new(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Typeface(font), font.Size, brush, pixelsPerDip);

    /// <inheritdoc />
    public double MeasureWidth(string text, GridFont font)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        if (_widths.TryGetValue((text, font), out var w)) return w;
        w = Math.Ceiling(Format(text, font, Brushes.Black, PixelsPerDip).WidthIncludingTrailingWhitespace);
        if (_widths.Count > 20000) _widths.Clear();
        _widths[(text, font)] = w;
        return w;
    }

    /// <inheritdoc />
    public double LineHeight(GridFont font) => Math.Ceiling(Typeface(font).FontFamily.LineSpacing * font.Size);

    /// <inheritdoc />
    public double MeasureTextHeight(string text, GridFont font, double maxWidth)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        var ft = Format(text, font, Brushes.Black, PixelsPerDip);
        ft.MaxTextWidth = Math.Max(1, maxWidth);
        return Math.Ceiling(ft.Height);
    }

    /// <inheritdoc />
    public bool TryGetImageSize(string key, byte[] data, out double width, out double height)
    {
        var image = Image(key, data);
        width = image?.PixelWidth ?? 0;
        height = image?.PixelHeight ?? 0;
        return image is not null;
    }

    /// <summary>Decodes (and caches by <paramref name="key"/>) the bytes of an image; null if WPF cannot read them.</summary>
    public BitmapSource? Image(string key, byte[] data)
    {
        if (_images.TryGetValue(key, out var cached) && ReferenceEquals(cached.Data, data)) return cached.Image;
        BitmapSource? image = null;
        try
        {
            using var stream = new System.IO.MemoryStream(data);
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.StreamSource = stream;
            bitmap.EndInit();
            bitmap.Freeze();
            image = bitmap;
        }
        catch (Exception ex) when (ex is System.IO.IOException or NotSupportedException or ArgumentException or InvalidOperationException
            or System.Runtime.InteropServices.COMException or System.IO.FileFormatException)
        {
            image = null;
        }

        _images[key] = (data, image);
        return image;
    }
}
