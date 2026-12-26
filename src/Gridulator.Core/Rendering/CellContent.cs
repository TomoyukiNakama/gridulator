namespace Gridulator.Rendering;

/// <summary>
/// What a formatter wants drawn in a cell. Replaces Tabulator's HTML-returning formatters:
/// each platform knows how to draw every content type.
/// </summary>
public abstract class CellContent
{
    /// <summary>Optional cell background (e.g. the "color" formatter).</summary>
    public GridColor? Background { get; set; }

    /// <summary>Plain text used for clipboard/export/tooltips and accessibility.</summary>
    public abstract string PlainText { get; }

    /// <summary>Empty content.</summary>
    public static CellContent Empty => new TextContent(string.Empty);

    /// <summary>Text content.</summary>
    public static TextContent FromText(string text) => new(text);
}

/// <summary>Text, optionally styled or acting as a link.</summary>
public sealed class TextContent : CellContent
{
    /// <summary>Creates text content.</summary>
    public TextContent(string text) => Text = text ?? string.Empty;

    /// <summary>The text.</summary>
    public string Text { get; }

    /// <summary>Text color override.</summary>
    public GridColor? Foreground { get; set; }

    /// <summary>Bold text.</summary>
    public bool Bold { get; set; }

    /// <summary>Italic text.</summary>
    public bool Italic { get; set; }

    /// <summary>Underlined text.</summary>
    public bool Underline { get; set; }

    /// <summary>Wrap text over multiple lines (textarea formatter).</summary>
    public bool Wrap { get; set; }

    /// <summary>Link target when the text is a link.</summary>
    public string? Url { get; set; }

    /// <inheritdoc />
    public override string PlainText => Text;
}

/// <summary>A tick, a cross or nothing (tickCross / tick formatter).</summary>
public sealed class TickCrossContent : CellContent
{
    /// <summary>Creates tick/cross content.</summary>
    public TickCrossContent(bool? value) => Value = value;

    /// <summary>true = tick, false = cross (or empty if crosses are hidden), null = empty.</summary>
    public bool? Value { get; }

    /// <summary>Draw a cross for false values.</summary>
    public bool ShowCross { get; set; } = true;

    /// <inheritdoc />
    public override string PlainText => Value switch { true => "true", false => "false", _ => string.Empty };
}

/// <summary>A horizontal progress bar (progress formatter).</summary>
public sealed class ProgressContent : CellContent
{
    /// <summary>Creates progress content.</summary>
    public ProgressContent(double fraction, GridColor color)
    {
        Fraction = fraction;
        Color = color;
    }

    /// <summary>Filled fraction, 0..1.</summary>
    public double Fraction { get; }

    /// <summary>Bar color.</summary>
    public GridColor Color { get; }

    /// <summary>Optional legend text.</summary>
    public string? Legend { get; set; }

    /// <summary>Legend color.</summary>
    public GridColor? LegendColor { get; set; }

    /// <summary>Legend alignment.</summary>
    public HorizontalAlign LegendAlign { get; set; } = HorizontalAlign.Center;

    /// <inheritdoc />
    public override string PlainText => Legend ?? Math.Round(Fraction * 100).ToString(System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>Star rating (star formatter).</summary>
public sealed class StarContent : CellContent
{
    /// <summary>Creates star content.</summary>
    public StarContent(double value, int stars)
    {
        Value = value;
        Stars = stars;
    }

    /// <summary>Number of filled stars.</summary>
    public double Value { get; }

    /// <summary>Total stars.</summary>
    public int Stars { get; }

    /// <inheritdoc />
    public override string PlainText => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

/// <summary>A filled circle (traffic formatter).</summary>
public sealed class TrafficLightContent : CellContent
{
    /// <summary>Creates a traffic light.</summary>
    public TrafficLightContent(GridColor color, string text)
    {
        Color = color;
        Text = text;
    }

    /// <summary>Light color.</summary>
    public GridColor Color { get; }

    /// <summary>Underlying value as text.</summary>
    public string Text { get; }

    /// <inheritdoc />
    public override string PlainText => Text;
}

/// <summary>A switch (toggle formatter).</summary>
public sealed class ToggleContent : CellContent
{
    /// <summary>Creates a toggle.</summary>
    public ToggleContent(bool on, GridColor onColor, GridColor offColor)
    {
        On = on;
        OnColor = onColor;
        OffColor = offColor;
    }

    /// <summary>Switch state.</summary>
    public bool On { get; }

    /// <summary>Color when on.</summary>
    public GridColor OnColor { get; }

    /// <summary>Color when off.</summary>
    public GridColor OffColor { get; }

    /// <inheritdoc />
    public override string PlainText => On ? "true" : "false";
}

/// <summary>Icon-like content (buttonTick, buttonCross, handle).</summary>
public sealed class GlyphContent : CellContent
{
    /// <summary>Creates a glyph.</summary>
    public GlyphContent(GlyphKind kind) => Kind = kind;

    /// <summary>The glyph.</summary>
    public GlyphKind Kind { get; }

    /// <inheritdoc />
    public override string PlainText => string.Empty;
}

/// <summary>Glyphs a platform must be able to draw.</summary>
public enum GlyphKind
{
    /// <summary>Tick mark.</summary>
    Tick,

    /// <summary>Cross mark.</summary>
    Cross,

    /// <summary>Drag handle (three bars).</summary>
    Handle,

    /// <summary>A round button with a plus: opens a list (the closed <c>responsiveCollapse</c> toggle).</summary>
    Expand,

    /// <summary>A round button with a minus: closes a list (the open <c>responsiveCollapse</c> toggle).</summary>
    Collapse,
}

/// <summary>An image loaded from a URL or path (image formatter).</summary>
public sealed class ImageContent : CellContent
{
    /// <summary>Creates image content.</summary>
    public ImageContent(string source) => Source = source ?? string.Empty;

    /// <summary>Image URL or file path.</summary>
    public string Source { get; }

    /// <summary>Requested width, if any.</summary>
    public double? Width { get; set; }

    /// <summary>Requested height, if any.</summary>
    public double? Height { get; set; }

    /// <inheritdoc />
    public override string PlainText => Source;
}

/// <summary>A selection checkbox (rowSelection formatter).</summary>
public sealed class CheckboxContent : CellContent
{
    /// <summary>Creates a checkbox.</summary>
    public CheckboxContent(bool? isChecked) => IsChecked = isChecked;

    /// <summary>true, false, or null for indeterminate.</summary>
    public bool? IsChecked { get; }

    /// <inheritdoc />
    public override string PlainText => string.Empty;
}
