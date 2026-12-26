using Gridulator.Data;
using Gridulator.Modules;

namespace Gridulator.Core.Tests;

// Upstream editors date.js / time.js / datetime.js: the browser's input takes "yyyy-MM-dd", "HH:mm" or
// "yyyy-MM-ddTHH:mm". Without the format param the cell value is given as is and the edited value comes back as that
// text. With format ("iso", "x", a luxon pattern, or true) the value is converted with luxon both ways. An unchanged
// value cancels the edit. Gridulator also keeps .NET date and time types (DateTime, DateTimeOffset, TimeSpan).
public class DateEditorValueTests
{
    private static ParamBag P(params (string Key, object? Value)[] items)
    {
        var p = new ParamBag();
        foreach (var (k, v) in items) p[k] = v;
        return p;
    }

    [Fact]
    public void Date_text_round_trips_as_yyyy_MM_dd_like_upstream()
    {
        var picker = DateEditorValue.ToPicker("2026-03-04", P(), DateEditorMode.Date);
        Assert.Equal(new DateTime(2026, 3, 4), picker);
        Assert.Equal("2026-03-05", DateEditorValue.FromPicker(new DateTime(2026, 3, 5), "2026-03-04", P(), DateEditorMode.Date));
    }

    [Fact]
    public void Unchanged_value_is_returned_as_is_so_the_edit_changes_nothing()
    {
        Assert.Equal("2026-03-04", DateEditorValue.FromPicker(new DateTime(2026, 3, 4), "2026-03-04", P(), DateEditorMode.Date));
        var dt = new DateTime(2026, 3, 4, 9, 30, 15, 123);
        Assert.Equal(dt, DateEditorValue.FromPicker(new DateTime(2026, 3, 4), dt, P(), DateEditorMode.Date));
    }

    [Fact]
    public void Text_in_another_form_without_format_starts_empty_like_the_browser_input()
    {
        Assert.Null(DateEditorValue.ToPicker("04/03/2026", P(), DateEditorMode.Date));
        Assert.Null(DateEditorValue.ToPicker(null, P(), DateEditorMode.Date));
    }

    [Fact]
    public void Format_pattern_converts_both_ways()
    {
        var p = P(("format", "dd/MM/yyyy"));
        Assert.Equal(new DateTime(2026, 3, 4), DateEditorValue.ToPicker("04/03/2026", p, DateEditorMode.Date));
        Assert.Equal("05/03/2026", DateEditorValue.FromPicker(new DateTime(2026, 3, 5), "04/03/2026", p, DateEditorMode.Date));
    }

    [Fact]
    public void Format_x_is_epoch_milliseconds_on_the_local_clock()
    {
        var local = new DateTime(2026, 3, 4, 0, 0, 0, DateTimeKind.Local);
        var ms = new DateTimeOffset(local).ToUnixTimeMilliseconds();
        var p = P(("format", "x"));
        Assert.Equal(new DateTime(2026, 3, 4), DateEditorValue.ToPicker(ms, p, DateEditorMode.Date));
        var next = new DateTimeOffset(local.AddDays(1)).ToUnixTimeMilliseconds();
        Assert.Equal(next, DateEditorValue.FromPicker(new DateTime(2026, 3, 5), ms, p, DateEditorMode.Date));
    }

    [Fact]
    public void Time_and_datetime_text_use_HH_mm_and_the_T_separator()
    {
        Assert.Equal(new TimeSpan(9, 30, 0), DateEditorValue.ToPicker("09:30", P(), DateEditorMode.Time)!.Value.TimeOfDay);
        Assert.Equal("10:15", DateEditorValue.FromPicker(DateTime.Today.AddHours(10.25), "09:30", P(), DateEditorMode.Time));
        Assert.Equal(new DateTime(2026, 3, 4, 9, 30, 0), DateEditorValue.ToPicker("2026-03-04T09:30", P(), DateEditorMode.DateTime));
        Assert.Equal("2026-03-05T08:00", DateEditorValue.FromPicker(new DateTime(2026, 3, 5, 8, 0, 0), "2026-03-04T09:30", P(), DateEditorMode.DateTime));
    }

