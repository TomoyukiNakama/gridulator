namespace Gridulator.Rendering;

/// <summary>
/// The drawing surface each platform implements. <see cref="GridPainter"/> draws the whole grid
/// through this interface, so all platforms render identically. Coordinates are DIPs.
/// </summary>
internal interface IGridCanvas : ITextMeasurer
{
    /// <summary>Fills a rectangle.</summary>
    void FillRectangle(GridRect rect, GridColor color);

    /// <summary>Strokes a rectangle outline inside <paramref name="rect"/>.</summary>
    void DrawRectangle(GridRect rect, GridColor color, double thickness);

    /// <summary>Draws a line.</summary>
    void DrawLine(GridPoint startPoint, GridPoint endPoint, GridColor color, double thickness);

    /// <summary>Fills a polygon.</summary>
    void FillPolygon(IReadOnlyList<GridPoint> points, GridColor color);

    /// <summary>Draws a polygon outline.</summary>
    void DrawPolygon(IReadOnlyList<GridPoint> points, GridColor color, double thickness);

    /// <summary>Fills an ellipse.</summary>
    void FillEllipse(GridRect rect, GridColor color);

    /// <summary>Fills a rounded rectangle.</summary>
    void FillRoundedRectangle(GridRect rect, double radius, GridColor color);

    /// <summary>
    /// Draws text inside <paramref name="bounds"/>, clipped, with an ellipsis when a single line does not fit.
    /// </summary>
    void DrawText(string text, GridFont font, GridColor color, GridRect bounds, HorizontalAlign horizontal, VerticalAlign vertical, bool wrap = false, bool underline = false);

    /// <summary>Draws an image that <see cref="ITextMeasurer.TryGetImageSize"/> decoded, stretched to <paramref name="bounds"/>.</summary>
    void DrawImage(string key, byte[] data, GridRect bounds);

    /// <summary>Restricts drawing to a rectangle until the matching <see cref="PopClip"/>.</summary>
    void PushClip(GridRect rect);

    /// <summary>Removes the last clip.</summary>
    void PopClip();
}
