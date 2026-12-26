using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using Gridulator.Rendering;

namespace Gridulator.WinForms;

/// <summary>
/// <see cref="IGridCanvas"/> on a GDI+ <see cref="Graphics"/>. Coordinates are DIPs (1/96 inch);
/// the caller applies the DPI scale as a world transform.
/// </summary>
internal sealed class GdiCanvas : IGridCanvas
{
    private readonly Graphics _g;
    private readonly Stack<GraphicsState> _clips = new();
    private readonly GdiResources _resources;

    /// <summary>Wraps a graphics object.</summary>
    public GdiCanvas(Graphics graphics, GdiResources resources)
    {
        _g = graphics ?? throw new ArgumentNullException(nameof(graphics));
        _resources = resources ?? throw new ArgumentNullException(nameof(resources));
        _g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        _g.SmoothingMode = SmoothingMode.None;
        _g.PixelOffsetMode = PixelOffsetMode.Half;
        _g.InterpolationMode = InterpolationMode.HighQualityBicubic;
    }

    internal static Color ToColor(GridColor c) => Color.FromArgb(c.A, c.R, c.G, c.B);

    private static RectangleF ToRect(GridRect r) => new((float)r.X, (float)r.Y, (float)r.Width, (float)r.Height);

    private static PointF[] ToPoints(IReadOnlyList<GridPoint> points)
    {
        var result = new PointF[points.Count];
        for (var i = 0; i < points.Count; i++) result[i] = new PointF((float)points[i].X, (float)points[i].Y);
        return result;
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
        using var brush = new SolidBrush(ToColor(color));
        _g.FillRectangle(brush, ToRect(rect));
    }

    /// <inheritdoc />
    public void DrawRectangle(GridRect rect, GridColor color, double thickness)
    {
        // Border drawn inside the rectangle, as four fills (crisp at any DPI).
        var t = thickness;
        FillRectangle(new GridRect(rect.X, rect.Y, rect.Width, t), color);
        FillRectangle(new GridRect(rect.X, rect.Bottom - t, rect.Width, t), color);
        FillRectangle(new GridRect(rect.X, rect.Y + t, t, rect.Height - (2 * t)), color);
        FillRectangle(new GridRect(rect.Right - t, rect.Y + t, t, rect.Height - (2 * t)), color);
    }

    /// <inheritdoc />
    public void DrawLine(GridPoint startPoint, GridPoint endPoint, GridColor color, double thickness)
    {
        using var pen = new Pen(ToColor(color), (float)thickness) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        Smooth(() => _g.DrawLine(pen, (float)startPoint.X, (float)startPoint.Y, (float)endPoint.X, (float)endPoint.Y));
    }

    /// <inheritdoc />
    public void FillPolygon(IReadOnlyList<GridPoint> points, GridColor color)
    {
        using var brush = new SolidBrush(ToColor(color));
        Smooth(() => _g.FillPolygon(brush, ToPoints(points)));
    }

    /// <inheritdoc />
    public void DrawPolygon(IReadOnlyList<GridPoint> points, GridColor color, double thickness)
    {
        using var pen = new Pen(ToColor(color), (float)thickness) { LineJoin = LineJoin.Round };
        Smooth(() => _g.DrawPolygon(pen, ToPoints(points)));
    }

    /// <inheritdoc />
    public void FillEllipse(GridRect rect, GridColor color)
    {
        using var brush = new SolidBrush(ToColor(color));
        Smooth(() => _g.FillEllipse(brush, ToRect(rect)));
    }

    /// <inheritdoc />
    public void FillRoundedRectangle(GridRect rect, double radius, GridColor color)
    {
        if (rect.Width <= 0 || rect.Height <= 0) return;
        var r = (float)Math.Min(radius, Math.Min(rect.Width, rect.Height) / 2);
        if (r <= 0)
        {
            FillRectangle(rect, color);
            return;
        }

        using var path = new GraphicsPath();
        var d = r * 2;
        var x = (float)rect.X;
        var y = (float)rect.Y;
        var right = (float)rect.Right;
        var bottom = (float)rect.Bottom;
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(right - d, y, d, d, 270, 90);
        path.AddArc(right - d, bottom - d, d, d, 0, 90);
        path.AddArc(x, bottom - d, d, d, 90, 90);
        path.CloseFigure();
        using var brush = new SolidBrush(ToColor(color));
        Smooth(() => _g.FillPath(brush, path));
    }

    /// <inheritdoc />
    public void DrawText(string text, GridFont font, GridColor color, GridRect bounds, HorizontalAlign horizontal, VerticalAlign vertical, bool wrap = false, bool underline = false)
    {
        if (string.IsNullOrEmpty(text) || bounds.Width <= 0 || bounds.Height <= 0) return;
        var f = _resources.GetFont(font, underline);
        using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
        format.Alignment = horizontal switch
        {
            HorizontalAlign.Center => StringAlignment.Center,
            HorizontalAlign.Right => StringAlignment.Far,
            _ => StringAlignment.Near,
        };
        format.LineAlignment = vertical switch
        {
            VerticalAlign.Top => StringAlignment.Near,
            VerticalAlign.Bottom => StringAlignment.Far,
            _ => StringAlignment.Center,
        };
        format.Trimming = StringTrimming.EllipsisCharacter;
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        if (!wrap) format.FormatFlags |= StringFormatFlags.NoWrap;
        using var brush = new SolidBrush(ToColor(color));
        _g.DrawString(text, f, brush, ToRect(bounds), format);
    }

