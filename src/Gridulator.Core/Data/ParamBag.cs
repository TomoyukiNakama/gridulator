using System.Globalization;

namespace Gridulator.Data;

/// <summary>
/// Loosely typed parameters, mirroring Tabulator's <c>*Params</c> option objects
/// (e.g. <c>sorterParams</c>, <c>formatterParams</c>). Keys use the upstream names.
/// </summary>
public sealed class ParamBag : Dictionary<string, object?>
{
    /// <summary>Creates an empty bag (keys are case-sensitive like JavaScript).</summary>
    public ParamBag() : base(StringComparer.Ordinal) { }

    /// <summary>Creates a bag from existing values.</summary>
    public ParamBag(IDictionary<string, object?> values) : base(values, StringComparer.Ordinal) { }

    /// <summary>An empty, shared instance. Do not modify.</summary>
    public static ParamBag Empty { get; } = new();

    /// <summary>Gets a string parameter or the default.</summary>
    public string? GetString(string key, string? defaultValue = null) =>
        TryGetValue(key, out var v) && v is not null ? JsValue.ToDisplayString(v) : defaultValue;

    /// <summary>Gets a boolean parameter or the default.</summary>
    public bool GetBool(string key, bool defaultValue = false) =>
        TryGetValue(key, out var v) && v is not null ? JsValue.IsTruthy(v) : defaultValue;

    /// <summary>Gets a numeric parameter or the default (NaN-safe).</summary>
    public double GetDouble(string key, double defaultValue = 0)
    {
        if (!TryGetValue(key, out var v) || v is null) return defaultValue;
        var d = JsValue.ToNumber(v);
        return double.IsNaN(d) ? defaultValue : d;
    }

    /// <summary>Gets an integer parameter, or null when missing or set to <c>false</c>.</summary>
    public int? GetIntOrNull(string key)
    {
        if (!TryGetValue(key, out var v) || v is null || v is false) return null;
        var d = JsValue.ToNumber(v);
        return double.IsNaN(d) ? null : (int)d;
    }

    /// <summary>Gets a typed parameter or the default.</summary>
    public T? Get<T>(string key, T? defaultValue = default)
    {
        if (!TryGetValue(key, out var v) || v is null) return defaultValue;
        if (v is T t) return t;
        try
        {
            return (T?)ValueConverter.ConvertTo(v, typeof(T));
        }
        catch (FormatException)
        {
            return defaultValue;
        }
        catch (InvalidCastException)
        {
            return defaultValue;
        }
    }

    /// <summary>Fluent setter for building bags inline.</summary>
    public ParamBag With(string key, object? value)
    {
        this[key] = value;
        return this;
    }

    /// <summary>Formats a number with the bag's culture-independent rules.</summary>
    internal static string Invariant(double d) => d.ToString(CultureInfo.InvariantCulture);
}
