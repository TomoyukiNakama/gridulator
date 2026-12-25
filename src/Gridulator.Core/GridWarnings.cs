// Ported from Tabulator (MIT): the console.warn calls for unknown names in src/js/modules/Format/Format.js,
// Sort/Sort.js, Edit/Edit.js, Filter/Filter.js, Validate/Validate.js, ColumnCalcs/ColumnCalcs.js and Page/Page.js.
using System.Diagnostics;
using Gridulator.Modules;

namespace Gridulator;

/// <summary>
/// Reports names in the options that match nothing (a formatter, sorter, editor, header filter, filter type,
/// validator, calculation or page counter that is not registered).
/// </summary>
/// <remarks>
/// Upstream Tabulator writes a <c>console.warn</c> and goes on without the feature (or with a default). Gridulator
/// does the same, and writes the warning with <see cref="Trace.TraceWarning(string)"/>: it shows in the debugger's
/// Output window and in any <see cref="Trace.Listeners"/> the application adds. Names in option objects are checked
/// once, when the column (or the table) is created. Names passed to methods, such as
/// <see cref="FilterModule.SetFilter(string, string, object?)"/>, throw <see cref="ArgumentException"/> instead.
/// </remarks>
internal static class GridWarnings
{
    /// <summary>Writes a warning (upstream <c>console.warn</c>).</summary>
    internal static void Warn(string message) => Trace.TraceWarning("Gridulator: " + message);

    /// <summary>Checks the names in a column's definition (upstream column initialization in each module).</summary>
    internal static void CheckColumn(ColumnDefinition def)
    {
        if (def is null) return;
        var name = def.Title ?? def.Field ?? string.Empty;

        if (def.FormatterFunction is null && def.Formatter is { } formatter && !FormatModule.Formatters.ContainsKey(formatter))
        {
            Warn($"No such formatter found: '{formatter}' (column '{name}'). The column uses \"plaintext\".");
        }

        if (def.SorterFunction is null && def.Sorter is { } sorter && !SortModule.Sorters.ContainsKey(sorter))
        {
            Warn($"No such sorter found: '{sorter}' (column '{name}'). The sorter is chosen from the data, as when Sorter is not set.");
        }

        if (def.Editor is { } editor && !EditorRequest.IsKnownEditor(editor))
        {
            Warn($"No such editor found: '{editor}' (column '{name}'). The column is not editable.");
        }

        if (def.HeaderFilter is { } headerFilter && !EditorRequest.IsKnownEditor(headerFilter))
        {
            Warn($"No such header filter editor found: '{headerFilter}' (column '{name}'). The column has no header filter.");
        }

        if (def.HeaderFilterFunction is null && def.HeaderFilterFunc is { } filterFunc && !FilterModule.Filters.ContainsKey(filterFunc))
        {
            Warn($"No such filter type found: '{filterFunc}' (column '{name}', HeaderFilterFunc). The header filter uses the default type.");
        }

        if (def.Validators is { } validators)
        {
            foreach (var spec in validators)
            {
                var type = ValidateModule.ValidatorType(spec);
                if (!ValidateModule.Validators.ContainsKey(type))
                {
                    Warn($"No such validator found: '{type}' (column '{name}'). The validator is ignored.");
                }
            }
        }

        if (def.TopCalcFormatterFunction is null && def.TopCalcFormatter is { } topFormatter && !FormatModule.Formatters.ContainsKey(topFormatter))
        {
            Warn($"No such formatter found: '{topFormatter}' (column '{name}', TopCalcFormatter). The calculation uses \"plaintext\".");
        }

        if (def.BottomCalcFormatterFunction is null && def.BottomCalcFormatter is { } bottomFormatter && !FormatModule.Formatters.ContainsKey(bottomFormatter))
        {
            Warn($"No such formatter found: '{bottomFormatter}' (column '{name}', BottomCalcFormatter). The calculation uses \"plaintext\".");
        }

        if (def.TopCalcFunction is null && def.TopCalc is { } top && !ColumnCalcsModule.Calculations.ContainsKey(top))
        {
            Warn($"No such calculation found: '{top}' (column '{name}', TopCalc). The calculation is ignored.");
        }

        if (def.BottomCalcFunction is null && def.BottomCalc is { } bottom && !ColumnCalcsModule.Calculations.ContainsKey(bottom))
        {
            Warn($"No such calculation found: '{bottom}' (column '{name}', BottomCalc). The calculation is ignored.");
        }
    }
}
