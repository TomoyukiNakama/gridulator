// Ported from Tabulator (MIT) src/js/modules/Edit/Edit.js
using System.Collections;
using Gridulator.Data;

namespace Gridulator.Modules;

/// <summary>Kind of platform control used for an editor.</summary>
internal enum EditorKind
{
    /// <summary>Single-line text box.</summary>
    Text,

    /// <summary>Multi-line text box.</summary>
    MultilineText,

    /// <summary>Text box that expects a number.</summary>
    Number,

    /// <summary>Drop-down list.</summary>
    List,

    /// <summary>Boolean toggle (no control: toggled in place).</summary>
    Toggle,

    /// <summary>Date picker (<c>date</c>): see <see cref="EditorRequest.PickerValue"/>.</summary>
    Date,

    /// <summary>Time of day (<c>time</c>).</summary>
    Time,

    /// <summary>Date and time (<c>datetime</c>).</summary>
    DateTime,

    /// <summary>Stars drawn in the cell (<c>star</c>): no control, see <see cref="EditorRequest.InCell"/>.</summary>
    Star,

    /// <summary>A bar drawn in the cell (<c>progress</c>): no control, see <see cref="EditorRequest.InCell"/>.</summary>
    Progress,

    /// <summary>Slider (<c>range</c>): <c>min</c>, <c>max</c> and <c>step</c> params.</summary>
    Range,
}

/// <summary>Describes the editor a platform should show for a cell.</summary>
internal sealed class EditorRequest
{
    internal EditorRequest(Cell cell, string editor, ParamBag parameters, object? initialValue)
    {
        Cell = cell;
        Editor = editor;
        Params = parameters;
        InitialValue = initialValue;
        InCell = InCellEditor.For(this);
    }

    /// <summary>The star or progress editor drawn in the cell, or null for editors the platform shows as a control.</summary>
    public InCellEditor? InCell { get; }

    /// <summary>True when the platform shows no control: tickCross, star and progress.</summary>
    public bool HasNoControl => Kind is EditorKind.Toggle or EditorKind.Star or EditorKind.Progress;

    /// <summary>The slider's lowest value (<c>min</c>, default 0 as a browser's range input).</summary>
    public double RangeMin => Params.ContainsKey("min") ? Params.GetDouble("min", 0) : 0;

    /// <summary>The slider's highest value (<c>max</c>, default 100).</summary>
    public double RangeMax => Params.ContainsKey("max") ? Params.GetDouble("max", 100) : 100;

    /// <summary>The slider's step (<c>step</c>, default 1).</summary>
    public double RangeStep => Params.ContainsKey("step") && Params.GetDouble("step", 1) > 0 ? Params.GetDouble("step", 1) : 1;

    /// <summary>Number of steps from <see cref="RangeMin"/> to <see cref="RangeMax"/> (for sliders that take whole numbers).</summary>
    public int RangeStepCount => RangeMax <= RangeMin ? 0 : (int)Math.Floor(((RangeMax - RangeMin) / RangeStep) + 1e-9);

    /// <summary>The step nearest to a value (0 is <see cref="RangeMin"/>).</summary>
    public int RangeStepOf(double value) => Math.Max(0, Math.Min(RangeStepCount, (int)Math.Round((value - RangeMin) / RangeStep, MidpointRounding.AwayFromZero)));

    /// <summary>The value of a step, as a browser's range input snaps it: min + step × n (rounded to hide binary noise).</summary>
    public double RangeValueOf(int step) => Math.Round(RangeMin + (step * RangeStep), 10);

