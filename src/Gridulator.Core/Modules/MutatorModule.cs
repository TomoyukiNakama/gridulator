// Ported from Tabulator (MIT) src/js/modules/Mutator/Mutator.js and Accessor/Accessor.js
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>Applies column mutators on data entry and accessors on data output.</summary>
public sealed class MutatorModule : GridModule
{
    internal MutatorModule(GridTable table)
        : base(table)
    {
    }

    /// <inheritdoc />
    public override string Name => "mutator";

    /// <summary>When false, mutators are skipped (Tabulator <c>enable/disable</c>).</summary>
    public bool Enabled { get; set; } = true;

    internal void MutateRow(Row row, string type)
    {
        if (!Enabled) return;
        foreach (var column in Table.Columns.Leaves)
        {
            if (column.Definition.Mutator is null || column.Accessor is null) continue;
            var value = column.Accessor.HasValue(row.Data) ? column.GetFieldValue(row.Data) : null;
            column.SetFieldValue(row.Data, column.Definition.Mutator(value, row.Data, type, column.Definition.MutatorParams ?? new ParamBag(), null));
        }
    }

    internal object? MutateValue(Column column, object? value, object data, string type, Cell? cell)
    {
        if (!Enabled || column.Definition.Mutator is not { } m) return value;
        return m(value, data, type, column.Definition.MutatorParams ?? new ParamBag(), cell);
    }

    /// <summary>
    /// Returns a dictionary copy of a row's data with accessors applied (Tabulator <c>getData(type)</c>
    /// for "clipboard"/"download"); only fields that have columns are included.
    /// </summary>
    internal Dictionary<string, object?> GetAccessedData(Row row, string type)
    {
        if (row is null) throw new ArgumentNullException(nameof(row));
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);
        foreach (var column in Table.Columns.Leaves)
        {
            if (column.Field is null) continue;
            var value = column.GetFieldValue(row.Data);
            if (column.Definition.Accessor is { } acc) value = acc(value, row.Data, type, column.Definition.AccessorParams ?? new ParamBag(), row.GetCell(column));
            result[column.Field] = value;
        }

        return result;
    }
}
