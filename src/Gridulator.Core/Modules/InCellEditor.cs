// Ported from Tabulator (MIT) src/js/modules/Edit/defaults/editors/star.js and progress.js
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>
/// The <c>star</c> and <c>progress</c> editors, which upstream draws inside the cell instead of showing an input.
/// Gridulator draws them in <see cref="Rendering.GridPainter"/> and <see cref="Input.GridController"/> sends them the
/// mouse and the keys, so they work the same on every platform.
/// </summary>
/// <remarks>
/// <para>star: the stars of the cell (<c>formatterParams.stars</c> of a "star" formatter, else 5). Hovering a star
/// shows that many stars, a click commits it (a click in the cell beside the stars commits 0), Left and Right change
/// the value, Enter commits it.</para>
/// <para>progress: a bar from <c>min</c> to <c>max</c> (editor params, else the "progress" formatter's, else 0 and
/// 100), in whole percent. Dragging changes it and releasing commits it, Left and Right move it by one percent,
/// Enter and Tab commit it.</para>
/// <para>Escape cancels, and so does a click outside the cell (upstream blur).</para>
/// </remarks>
internal sealed class InCellEditor
{
    private InCellEditor(EditorRequest request)
    {
        Request = request;
        var p = request.Params;
        var column = request.Cell.Column.Definition;
        if (request.Kind == EditorKind.Star)
        {
            // Upstream counts the stars the formatter drew in the cell (5 when there are none).
            var formatterParams = column.Formatter == "star" ? column.FormatterParams : null;
            StarCount = formatterParams is not null && formatterParams.ContainsKey("stars") ? Math.Max(1, (int)formatterParams.GetDouble("stars", 5)) : 5;

            // Upstream Math.min(parseInt(value), maxStars); NaN shows no stars and counts as 0 here.
            var v = JsValue.ParseFloat(request.InitialValue);
            Value = double.IsNaN(v) ? 0 : Math.Max(0, Math.Min(Math.Truncate(v), StarCount));
        }
        else
        {
            var formatterParams = column.Formatter == "progress" ? column.FormatterParams : null;
            Min = Limit(p, formatterParams, "min", 0);
            Max = Limit(p, formatterParams, "max", 100);
            var raw = request.InitialValue;
            var v = JsValue.ParseFloat(JsValue.IsTruthy(raw) ? raw : 0);
            if (double.IsNaN(v)) v = Min;
            v = Math.Max(Min, Math.Min(Max, v));
            Value = Max == Min ? 0 : Math.Round((v - Min) / ((Max - Min) / 100), MidpointRounding.AwayFromZero);
        }
    }

    /// <summary>The edit.</summary>
    public EditorRequest Request { get; }

    /// <summary>True for the star editor, false for the progress editor.</summary>
    public bool IsStar => Request.Kind == EditorKind.Star;

    /// <summary>Number of stars (star editor).</summary>
    public int StarCount { get; }

    /// <summary>The lowest value (progress editor).</summary>
    public double Min { get; }

    /// <summary>The highest value (progress editor).</summary>
    public double Max { get; } = 100;

    /// <summary>The value being edited: stars (star editor) or percent of the bar, 0 to 100 (progress editor).</summary>
    public double Value { get; set; }

    /// <summary>The stars shown while the mouse is over the cell (star editor), or null to show <see cref="Value"/>.</summary>
    public double? Hover { get; set; }

    /// <summary>True while the progress bar is being dragged.</summary>
    public bool Dragging { get; set; }

    /// <summary>What the editor shows: the hovered stars, or the value.</summary>
    public double Shown => Hover ?? Value;

    internal static InCellEditor? For(EditorRequest request) =>
        request.Kind is EditorKind.Star or EditorKind.Progress ? new InCellEditor(request) : null;

    /// <summary>Changes the value by a step (Left/Right): one star, or one percent of the bar.</summary>
    public void Step(int delta)
    {
        Hover = null;
        Value = Math.Max(0, Math.Min(IsStar ? StarCount : 100, Math.Round(Value) + delta));
    }

    /// <summary>
    /// The value to commit: the number of stars, or (upstream progress) <c>(max - min) / 100 * percent + min</c>.
    /// EditModule converts it to the type of the original value.
    /// </summary>
    public object Result() => IsStar ? (int)Value : ((Max - Min) / 100 * Math.Round(Value)) + Min;

    private static double Limit(ParamBag p, ParamBag? formatterParams, string name, double fallback)
    {
        if (p.TryGetValue(name, out var v) && v is not null) return Number(v, fallback);
        if (formatterParams is not null && formatterParams.TryGetValue(name, out var f) && f is not null) return Number(f, fallback);
        return fallback;
    }

    private static double Number(object v, double fallback)
    {
        var n = JsValue.ToNumber(v);
        return double.IsNaN(n) ? fallback : n;
    }
}