    [Fact]
    public void DateTime_values_keep_their_type_kind_and_other_part()
    {
        var dt = new DateTime(2026, 3, 4, 9, 30, 0, DateTimeKind.Utc);
        var date = DateEditorValue.FromPicker(new DateTime(2026, 3, 10), dt, P(), DateEditorMode.Date);
        Assert.Equal(new DateTime(2026, 3, 10, 9, 30, 0, DateTimeKind.Utc), date);
        Assert.Equal(DateTimeKind.Utc, ((DateTime)date!).Kind);

        var time = DateEditorValue.FromPicker(new DateTime(2000, 1, 1, 18, 0, 0), dt, P(), DateEditorMode.Time);
        Assert.Equal(new DateTime(2026, 3, 4, 18, 0, 0, DateTimeKind.Utc), time);

        var dto = new DateTimeOffset(2026, 3, 4, 9, 30, 0, TimeSpan.FromHours(9));
        Assert.Equal(new DateTimeOffset(2026, 3, 5, 9, 30, 0, TimeSpan.FromHours(9)),
            DateEditorValue.FromPicker(new DateTime(2026, 3, 5), dto, P(), DateEditorMode.Date));

        Assert.Equal(new TimeSpan(7, 45, 0), DateEditorValue.FromPicker(DateTime.Today.AddHours(7.75), new TimeSpan(9, 0, 0), P(), DateEditorMode.Time));
    }

    [Fact]
    public void Seconds_the_picker_cannot_show_are_kept_when_the_minutes_are_unchanged()
    {
        var dt = new DateTime(2026, 3, 4, 9, 30, 15);
        Assert.Equal(dt, DateEditorValue.FromPicker(new DateTime(2026, 3, 4, 9, 30, 0), dt, P(), DateEditorMode.DateTime));
        Assert.Equal(dt, DateEditorValue.FromPicker(DateTime.Today.AddHours(9.5), dt, P(), DateEditorMode.Time));
    }

    [Fact]
    public void Clearing_gives_empty_text_for_text_and_null_for_typed_values()
    {
        Assert.Equal(string.Empty, DateEditorValue.FromPicker(null, "2026-03-04", P(), DateEditorMode.Date));
        Assert.Null(DateEditorValue.FromPicker(null, new DateTime(2026, 3, 4), P(), DateEditorMode.Date));
    }

    [Fact]
    public void Min_and_max_apply_to_the_date_editor_only_like_upstream()
    {
        var p = P(("min", "2026-01-01"), ("max", "2026-12-31"));
        Assert.Equal(new DateTime(2026, 1, 1), DateEditorValue.Limit(p, "min", DateEditorMode.Date));
        Assert.Equal(new DateTime(2026, 12, 31), DateEditorValue.Limit(p, "max", DateEditorMode.Date));
        Assert.Null(DateEditorValue.Limit(p, "min", DateEditorMode.DateTime));
    }

    [Fact]
    public void Editor_kinds_and_arrow_keys()
    {
        Assert.Equal(EditorKind.Date, EditorRequest.KindOf("date"));
        Assert.Equal(EditorKind.Time, EditorRequest.KindOf("time"));
        Assert.Equal(EditorKind.DateTime, EditorRequest.KindOf("datetime"));
    }

    [Theory]
    [InlineData("09:30", 0, 1, "10:30")] // caret on the hour
    [InlineData("09:30", 4, 1, "09:31")] // caret on the minute
    [InlineData("23:59", 5, 1, "00:00")] // wraps within the day
    [InlineData("00:00", 0, -1, "23:00")]
    [InlineData("", 0, 1, "00:01")]
    public void StepTime_steps_the_part_at_the_caret(string text, int caret, int delta, string expected) =>
        Assert.Equal(expected, EditorRequest.StepTime(text, caret, delta));

    [Theory]
    [InlineData("9:05", 9, 5)]
    [InlineData("0930", 9, 30)]
    [InlineData("23:59:10", 23, 59)]
    public void TryParseTime_reads_common_forms(string text, int h, int m)
    {
        Assert.True(EditorRequest.TryParseTime(text, out var t));
        Assert.Equal(h, t.Hours);
        Assert.Equal(m, t.Minutes);
    }

    [Fact]
    public void Committing_through_the_edit_module_keeps_a_DateTime_column_typed()
    {
        var t = new GridTable(new TableOptions
        {
            Columns = new List<ColumnDefinition> { new("Due", "Due") { Editor = "date" } },
            Data = new[] { new Dictionary<string, object?> { ["Due"] = new DateTime(2026, 3, 4, 12, 0, 0) } },
        });
        var cell = t.GetRows()[0].GetCell("Due")!;
        EditorRequest? req = null;
        t.Edit.EditStarted += (_, r) => req = r;
        Assert.True(t.Edit.BeginEdit(cell));
        Assert.NotNull(req);
        Assert.Equal(new DateTime(2026, 3, 4), req!.PickerValue!.Value.Date);
        Assert.True(t.Edit.Commit(req.ValueFromPicker(new DateTime(2026, 4, 1))));
        Assert.Equal(new DateTime(2026, 4, 1, 12, 0, 0), cell.Value);
    }
}
