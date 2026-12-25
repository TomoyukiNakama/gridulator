using System.Globalization;

namespace Gridulator.Data;

/// <summary>Converts loosely typed values (e.g. editor text) to a CLR target type.</summary>
internal static class ValueConverter
{
    /// <summary>Converts <paramref name="value"/> to <paramref name="target"/>, best effort.</summary>
    public static object? ConvertTo(object? value, Type target)
    {
        if (target is null) throw new ArgumentNullException(nameof(target));
        var underlying = Nullable.GetUnderlyingType(target);
        var isNullable = underlying is not null || !target.IsValueType;
        var t = underlying ?? target;

        if (value is null || (value is string s0 && s0.Length == 0 && t != typeof(string)))
        {
            if (isNullable) return null;
            return Activator.CreateInstance(t);
        }

        if (t.IsInstanceOfType(value)) return value;
        if (t == typeof(object)) return value;
        if (t == typeof(string)) return JsValue.ToDisplayString(value);

        if (t.IsEnum)
        {
            if (value is string es) return Enum.Parse(t, es, ignoreCase: true);
            return Enum.ToObject(t, value);
        }

        if (t == typeof(bool))
        {
            if (value is string bs)
            {
                if (bool.TryParse(bs, out var b)) return b;
                return bs == "1";
            }

            return JsValue.IsTruthy(value);
        }

        if (t == typeof(DateTime) && value is string ds)
            return DateTime.Parse(ds, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces);
        if (t == typeof(DateTimeOffset) && value is string dos)
            return DateTimeOffset.Parse(dos, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces);
        if (t == typeof(TimeSpan) && value is string ts)
            return TimeSpan.Parse(ts, CultureInfo.CurrentCulture);
        if (t == typeof(Guid) && value is string gs)
            return Guid.Parse(gs);

        if (value is string ns && IsNumericType(t))
        {
            var d = JsValue.ToNumber(ns);
            if (double.IsNaN(d)) throw new FormatException($"'{ns}' is not a number.");
            return Convert.ChangeType(d, t, CultureInfo.InvariantCulture);
        }

        return Convert.ChangeType(value, t, CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Converts a value that is about to be written to a data field. Conversion failures are reported as
    /// <see cref="ValueConversionException"/> so that callers can tell them apart from exceptions thrown by the
    /// field's own setter.
    /// </summary>
    public static object? ConvertForField(object? value, Type target)
    {
        try
        {
            return ConvertTo(value, target);
        }
        catch (Exception ex) when (ex is FormatException || ex is InvalidCastException || ex is OverflowException || ex is ArgumentException)
        {
            throw new ValueConversionException(value, target, ex);
        }
    }

    /// <summary>True for CLR numeric types.</summary>
    public static bool IsNumericType(Type t) => t == typeof(byte) || t == typeof(sbyte) || t == typeof(short)
        || t == typeof(ushort) || t == typeof(int) || t == typeof(uint) || t == typeof(long) || t == typeof(ulong)
        || t == typeof(float) || t == typeof(double) || t == typeof(decimal);
}

/// <summary>A value could not be converted to the type of the data field it was written to.</summary>
internal sealed class ValueConversionException : FormatException
{
    public ValueConversionException(object? value, Type target, Exception inner)
        : base($"'{value}' cannot be converted to {target.Name}.", inner)
    {
    }
}
