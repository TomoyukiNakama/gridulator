// Ported from Tabulator (MIT) src/js/modules/Edit/defaults/editors/date.js, time.js and datetime.js
using System.Globalization;
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>Which part of a date and time the <c>date</c>, <c>time</c> and <c>datetime</c> editors edit.</summary>
internal enum DateEditorMode
{
    /// <summary>The <c>date</c> editor (upstream input type="date", value "yyyy-MM-dd").</summary>
    Date,

    /// <summary>The <c>time</c> editor (upstream input type="time", value "HH:mm").</summary>
    Time,

    /// <summary>The <c>datetime</c> editor (upstream input type="datetime-local", value "yyyy-MM-ddTHH:mm").</summary>
    DateTime,
}

/// <summary>
/// Converts cell values to and from the value of a date or time picker for the <c>date</c>, <c>time</c> and
/// <c>datetime</c> editors.
/// </summary>
/// <remarks>
/// <para>Upstream gives the browser's input the cell value as is ("yyyy-MM-dd", "HH:mm" or "yyyy-MM-ddTHH:mm"), or,
/// with the <c>format</c> editor param, converts it with luxon: <c>"iso"</c>, <c>"x"</c> (epoch milliseconds), a
/// pattern such as <c>"dd/MM/yyyy"</c>, or <c>true</c> (a luxon DateTime). The edited value goes back the same way.
/// Patterns use luxon tokens; the common ones (yyyy, MM, dd, HH, mm, ss) are the same in .NET.</para>
/// <para>Differs from upstream (C# types): a <see cref="System.DateTime"/>, <see cref="DateTimeOffset"/> or
/// <see cref="TimeSpan"/> value (and DateOnly / TimeOnly on .NET) is edited as that type and keeps it. The
/// <c>date</c> editor then keeps the time of day, and the <c>time</c> editor keeps the date.</para>
/// </remarks>
internal static class DateEditorValue
{
    /// <summary>The mode of an editor name, or null if it is not a date or time editor.</summary>
    internal static DateEditorMode? ModeOf(string? editor) => editor switch
    {
        "date" => DateEditorMode.Date,
        "time" => DateEditorMode.Time,
        "datetime" => DateEditorMode.DateTime,
        _ => null,
    };

    private static string InputPattern(DateEditorMode mode) => mode switch
    {
        DateEditorMode.Date => "yyyy-MM-dd",
        DateEditorMode.Time => "HH:mm",
        _ => "yyyy-MM-dd'T'HH:mm",
    };

    // The forms a browser's input accepts as its value, without the format param.
    private static readonly string[] DateForms = { "yyyy-MM-dd" };
    private static readonly string[] TimeForms = { "HH:mm", "HH:mm:ss", "HH:mm:ss.fff" };
    private static readonly string[] DateTimeForms = { "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd'T'HH:mm:ss.fff", "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss" };

    /// <summary>
    /// The picker's value for a cell value: a date and time on the local clock (kind Unspecified), or null for an
    /// empty or unreadable value (the picker starts empty, as the browser's input does).
    /// </summary>
    internal static DateTime? ToPicker(object? value, ParamBag parameters, DateEditorMode mode)
    {
        switch (value)
        {
            case null:
                return null;
            case System.DateTime dt:
                return System.DateTime.SpecifyKind(dt, DateTimeKind.Unspecified);
            case DateTimeOffset dto:
                return dto.DateTime;
            case TimeSpan ts:
                return System.DateTime.Today.Add(ts);
#if NET
            case DateOnly d:
                return d.ToDateTime(TimeOnly.MinValue);
            case TimeOnly t:
                return System.DateTime.Today.Add(t.ToTimeSpan());
#endif
        }

        var format = parameters.TryGetValue("format", out var f) ? f : null;
        if (format is string pattern && pattern.Length > 0) return Parse(value, pattern);

        var s = JsValue.ToDisplayString(value).Trim();
        if (s.Length == 0) return null;
        var forms = mode switch
        {
            DateEditorMode.Date => DateForms,
            DateEditorMode.Time => TimeForms,
            _ => DateTimeForms,
        };
        return System.DateTime.TryParseExact(s, forms, CultureInfo.InvariantCulture, DateTimeStyles.None, out var exact) ? exact : null;
    }

