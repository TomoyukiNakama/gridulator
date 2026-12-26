using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using Gridulator.Modules;

namespace Gridulator.Wpf.Primitives;

/// <summary>The date and time box side by side, for the <c>datetime</c> editor (WPF has no date-and-time picker).</summary>
internal sealed class DateTimeEditor : UserControl
{
    public DateTimeEditor(DatePicker date, TextBox time)
    {
        Date = date;
        Time = time;
        Focusable = true;
        IsTabStop = false;
        Background = SystemColors.WindowBrush;
        var grid = new Grid();
        grid.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = new GridLength(3, GridUnitType.Pixel) });
        grid.ColumnDefinitions.Add(new System.Windows.Controls.ColumnDefinition { Width = GridLength.Auto, MinWidth = 44 });
        Grid.SetColumn(time, 2);
        grid.Children.Add(date);
        grid.Children.Add(time);
        Content = grid;
        GotFocus += (_, e) =>
        {
            if (e.OriginalSource == this) Date.Focus();
        };
    }

    public DatePicker Date { get; }

    public TextBox Time { get; }
}

/// <summary>Builds and reads the <c>date</c>, <c>time</c> and <c>datetime</c> editors.</summary>
internal static class DateEditors
{
    public static Control Create(EditorRequest request)
    {
        var value = request.PickerValue;
        switch (request.Kind)
        {
            case EditorKind.Date:
                return CreateDatePicker(request, value);
            case EditorKind.Time:
                return CreateTimeBox(value);
            default:
                return new DateTimeEditor(CreateDatePicker(request, value), CreateTimeBox(value));
        }
    }

    private static DatePicker CreateDatePicker(EditorRequest request, DateTime? value)
    {
        var picker = new DatePicker
        {
            // WPF formats with the element's Language, en-US unless set: use the user's culture instead.
            Language = XmlLanguage.GetLanguage(CultureInfo.CurrentCulture.IetfLanguageTag),
            SelectedDateFormat = DatePickerFormat.Short,
            // Opaque like the text editors: the cell's own text is drawn under the editor.
            Background = SystemColors.WindowBrush,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(0),
            VerticalContentAlignment = VerticalAlignment.Center,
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
        Padding = new Thickness(1, 0, 1, 0),
        VerticalContentAlignment = VerticalAlignment.Center,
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
            case DatePicker picker:
                picker.ApplyTemplate();
                return picker.Template?.FindName("PART_TextBox", picker) as TextBox;
            default:
                return null;
        }
    }

    /// <summary>True while a date picker's calendar is open: its keys and focus changes belong to the calendar.</summary>
    public static bool IsDropDownOpen(Control? editor) => editor switch
    {
        DatePicker picker => picker.IsDropDownOpen,
        DateTimeEditor both => both.Date.IsDropDownOpen,
        _ => false,
    };

    /// <summary>The value to commit (converted back like the cell value by Core).</summary>
    public static object? GetValue(Control editor, EditorRequest request)
    {
        switch (editor)
        {
            case DatePicker picker:
                return request.ValueFromPicker(ReadDate(picker));
            case TextBox box:
                if (box.Text.Trim().Length == 0) return request.ValueFromPicker(null);
                return EditorRequest.TryParseTime(box.Text, out var time)
                    ? request.ValueFromPicker(DateTime.Today + time)
                    : request.InitialValue;
            case DateTimeEditor both:
                if (ReadDate(both.Date) is not { } date) return request.ValueFromPicker(null);
                var t = TimeSpan.Zero;
                if (both.Time.Text.Trim().Length > 0 && !EditorRequest.TryParseTime(both.Time.Text, out t)) return request.InitialValue;
                return request.ValueFromPicker(date + t);
            default:
                return request.InitialValue;
        }
    }

    // The picker parses its text only on Enter or when it loses focus; the grid commits before that, so read the text.
    private static DateTime? ReadDate(DatePicker picker)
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
        var target = e.OriginalSource as DependencyObject;
        switch (editor)
        {
            case TextBox box:
                return StepTime(box);
            case DateTimeEditor both when IsWithin(target, both.Time):
                return StepTime(both.Time);
            case DateTimeEditor both:
                return StepDate(both.Date);
            case DatePicker picker:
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

        bool StepDate(DatePicker picker)
        {
            var next = (ReadDate(picker) ?? DateTime.Today.AddDays(-delta)).AddDays(delta);
            if (picker.DisplayDateStart is { } min && next < min) return true;
            if (picker.DisplayDateEnd is { } max && next > max) return true;
            picker.SelectedDate = next;
            picker.DisplayDate = next;
            if (TextBoxOf(picker) is { } box) box.SelectAll();
            return true;
        }
    }

    private static bool IsWithin(DependencyObject? element, DependencyObject ancestor)
    {
        for (var e = element; e is not null; e = System.Windows.Media.VisualTreeHelper.GetParent(e))
        {
            if (e == ancestor) return true;
        }

        return false;
    }
}