    /// <inheritdoc />
    public bool TryGetImageSize(string key, byte[] data, out double width, out double height) => _resources.TryGetImageSize(key, data, out width, out height);

    /// <inheritdoc />
    public void DrawImage(string key, byte[] data, GridRect bounds)
    {
        if (_resources.GetImage(key, data) is { } image) _g.DrawImage(image, ToRect(bounds));
    }

    /// <inheritdoc />
    public void PushClip(GridRect rect)
    {
        _clips.Push(_g.Save());
        _g.IntersectClip(ToRect(rect));
    }

    /// <inheritdoc />
    public void PopClip()
    {
        if (_clips.Count > 0) _g.Restore(_clips.Pop());
    }

    private void Smooth(Action draw)
    {
        var old = _g.SmoothingMode;
        _g.SmoothingMode = SmoothingMode.AntiAlias;
        draw();
        _g.SmoothingMode = old;
    }
}

/// <summary>Font, measurement and image caches shared by a control's canvases.</summary>
internal sealed class GdiResources : ITextMeasurer, IDisposable
{
    private readonly Dictionary<(GridFont, bool), Font> _fonts = new();
    private readonly Dictionary<string, (byte[] Data, Image? Image)> _images = new(StringComparer.Ordinal);
    private readonly Bitmap _measureBitmap = new(1, 1);
    private readonly Graphics _measureGraphics;

    /// <summary>Creates the caches.</summary>
    public GdiResources()
    {
        _measureGraphics = Graphics.FromImage(_measureBitmap);
        _measureGraphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        _measureGraphics.PageUnit = GraphicsUnit.Pixel;
    }

    /// <summary>Gets a cached GDI+ font (size in pixels = DIPs).</summary>
    public Font GetFont(GridFont font, bool underline = false)
    {
        if (font is null) throw new ArgumentNullException(nameof(font));
        if (_fonts.TryGetValue((font, underline), out var f)) return f;
        var style = FontStyle.Regular;
        if (font.Bold) style |= FontStyle.Bold;
        if (font.Italic) style |= FontStyle.Italic;
        if (underline) style |= FontStyle.Underline;
        try
        {
            f = new Font(font.Family, (float)font.Size, style, GraphicsUnit.Pixel);
        }
        catch (ArgumentException)
        {
            f = new Font(FontFamily.GenericSansSerif, (float)font.Size, style, GraphicsUnit.Pixel);
        }

        _fonts[(font, underline)] = f;
        return f;
    }

    /// <inheritdoc />
    public double MeasureWidth(string text, GridFont font)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
        return Math.Ceiling(_measureGraphics.MeasureString(text, GetFont(font), new SizeF(float.MaxValue, float.MaxValue), format).Width);
    }

    /// <inheritdoc />
    public double LineHeight(GridFont font)
    {
        var f = GetFont(font);
        var family = f.FontFamily;
        return Math.Ceiling(f.Size * family.GetLineSpacing(f.Style) / family.GetEmHeight(f.Style));
    }

    /// <inheritdoc />
    public double MeasureTextHeight(string text, GridFont font, double maxWidth)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        using var format = (StringFormat)StringFormat.GenericTypographic.Clone();
        format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
        return Math.Ceiling(_measureGraphics.MeasureString(text, GetFont(font), new SizeF((float)Math.Max(1, maxWidth), float.MaxValue), format).Height);
    }

    /// <inheritdoc />
    public bool TryGetImageSize(string key, byte[] data, out double width, out double height)
    {
        var image = GetImage(key, data);
        width = image?.Width ?? 0;
        height = image?.Height ?? 0;
        return image is not null;
    }

    /// <summary>Decodes (and caches by <paramref name="key"/>) the bytes of an image; null if GDI+ cannot read them.</summary>
    public Image? GetImage(string key, byte[] data)
    {
        if (_images.TryGetValue(key, out var cached) && ReferenceEquals(cached.Data, data)) return cached.Image;
        cached.Image?.Dispose();
        Image? image = null;
        try
        {
            // GDI+ needs the stream for the life of an Image from FromStream: copy it into a Bitmap instead.
            using var stream = new MemoryStream(data);
            using var decoded = Image.FromStream(stream);
            image = new Bitmap(decoded);
        }
        catch (ArgumentException)
        {
            // GDI+ reports data that is not an image this way.
        }
        catch (OutOfMemoryException)
        {
            // ... and unsupported image formats this way.
        }

        _images[key] = (data, image);
        return image;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var f in _fonts.Values) f.Dispose();
        foreach (var i in _images.Values) i.Image?.Dispose();
        _fonts.Clear();
        _images.Clear();
        _measureGraphics.Dispose();
        _measureBitmap.Dispose();
    }
}