    /// <summary>
    /// The slider's starting value: the cell value within min and max, or (browser range input with no valid value)
    /// the middle of the range.
    /// </summary>
    public double RangeValue
    {
        get
        {
            var v = JsValue.ToNumber(InitialValue);
            if (InitialValue is null || double.IsNaN(v)) v = RangeMin + ((RangeMax - RangeMin) / 2);
            return Math.Max(RangeMin, Math.Min(RangeMax, v));
        }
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
    public IReadOnlyList<KeyValuePair<object?, string>> ListValues() => GetListValues(Params, Cell.Column);

    /// <summary>What kind of platform editor to show.</summary>
    public EditorKind Kind => KindOf(Editor);

    /// <summary>True when a list editor also accepts typed values (<c>autocomplete</c> / <c>freetext</c>).</summary>
    public bool AllowsFreeText => Editor == "autocomplete" || Params.GetBool("freetext") || Params.GetBool("autocomplete");

    /// <summary>Text to put in a text editor initially.</summary>
    public string InitialText => TypedText ?? (InitialValue is null ? string.Empty : JsValue.ToDisplayString(InitialValue));

    /// <summary>Maps a Tabulator editor name to the kind of platform control that edits it.</summary>
    public static EditorKind KindOf(string? editor) => editor switch
    {
        "textarea" => EditorKind.MultilineText,
        "number" => EditorKind.Number,
        "range" => EditorKind.Range,
        "star" => EditorKind.Star,
        "progress" => EditorKind.Progress,
        "list" or "select" or "autocomplete" => EditorKind.List,
        "tickCross" => EditorKind.Toggle,
        "date" => EditorKind.Date,
        "time" => EditorKind.Time,
        "datetime" => EditorKind.DateTime,
        _ => EditorKind.Text,
    };

    /// <summary>The date, time or datetime editor's mode, or null for other editors.</summary>
    public DateEditorMode? DateMode => DateEditorValue.ModeOf(Editor);

    /// <summary>The initial value of a date or time picker on the local clock, or null to start empty.</summary>
    public System.DateTime? PickerValue => DateMode is { } mode ? DateEditorValue.ToPicker(InitialValue, Params, mode) : null;

    /// <summary>The earliest date a date picker accepts (<c>min</c>), or null.</summary>
    public System.DateTime? MinDate => DateMode is { } mode ? DateEditorValue.Limit(Params, "min", mode) : null;

    /// <summary>The latest date a date picker accepts (<c>max</c>), or null.</summary>
    public System.DateTime? MaxDate => DateMode is { } mode ? DateEditorValue.Limit(Params, "max", mode) : null;

    /// <summary>The value to commit for a picker's value (null: cleared), converted back like the initial value.</summary>
    public object? ValueFromPicker(System.DateTime? picked) =>
        DateMode is { } mode ? DateEditorValue.FromPicker(picked, InitialValue, Params, mode) : picked;

    /// <summary>
    /// True when the Up and Down keys change the editor's value instead of moving to the row above or below: the
    /// date, time and datetime editors with <c>verticalNavigation</c> "editor" (upstream default for them).
    /// </summary>
    public bool ArrowsChangeValue =>
        DateMode is not null && (Params.GetString("verticalNavigation") ?? "editor") == "editor";

    /// <summary>
    /// The text of a time box after Up (<paramref name="delta"/> 1) or Down (-1): the hour when the caret is before
    /// the colon, else the minute, wrapping within the day, as a browser's time input steps its parts.
    /// </summary>
    public static string StepTime(string? text, int caret, int delta)
    {
        var t = TryParseTime(text, out var parsed) ? parsed : TimeSpan.Zero;
        var colon = (text ?? string.Empty).IndexOf(':');
        var onHour = colon >= 0 && caret <= colon;
        var minutes = (int)t.TotalMinutes + (onHour ? 60 * delta : delta);
        minutes = ((minutes % 1440) + 1440) % 1440;
        return TimeSpan.FromMinutes(minutes).ToString(@"hh\:mm", System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Reads a time of day typed as "HH:mm" (or "H:mm", "HH:mm:ss"; also "HHmm"). Used by the platforms' time boxes.
    /// </summary>
    public static bool TryParseTime(string? text, out TimeSpan time)
    {
        time = default;
        var s = (text ?? string.Empty).Trim();
        if (s.Length == 0) return false;
        string[] forms = { "H:mm", "HH:mm", "H:mm:ss", "HH:mm:ss", "HHmm", "Hmm" };
        if (!System.DateTime.TryParseExact(s, forms, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var dt)) return false;
        time = dt.TimeOfDay;
        return true;
    }

    // Upstream Edit.editors (defaults/editors.js), plus the older "select" and "autocomplete" names that Gridulator
    // also accepts as list editors. "adaptable" edits as text.
    private static readonly HashSet<string> EditorNames = new(StringComparer.Ordinal)
    {
        "input", "textarea", "number", "range", "date", "time", "datetime", "list", "star", "progress", "tickCross",
        "adaptable", "select", "autocomplete",
    };

    /// <summary>
    /// True for an editor name Gridulator knows. An unknown <see cref="ColumnDefinition.Editor"/> leaves the column
    /// not editable and an unknown <see cref="ColumnDefinition.HeaderFilter"/> gives no header filter (upstream
    /// <c>lookupEditor</c> warns and returns no editor).
    /// </summary>
    public static bool IsKnownEditor(string? editor) => editor is not null && EditorNames.Contains(editor);

    /// <summary>Options for list editors and list header filters: <c>values</c> (array or map) or <c>valuesLookup</c>.</summary>
    public static IReadOnlyList<KeyValuePair<object?, string>> GetListValues(ParamBag? parameters, Column column, bool lookupByDefault = false)
    {
        if (column is null) throw new ArgumentNullException(nameof(column));
        object? values = null;
        if (parameters is null || !parameters.TryGetValue("values", out values) || values is null)
        {
            // valuesLookup: true -> distinct values of the column.
            if (parameters?.GetBool("valuesLookup") == true || (lookupByDefault && parameters?.ContainsKey("valuesLookup") != true))
            {
                return column.Table.RowManager.Rows.Select(r => column.GetFieldValue(r.Data))
                    .Where(v => v is not null && !(v is string str && str.Length == 0)).Distinct()
                    .OrderBy(v => JsValue.ToDisplayString(v), StringComparer.CurrentCultureIgnoreCase)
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
    internal EditorRequest? Current { get; private set; }

    /// <summary>Raised when editing starts; the platform shows an editor for <see cref="Current"/>.</summary>
    internal event EventHandler<EditorRequest>? EditStarted;

    /// <summary>Raised when editing ends (committed or cancelled); the platform removes its editor.</summary>
    internal event EventHandler<EditorRequest>? EditEnded;

    /// <summary>A cell editor was opened (Tabulator <c>cellEditing</c>).</summary>
    public event EventHandler<CellEventArgs>? CellEditing;

    /// <summary>An edit was cancelled (Tabulator <c>cellEditCancelled</c>).</summary>
    public event EventHandler<CellEventArgs>? CellEditCancelled;

    /// <summary>True if the cell can be edited (Tabulator <c>allowEdit</c>).</summary>
    public bool IsEditable(Cell cell)
    {
        if (cell is null) throw new ArgumentNullException(nameof(cell));
        var def = cell.Column.Definition;
        if (!EditorRequest.IsKnownEditor(def.Editor) || cell.Column.Field is null) return false;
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
        CellEditing?.Invoke(this, new CellEventArgs(Current.Cell));
        Table.Invalidate(InvalidationKind.Render);
        return true;
    }

    /// <summary>
    /// Commits a value from the editor (Tabulator editor <c>success</c>). Returns false if blocking
    /// validation failed, or if the value cannot be converted to the type of the cell's field (error
    /// <see cref="TypeError"/>, whatever <see cref="TableOptions.ValidationMode"/> is); the editor should then stay open.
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
            {
                try
                {
                    Table.SetCellValue(cell, value, CellChangeSource.Edit);
                }
                catch (ValueConversionException)
                {
                    // The text cannot be stored in the field's type (e.g. "abc" for an int property). Upstream has
                    // no typed fields; treat it like a blocking validation failure whatever ValidationMode is,
                    // because the value cannot be kept.
                    Current = req;
                    var errors = new[] { TypeError };
                    Table.Validate.SetErrors(cell, errors);
                    Table.RaiseValidationFailed(new ValidationFailedEventArgs(cell, value, errors));
                    Table.Invalidate(InvalidationKind.Render);
                    return false;
                }
            }
        }

        ClearTypeError(cell);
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
        else ClearTypeError(req.Cell);
        CellEditCancelled?.Invoke(this, new CellEventArgs(req.Cell));
        EditEnded?.Invoke(this, req);
        Table.Invalidate(InvalidationKind.Render);
    }

    /// <summary>
    /// The validation error reported when an edited value cannot be converted to the type of the cell's field.
    /// </summary>
    public const string TypeError = "type";

    private void ClearTypeError(Cell cell)
    {
        if (cell.ValidationErrors is { Count: 1 } e && e[0] == TypeError) Table.Validate.SetErrors(cell, Array.Empty<string>());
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
                return NormalizeTickCross(req.Params, value);
            default:
                return value;
        }
    }

    /// <summary>
    /// Upstream tickCross editor: the checkbox state becomes <c>trueValue</c> / <c>falseValue</c> when those params are
    /// set, otherwise a plain boolean. Values already equal to <c>trueValue</c> or <c>falseValue</c> are kept as is.
    /// </summary>
    private static object? NormalizeTickCross(ParamBag p, object? value)
    {
        var trueSet = p.ContainsKey("trueValue");
        var falseSet = p.ContainsKey("falseValue");
        if (trueSet && SameValue(value, p["trueValue"])) return p["trueValue"];
        if (falseSet && SameValue(value, p["falseValue"])) return p["falseValue"];

        // tristate: the indeterminate state is stored as indeterminateValue (default null), not mapped to false.
        if (p.GetBool("tristate") && SameValue(value, TickCrossIndeterminateValue(p))) return TickCrossIndeterminateValue(p);
        var isChecked = value is bool b ? b : JsValue.IsTruthy(value);
        if (isChecked && trueSet) return p["trueValue"];
        if (!isChecked && falseSet) return p["falseValue"];
        return isChecked;
    }

    /// <summary>
    /// Whether a tickCross cell value counts as checked (upstream: <c>value === trueValue</c> when <c>trueValue</c> is
    /// set, otherwise <c>true</c>, <c>"true"</c>, <c>"True"</c> or <c>1</c>).
    /// </summary>
    internal static bool IsTickCrossChecked(ParamBag? p, object? value)
    {
        if (p is not null && p.ContainsKey("trueValue")) return SameValue(value, p["trueValue"]);
        return value is true or "true" or "True" || (JsValue.IsNumber(value) && JsValue.ToNumber(value) == 1);
    }

    // Upstream tickCross editor: indetermValue = editorParams.indeterminateValue, or null when not given.
    private static object? TickCrossIndeterminateValue(ParamBag p) =>
        p.TryGetValue("indeterminateValue", out var v) ? v : null;

    /// <summary>
    /// Whether a tickCross editor with <c>tristate</c> starts in the indeterminate state (upstream: value is undefined,
    /// <c>indeterminateValue</c> or <c>""</c>). C# has no undefined, so null always counts.
    /// </summary>
    internal static bool IsTickCrossIndeterminate(ParamBag? p, object? value) =>
        p is not null && p.GetBool("tristate")
        && (value is null || value is "" || SameValue(value, TickCrossIndeterminateValue(p)));

    /// <summary>
    /// The value one click (or Space) on a tickCross editor commits, before <c>trueValue</c> / <c>falseValue</c> mapping.
    /// Without <c>tristate</c> the box flips. With <c>tristate</c> upstream's change handler cycles
    /// checked → unchecked → indeterminate → checked: an unchecked box that the browser checks becomes indeterminate
    /// (returns <c>indeterminateValue</c>), an indeterminate box that the browser checks returns the checked value.
    /// </summary>
    internal static object? NextTickCrossValue(ParamBag? p, object? value)
    {
        if (IsTickCrossIndeterminate(p, value)) return true;
        var isChecked = IsTickCrossChecked(p, value);
        if (p is not null && p.GetBool("tristate") && !isChecked) return TickCrossIndeterminateValue(p);
        return !isChecked;
    }

    private static bool SameValue(object? a, object? b) =>
        Equals(a, b) || (JsValue.IsNumber(a) && JsValue.IsNumber(b) && JsValue.ToNumber(a) == JsValue.ToNumber(b));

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