    // luxon DateTime.fromMillis / fromISO / fromFormat: the result is on the local clock.
    private static DateTime? Parse(object? value, string format)
    {
        if (format == "x")
        {
            var ms = JsValue.ToNumber(value);
            if (double.IsNaN(ms)) return null;
            return DateTimeOffset.FromUnixTimeMilliseconds((long)ms).ToLocalTime().DateTime;
        }

        var s = JsValue.ToDisplayString(value).Trim();
        if (s.Length == 0) return null;
        if (format == "iso")
        {
            if (!System.DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var iso)) return null;
            return iso.Kind == DateTimeKind.Unspecified ? iso : System.DateTime.SpecifyKind(iso.ToLocalTime(), DateTimeKind.Unspecified);
        }

        return System.DateTime.TryParseExact(s, DateParsing.ToDotNetFormat(format), CultureInfo.InvariantCulture, DateTimeStyles.None, out var r)
            ? r
            : null;
    }

    /// <summary>
    /// The value to commit for the picker's value <paramref name="picked"/> (null: the picker was cleared).
    /// Returns <paramref name="initialValue"/> itself when the picker still shows it (upstream cancels the edit when
    /// the input's value did not change).
    /// </summary>
    internal static object? FromPicker(DateTime? picked, object? initialValue, ParamBag parameters, DateEditorMode mode)
    {
        var before = ToPicker(initialValue, parameters, mode);
        if (Same(picked, before, mode)) return initialValue;

        if (picked is not { } p)
        {
            // Upstream commits the input's empty value "". A typed value has no empty text: null.
            return initialValue is string || initialValue is null && !parameters.ContainsKey("format") ? string.Empty : null;
        }

        switch (initialValue)
        {
            case System.DateTime dt:
                return System.DateTime.SpecifyKind(Merge(dt, p, mode), dt.Kind);
            case DateTimeOffset dto:
                return new DateTimeOffset(Merge(dto.DateTime, p, mode), dto.Offset);
            case TimeSpan:
                return p.TimeOfDay;
#if NET
            case DateOnly:
                return DateOnly.FromDateTime(p);
            case TimeOnly:
                return TimeOnly.FromDateTime(p);
#endif
        }

        var format = parameters.TryGetValue("format", out var f) ? f : null;
        switch (format)
        {
            case true:
                return p; // upstream: a luxon DateTime
            case "x":
                return new DateTimeOffset(System.DateTime.SpecifyKind(p, DateTimeKind.Local)).ToUnixTimeMilliseconds();
            case "iso":
                return new DateTimeOffset(System.DateTime.SpecifyKind(p, DateTimeKind.Local)).ToString("yyyy-MM-dd'T'HH:mm:ss.fffzzz", CultureInfo.InvariantCulture);
            case string pattern when pattern.Length > 0:
                return p.ToString(DateParsing.ToDotNetFormat(pattern), CultureInfo.InvariantCulture);
            default:
                return p.ToString(InputPattern(mode), CultureInfo.InvariantCulture);
        }
    }

    /// <summary>The earliest or latest date the <c>date</c> editor accepts (<c>min</c> / <c>max</c> params, upstream date editor only).</summary>
    internal static DateTime? Limit(ParamBag parameters, string name, DateEditorMode mode)
    {
        if (mode != DateEditorMode.Date || !parameters.TryGetValue(name, out var v) || v is null) return null;
        return ToPicker(v, parameters, mode)?.Date;
    }

    // The date editor changes the date, the time editor the time of day; the datetime editor both (to the minute).
    private static DateTime Merge(DateTime original, DateTime picked, DateEditorMode mode)
    {
        var o = System.DateTime.SpecifyKind(original, DateTimeKind.Unspecified);
        return mode switch
        {
            DateEditorMode.Date => picked.Date + o.TimeOfDay,
            DateEditorMode.Time => o.Date + picked.TimeOfDay,
            _ => picked,
        };
    }

    // The pickers show minutes, not seconds (as the browser's inputs do by default): a value whose seconds the picker
    // could not show is unchanged if the minutes are.
    private static bool Same(DateTime? a, DateTime? b, DateEditorMode mode)
    {
        if (a is null || b is null) return a is null && b is null;
        return mode switch
        {
            DateEditorMode.Date => a.Value.Date == b.Value.Date,
            DateEditorMode.Time => ToMinute(a.Value).TimeOfDay == ToMinute(b.Value).TimeOfDay,
            _ => ToMinute(a.Value) == ToMinute(b.Value),
        };
    }

    private static DateTime ToMinute(DateTime d) => new(d.Ticks - (d.Ticks % TimeSpan.TicksPerMinute));
}
