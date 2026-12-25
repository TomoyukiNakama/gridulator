// Ported from Tabulator (MIT) src/js/core/column/Column.js (getFieldValue / setFieldValue, nested fields).
using System.Collections;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Reflection;

namespace Gridulator.Data;

/// <summary>
/// Reads and writes a (possibly nested) field on a row's data object.
/// Supports <see cref="IDictionary{TKey,TValue}"/> with string keys, non-generic
/// <see cref="IDictionary"/>, <see cref="ICustomTypeDescriptor"/> items such as DataRowView (through their property
/// descriptors), and plain objects (public properties and fields).
/// </summary>
internal sealed class FieldAccessor
{
    private static readonly ConcurrentDictionary<(Type, string), MemberAccess?> MemberCache = new();

    private readonly string[] _path;

    /// <summary>Creates an accessor for <paramref name="field"/>, splitting on <paramref name="nestedSeparator"/>.</summary>
    public FieldAccessor(string field, string? nestedSeparator = ".")
    {
        Field = field ?? throw new ArgumentNullException(nameof(field));
        _path = string.IsNullOrEmpty(nestedSeparator) || field.IndexOf(nestedSeparator!, StringComparison.Ordinal) < 0
            ? new[] { field }
            : field.Split(new[] { nestedSeparator! }, StringSplitOptions.None);
    }

    /// <summary>The full field name.</summary>
    public string Field { get; }

    /// <summary>True if the field is nested (contains the separator).</summary>
    public bool IsNested => _path.Length > 1;

    /// <summary>Gets the value; null if any part of the path is missing.</summary>
    public object? GetValue(object? data)
    {
        var current = data;
        foreach (var part in _path)
        {
            if (current is null) return null;
            if (!TryGetMember(current, part, out current)) return null;
        }

        return current;
    }

    /// <summary>True if the field exists on the data (JavaScript "!== undefined").</summary>
    public bool HasValue(object? data)
    {
        var current = data;
        foreach (var part in _path)
        {
            if (current is null) return false;
            if (!TryGetMember(current, part, out current)) return false;
        }

        return true;
    }

    /// <summary>Sets the value, creating intermediate dictionaries for dictionary-based data.</summary>
    public void SetValue(object data, object? value)
    {
        if (data is null) throw new ArgumentNullException(nameof(data));
        var current = data;
        for (var i = 0; i < _path.Length - 1; i++)
        {
            if (!TryGetMember(current, _path[i], out var next) || next is null)
            {
                next = new Dictionary<string, object?>();
                SetMember(current, _path[i], next);
            }

            current = next;
        }

        SetMember(current, _path[_path.Length - 1], value);
    }

    /// <summary>
    /// The declared type of the field on <paramref name="data"/> (property, field or property descriptor type), or
    /// <see langword="null"/> when the data is a dictionary, an intermediate part of the path is missing, or the
    /// member does not exist.
    /// </summary>
    public Type? GetMemberType(object? data)
    {
        var current = data;
        for (var i = 0; i < _path.Length - 1; i++)
        {
            if (current is null || !TryGetMember(current, _path[i], out current)) return null;
        }

        var name = _path[_path.Length - 1];
        switch (current)
        {
            case null:
            case IDictionary<string, object?>:
            case IReadOnlyDictionary<string, object?>:
            case IDictionary:
                return null;
            case ICustomTypeDescriptor:
                return FindDescriptor(current, name)?.PropertyType;
        }

        return GetMember(current.GetType(), name)?.MemberType;
    }

    private static bool TryGetMember(object target, string name, out object? value)
    {
        switch (target)
        {
            case IDictionary<string, object?> d:
                return d.TryGetValue(name, out value);
            case IReadOnlyDictionary<string, object?> rd:
                return rd.TryGetValue(name, out value);
            case IDictionary nd:
                if (nd.Contains(name)) { value = nd[name]; return true; }
                value = null;
                return false;
            case ICustomTypeDescriptor:
                var descriptor = FindDescriptor(target, name);
                if (descriptor is null) { value = null; return false; }
                value = descriptor.GetValue(target);
                if (value is DBNull) value = null;
                return true;
        }

        var member = GetMember(target.GetType(), name);
        if (member is null) { value = null; return false; }
        value = member.Get(target);
        return true;
    }

    private static void SetMember(object target, string name, object? value)
    {
        switch (target)
        {
            case IDictionary<string, object?> d:
                d[name] = value;
                return;
            case IDictionary nd:
                nd[name] = value;
                return;
            case ICustomTypeDescriptor:
                var descriptor = FindDescriptor(target, name)
                    ?? throw new InvalidOperationException($"Item '{target.GetType().Name}' has no property '{name}'.");
                if (descriptor.IsReadOnly) throw new InvalidOperationException($"Property '{name}' is read-only.");
                // A DataTable stores "no value" as DBNull, not as the column type's default.
                var converted = value is null && target is System.Data.DataRowView ? DBNull.Value : ValueConverter.ConvertForField(value, descriptor.PropertyType);
                descriptor.SetValue(target, converted);

                // A DataRowView starts an edit on the first write; end it so the DataTable gets the value.
                if (target is System.Data.DataRowView { IsEdit: true } rowView) rowView.EndEdit();
                return;
        }

        var member = GetMember(target.GetType(), name)
            ?? throw new InvalidOperationException($"Type '{target.GetType().Name}' has no writable member '{name}'.");
        member.Set(target, value);
    }

    private static PropertyDescriptor? FindDescriptor(object target, string name)
    {
        var properties = TypeDescriptor.GetProperties(target);
        return properties.Find(name, ignoreCase: false) ?? properties.Find(name, ignoreCase: true);
    }

    private static MemberAccess? GetMember(Type type, string name) =>
        MemberCache.GetOrAdd((type, name), static key => MemberAccess.Create(key.Item1, key.Item2));

    private sealed class MemberAccess
    {
        private readonly PropertyInfo? _property;
        private readonly FieldInfo? _field;

        private MemberAccess(PropertyInfo? property, FieldInfo? field)
        {
            _property = property;
            _field = field;
        }

        public Type MemberType => _property?.PropertyType ?? _field!.FieldType;

        public static MemberAccess? Create(Type type, string name)
        {
            const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public;
            var p = type.GetProperty(name, Flags) ?? type.GetProperty(name, Flags | BindingFlags.IgnoreCase);
            if (p is not null && p.GetIndexParameters().Length == 0) return new MemberAccess(p, null);
            var f = type.GetField(name, Flags) ?? type.GetField(name, Flags | BindingFlags.IgnoreCase);
            return f is null ? null : new MemberAccess(null, f);
        }

        public object? Get(object target) => _property is not null ? _property.GetValue(target) : _field!.GetValue(target);

        public void Set(object target, object? value)
        {
            var converted = ValueConverter.ConvertForField(value, MemberType);
            if (_property is not null)
            {
                if (!_property.CanWrite) throw new InvalidOperationException($"Property '{_property.Name}' is read-only.");
                _property.SetValue(target, converted);
            }
            else
            {
                _field!.SetValue(target, converted);
            }
        }
    }
}
