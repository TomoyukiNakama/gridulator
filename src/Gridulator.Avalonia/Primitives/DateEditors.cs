using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.VisualTree;
using Gridulator.Modules;

namespace Gridulator.Avalonia.Primitives;

/// <summary>The date picker and time box side by side, for the <c>datetime</c> editor.</summary>
internal sealed class DateTimeEditor : UserControl
{
    public DateTimeEditor(CalendarDatePicker date, TextBox time)
    {
        Date = date;
        Time = time;
        Focusable = true;
        IsTabStop = false;
        Background = Brushes.White;
        var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("*,3,Auto") };
        time.MinWidth = 48;
        Grid.SetColumn(time, 2);
        grid.Children.Add(date);
        grid.Children.Add(time);
        Content = grid;
        GotFocus += (_, e) =>
        {
            if (e.Source == this) DateEditors.TextBoxOf(Date)?.Focus();
        };
    }

    public CalendarDatePicker Date { get; }

    public TextBox Time { get; }
}

/// <summary>Builds and reads the <c>date</c>, <c>time</c> and <c>datetime</c> editors.</summary>
internal static class DateEditors
{
    /// <summary>Creates the editor; <paramref name="stylePicker"/> and <paramref name="styleBox"/> apply the grid's font and padding.</summary>
    public static Control Create(EditorRequest request, Func<CalendarDatePicker, CalendarDatePicker> stylePicker, Func<TextBox, TextBox> styleBox)
    {
        var value = request.PickerValue;
        switch (request.Kind)
        {
            case EditorKind.Date:
                return stylePicker(CreateDatePicker(request, value));
            case EditorKind.Time:
                return styleBox(CreateTimeBox(value));
            default:
                return new DateTimeEditor(stylePicker(CreateDatePicker(request, value)), styleBox(CreateTimeBox(value)));
        }
    }

    private static CalendarDatePicker CreateDatePicker(EditorRequest request, DateTime? value)
    {
        var picker = new CalendarDatePicker
        {
            SelectedDateFormat = CalendarDatePickerFormat.Short,

            // Opaque like the text editors: the cell's own text is drawn under the editor.
            Background = Brushes.White,
            BorderThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Stretch,
            DisplayDateStart = request.MinDate,
            DisplayDateEnd = request.MaxDate,
        };
        if (value is { } v && InRange(v, request))
        {
            picker.SelectedDate = v.Date;
            picker.DisplayDate = v.Date;
        }

        return picker;
    }

    private static bool InRange(DateTime v, EditorRequest request) =>
        (request.MinDate is not { } min || v.Date >= min) && (request.MaxDate is not { } max || v.Date <= max);

    private static TextBox CreateTimeBox(DateTime? value) => new()
    {
        Text = value is { } v ? v.ToString("HH:mm", CultureInfo.InvariantCulture) : string.Empty,
        BorderThickness = new Thickness(0),
        CornerRadius = new CornerRadius(0),
    };

    /// <summary>The text box the user types in: the time box, or the date picker's text box.</summary>
    public static TextBox? TextBoxOf(Control editor)
    {
        switch (editor)
        {
            case TextBox box:
                return box;
            case DateTimeEditor both:
                return TextBoxOf(both.Date);
            case CalendarDatePicker picker:
                picker.ApplyTemplate();
                return picker.GetVisualDescendants().OfType<TextBox>().FirstOrDefault();
            default:
                return null;
        }
    }

    /// <summary>True while a date picker's calendar is open: its keys and focus changes belong to the calendar.</summary>
    public static bool IsDropDownOpen(Control? editor) => editor switch
    {
        CalendarDatePicker picker => picker.IsDropDownOpen,
        DateTimeEditor both => both.Date.IsDropDownOpen,
        _ => false,
    };

    /// <summary>The value to commit (converted back like the cell value by Core).</summary>
    public static object? GetValue(Control editor, EditorRequest request)
    {
        switch (editor)
        {
            case CalendarDatePicker picker:
                return request.ValueFromPicker(ReadDate(picker));
            case TextBox box:
                var text = box.Text ?? string.Empty;
                if (text.Trim().Length == 0) return request.ValueFromPicker(null);
                return EditorRequest.TryParseTime(text, out var time)
                    ? request.ValueFromPicker(DateTime.Today + time)
                    : request.InitialValue;
            case DateTimeEditor both:
                if (ReadDate(both.Date) is not { } date) return request.ValueFromPicker(null);
                var t = TimeSpan.Zero;
                var timeText = both.Time.Text ?? string.Empty;
                if (timeText.Trim().Length > 0 && !EditorRequest.TryParseTime(timeText, out t)) return request.InitialValue;
                return request.ValueFromPicker(date + t);
            default:
                return request.InitialValue;
        }
    }

    // The picker parses its text only on Enter or when it loses focus; the grid commits before that, so read the text.
    private static DateTime? ReadDate(CalendarDatePicker picker)
    {
        var text = (TextBoxOf(picker)?.Text ?? picker.Text ?? string.Empty).Trim();
        if (text.Length == 0) return null;
        return DateTime.TryParse(text, CultureInfo.CurrentCulture, DateTimeStyles.AllowWhiteSpaces, out var d) ? d.Date : picker.SelectedDate;
    }

    /// <summary>
    /// Up and Down change the value (browser date and time inputs step the part at the caret): the time box steps the
    /// hour or minute, the date picker the day. Returns true when the key was used.
    /// </summary>
    public static bool StepValue(Control editor, KeyEventArgs e, int delta)
    {
        switch (editor)
        {
            case TextBox box:
                return StepTime(box);
            case DateTimeEditor both when both.Time.IsKeyboardFocusWithin:
                return StepTime(both.Time);
            case DateTimeEditor both:
                return StepDate(both.Date);
            case CalendarDatePicker picker:
                return StepDate(picker);
            default:
                return false;
        }

        bool StepTime(TextBox box)
        {
            var caret = box.CaretIndex;
            box.Text = EditorRequest.StepTime(box.Text, caret, delta);
            box.CaretIndex = Math.Min(caret, box.Text.Length);
            return true;
        }

        bool StepDate(CalendarDatePicker picker)
        {
            var next = (ReadDate(picker) ?? DateTime.Today.AddDays(-delta)).AddDays(delta);
            if (picker.DisplayDateStart is { } min && next < min) return true;
            if (picker.DisplayDateEnd is { } max && next > max) return true;
            picker.SelectedDate = next;
            picker.DisplayDate = next;
            TextBoxOf(picker)?.SelectAll();
            return true;
        }
    }
}
