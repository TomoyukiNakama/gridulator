// Ported from Tabulator (MIT) src/js/modules/Edit/Edit.js
using System.Collections;
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>Describes the editor a platform should show for a cell.</summary>
public sealed class EditorRequest
{
    internal EditorRequest(Cell cell, string editor, ParamBag parameters, object? initialValue)
    {
        Cell = cell;
        Editor = editor;
        Params = parameters;
        InitialValue = initialValue;
    }

    /// <summary>The cell being edited.</summary>
    public Cell Cell { get; }

    /// <summary>Editor kind: input, number, textarea, tickCross, list, date, time, datetime, star, progress, range.</summary>
    public string Editor { get; }

    /// <summary>Editor parameters (<c>editorParams</c>).</summary>
    public ParamBag Params { get; }

    /// <summary>The value to start with.</summary>
    public object? InitialValue { get; }

    /// <summary>Text typed to start the edit (replaces the value in text editors), or null.</summary>
    public string? TypedText { get; internal set; }

    /// <summary>Choices for the "list" editor (from <c>values</c>: list, or dictionary value→label).</summary>
    public IReadOnlyList<KeyValuePair<object?, string>> ListValues()
    {
        if (!Params.TryGetValue("values", out var values) || values is null)
        {
            // valuesLookup: true -> distinct values of the column.
            if (Params.GetBool("valuesLookup"))
            {
                return Cell.Table.RowManager.Rows.Select(r => Cell.Column.GetFieldValue(r.Data))
                    .Where(v => v is not null).Distinct()
                    .Select(v => new KeyValuePair<object?, string>(v, JsValue.ToDisplayString(v))).ToList();
            }

            return Array.Empty<KeyValuePair<object?, string>>();
        }

        if (values is IDictionary<string, object?> map)
            return map.Select(kv => new KeyValuePair<object?, string>(kv.Key, JsValue.ToDisplayString(kv.Value))).ToList();
        if (values is IEnumerable e && values is not string)
            return e.Cast<object?>().Select(v => new KeyValuePair<object?, string>(v, JsValue.ToDisplayString(v))).ToList();
        return Array.Empty<KeyValuePair<object?, string>>();
    }
}

/// <summary>Editing (Tabulator "edit" module). The platform shows the editor; this class owns the session.</summary>
public sealed class EditModule : GridModule
{
    internal EditModule(GridTable table)
        : base(table)
    {
    }

    /// <inheritdoc />
    public override string Name => "edit";

    /// <summary>The cell being edited, or null.</summary>
    public Cell? EditingCell => Current?.Cell;

    /// <summary>The current editor request, or null.</summary>
    public EditorRequest? Current { get; private set; }

    /// <summary>Raised when editing starts; the platform shows an editor for <see cref="Current"/>.</summary>
    public event EventHandler<EditorRequest>? EditStarted;

    /// <summary>Raised when editing ends (committed or cancelled); the platform removes its editor.</summary>
    public event EventHandler<EditorRequest>? EditEnded;

    /// <summary>Raised when an edit is cancelled (Tabulator <c>cellEditCancelled</c>).</summary>
    public event EventHandler<EditorRequest>? EditCancelled;

    /// <summary>True if the cell can be edited (Tabulator <c>allowEdit</c>).</summary>
    public bool IsEditable(Cell cell)
    {
        if (cell is null) throw new ArgumentNullException(nameof(cell));
        var def = cell.Column.Definition;
        if (def.Editor is null || cell.Column.Field is null) return false;
        if (def.EditableFunction is { } f) return f(cell);
        return def.Editable ?? true;
    }

    /// <summary>Starts editing (Tabulator <c>cell.edit</c>). Returns false if the cell is not editable.</summary>
    public bool BeginEdit(Cell cell) => BeginEdit(cell, null);

    /// <summary>Starts editing with typed text that should replace the current value.</summary>
    public bool BeginEdit(Cell cell, string? typedText)
    {
        if (cell is null) throw new ArgumentNullException(nameof(cell));
        if (EditingCell == cell) return true;
        // The platform commits its editor before moving on; anything still open here is abandoned.
        if (Current is not null) Cancel();
        if (!IsEditable(cell)) return false;
        var def = cell.Column.Definition;
        Current = new EditorRequest(cell, def.Editor!, def.EditorParams ?? new ParamBag(), cell.Value) { TypedText = typedText };
        EditStarted?.Invoke(this, Current);
        Table.Invalidate(InvalidationKind.Render);
        return true;
    }

    /// <summary>
    /// Commits a value from the editor (Tabulator editor <c>success</c>). Returns false if blocking
    /// validation failed; the editor should then stay open.
    /// </summary>
    public bool Commit(object? editorValue)
    {
        var req = Current;
        if (req is null) return true;
        var cell = req.Cell;
        var value = Normalize(req, editorValue);

        if (Table.Options.ValidationMode != "manual" && ValidateModule.HasValidators(cell.Column))
        {
            var errors = Table.Validate.Validate(cell, value);
            Table.Validate.SetErrors(cell, errors);
            if (errors.Count > 0)
            {
                Table.RaiseValidationFailed(new ValidationFailedEventArgs(cell, value, errors));
                if (Table.Options.ValidationMode == "blocking")
                {
                    Table.Invalidate(InvalidationKind.Render);
                    return false;
                }
            }
        }

        Current = null;
        if (!JsValue.LooseEquals(cell.Value, value) || cell.Value?.GetType() != value?.GetType())
        {
            if (!(cell.Value is null && value is string s && s.Length == 0))
                Table.SetCellValue(cell, value, CellChangeSource.Edit);
        }

        EditEnded?.Invoke(this, req);
        Table.Invalidate(InvalidationKind.Render);
        return true;
    }

    /// <summary>Cancels editing (Tabulator editor <c>cancel</c>).</summary>
    public void Cancel()
    {
        var req = Current;
        if (req is null) return;
        Current = null;
        if (Table.Options.ValidationMode == "blocking") Table.Validate.SetErrors(req.Cell, Array.Empty<string>());
        EditCancelled?.Invoke(this, req);
        EditEnded?.Invoke(this, req);
        Table.Invalidate(InvalidationKind.Render);
    }

    /// <summary>Converts editor output to the value type the upstream editor would produce.</summary>
    internal static object? Normalize(EditorRequest req, object? value)
    {
        switch (req.Editor)
        {
            case "number":
            case "range":
            case "progress":
            case "star":
                if (value is null) return null;
                if (value is string s && s.Trim().Length == 0) return string.Empty;
                var n = JsValue.ToNumber(value);
                if (double.IsNaN(n)) return value;
                return ToOriginalNumericType(req.InitialValue, n);
            case "tickCross":
                if (value is bool) return value;
                if (req.Params.ContainsKey("trueValue") && Equals(value, req.Params["trueValue"])) return value;
                return JsValue.IsTruthy(value);
            default:
                return value;
        }
    }

    private static object ToOriginalNumericType(object? original, double n)
    {
        switch (original)
        {
            case int: return (int)Math.Round(n);
            case long: return (long)Math.Round(n);
            case decimal: return (decimal)n;
            case float: return (float)n;
            case short: return (short)Math.Round(n);
            case byte: return (byte)Math.Round(n);
            default:
                // Match JavaScript numbers: integers stay integral.
                return n;
        }
    }
}
