using System.Globalization;
using Gridulator.Data;
using Gridulator.Rendering;

namespace Gridulator.Docs.Tracker;

/// <summary>Settings of the three grids. The same for every UI.</summary>
public static class TrackerGrids
{
    private static readonly GridColor Red = GridColor.Parse("#c62828");

    // <projects>
    public static TableOptions Projects() => new()
    {
        Layout = LayoutMode.FitColumns,

        // Only one row can be selected: the row that was clicked
        SelectableRows = true,
        SelectableRowsMax = 1,
        SelectableRowsRangeMode = "click",
        Columns =
        {
            new ColumnDefinition("Code", "Code") { Width = 70 },
            new ColumnDefinition("Project", "Name"),
            new ColumnDefinition("Progress", "Progress") { Width = 90, Formatter = "progress" },
        },
    };
    // </projects>

    // <tasks>
    public static TableOptions Tasks(IReadOnlyList<Member> members)
    {
        // Member numbers and names. Used to show the name, and for the list when editing
        var names = members.ToDictionary(m => m.Id.ToString(CultureInfo.InvariantCulture), m => (object?)m.Name);
        var statuses = TaskStatuses.Labels.ToDictionary(x => x.Key, x => (object?)x.Value);

        return new TableOptions
        {
            Layout = LayoutMode.FitColumns,
            Placeholder = "No tasks",

            // Click selects a row; double-click or F2 edits
            SelectableRows = true,
            SelectableRowsRangeMode = "click",
            EditTriggerEvent = EditTrigger.DoubleClick,

            // Undo and redo, and reordering by dragging
            History = true,
            MovableRows = true,

            // A column at the left edge to grab the rows by (the handle)
            RowHeader = new ColumnDefinition { RowHandle = true, Formatter = "handle", Width = 30, HeaderSort = false, Resizable = false },

            // Header text when grouped by status
            GroupHeader = new List<GroupHeaderFunc>
            {
                (value, count, _, _) => $"{TaskStatuses.Labels[(string)value!]} ({count})",
            },

            // Right-click to change the status of all selected rows
            RowContextMenu = TaskStatuses.Labels
                .Select(x => new GridMenuItem($"Set to \"{x.Value}\"", c => SetStatus(c.Row!, x.Key)))
                .ToList(),
            Columns =
            {
                new ColumnDefinition("Task", "Title")
                {
                    MinWidth = 160,
                    HeaderFilter = "input",
                    HeaderFilterPlaceholder = "Filter",
                    Editor = "input",
                    Validators = new List<string> { "required", "maxLength:100" },
                    BottomCalc = "count",
                },
                new ColumnDefinition("Status", "Status")
                {
                    Width = 110,
                    Formatter = "lookup",
                    FormatterParams = ToParams(statuses),
                    Editor = "list",
                    EditorParams = new ParamBag().With("values", statuses),
                },
                new ColumnDefinition("Member", "MemberId")
                {
                    Width = 90,
                    Formatter = "lookup",
                    FormatterParams = ToParams(names),
                    Editor = "list",
                    EditorParams = new ParamBag().With("values", names),
                },
                DateColumn("Start", "StartDate"),
                DueDateColumn(),
                new ColumnDefinition("Estimate", "EstimateHours")
                {
                    Width = 90,
                    HozAlign = HorizontalAlign.Right,
                    Editor = "number",
                    Validators = new List<string> { "required", "numeric", "min:0" },
                    BottomCalc = "sum",
                },
                new ColumnDefinition("Actual", "ActualHours")
                {
                    Width = 80,
                    HozAlign = HorizontalAlign.Right,
                    FormatterFunction = FormatActualHours,
                    BottomCalc = "sum",
                },
            },
        };
    }
    // </tasks>

    // <menu>
    private static void SetStatus(Row clicked, string status)
    {
        // If the clicked row is not selected, change only that row
        var rows = clicked.IsSelected ? clicked.Table.Selection.SelectedRows.ToList() : new List<Row> { clicked };
        foreach (var row in rows) row.GetCell("Status")!.SetValue(status);
    }
    // </menu>

    // <workLogs>
    public static TableOptions WorkLogs(IReadOnlyList<Member> members)
    {
        var names = members.ToDictionary(m => m.Id.ToString(CultureInfo.InvariantCulture), m => (object?)m.Name);
        return new TableOptions
        {
            Layout = LayoutMode.FitColumns,
            Placeholder = "No work logs",
            SelectableRows = true,
            SelectableRowsRangeMode = "click",
            EditTriggerEvent = EditTrigger.DoubleClick,
            History = true,
            Columns =
            {
                DateColumn("Date", "WorkDate", "required"),
                new ColumnDefinition("Member", "MemberId")
                {
                    Width = 90,
                    Formatter = "lookup",
                    FormatterParams = ToParams(names),
                    Editor = "list",
                    EditorParams = new ParamBag().With("values", names),
                },
                new ColumnDefinition("Hours", "Hours")
                {
                    Width = 80,
                    HozAlign = HorizontalAlign.Right,
                    Editor = "number",
                    Validators = new List<string> { "required", "numeric", "min:0.25", "max:24" },
                    BottomCalc = "sum",
                },
                new ColumnDefinition("Notes", "Notes") { Editor = "input" },
            },
        };
    }
    // </workLogs>

    private static ColumnDefinition DateColumn(string title, string field, params string[] validators) => new(title, field)
    {
        Width = 105,
        Formatter = "datetime",
        FormatterParams = new ParamBag().With("outputFormat", "yyyy/MM/dd"),
        Editor = "date",
        Validators = validators,
    };

    // <due>
    private static ColumnDefinition DueDateColumn()
    {
        var column = DateColumn("Due", "DueDate");

        // Do not accept a due date before the start date
        column.ValidatorFunctions = new List<ValidatorFunc>
        {
            (cell, value, _) => value is not DateTime due || ((TaskItem)cell.Row.Data).StartDate is not { } start || due >= start,
        };

        // Show overdue tasks that are not finished in red
        column.FormatterFunction = (cell, _) =>
        {
            if (cell.Value is not DateTime due) return CellContent.Empty;
            var task = (TaskItem)cell.Row.Data;
            var text = new TextContent(due.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture));
            if (due < DateTime.Today && task.Status != TaskStatuses.Done)
            {
                text.Foreground = Red;
                text.Bold = true;
            }

            return text;
        };
        return column;
    }
    // </due>

    // Show the actual hours in red when they are over the estimate
    private static CellContent FormatActualHours(Cell cell, ParamBag parameters)
    {
        var task = (TaskItem)cell.Row.Data;
        var text = new TextContent(task.ActualHours.ToString("0.##", CultureInfo.CurrentCulture));
        if (task.ActualHours > task.EstimateHours) text.Foreground = Red;
        return text;
    }

    private static ParamBag ToParams(IEnumerable<KeyValuePair<string, object?>> values)
    {
        var bag = new ParamBag();
        foreach (var x in values) bag.With(x.Key, x.Value);
        return bag;
    }
}
