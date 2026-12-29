using System.Globalization;
using Gridulator.Data;
using Gridulator.Rendering;

namespace Gridulator.Docs.Tracker;

/// <summary>3 つの表の設定。UI によらず同じものを使う。</summary>
public static class TrackerGrids
{
    private static readonly GridColor Red = GridColor.Parse("#c62828");

    // <projects>
    public static TableOptions Projects() => new()
    {
        Layout = LayoutMode.FitColumns,

        // 行は 1 つだけ選べる。クリックした行だけが選ばれる
        SelectableRows = true,
        SelectableRowsMax = 1,
        SelectableRowsRangeMode = "click",
        Columns =
        {
            new ColumnDefinition("記号", "Code") { Width = 60 },
            new ColumnDefinition("プロジェクト", "Name"),
            new ColumnDefinition("進み具合", "Progress") { Width = 90, Formatter = "progress" },
        },
    };
    // </projects>

    // <tasks>
    public static TableOptions Tasks(IReadOnlyList<Member> members)
    {
        // 担当者の番号と名前の対応。表示と、編集の一覧の両方で使う
        var names = members.ToDictionary(m => m.Id.ToString(CultureInfo.InvariantCulture), m => (object?)m.Name);
        var statuses = TaskStatuses.Labels.ToDictionary(x => x.Key, x => (object?)x.Value);

        return new TableOptions
        {
            Layout = LayoutMode.FitColumns,
            Placeholder = "タスクはありません",

            // クリックで行を選び、ダブルクリックか F2 で編集する
            SelectableRows = true,
            SelectableRowsRangeMode = "click",
            EditTriggerEvent = EditTrigger.DoubleClick,

            // 元に戻す・やり直しと、ドラッグでの並べ替え
            History = true,
            MovableRows = true,

            // 左端に、行をつかむ列（つまみ）を置く
            RowHeader = new ColumnDefinition { RowHandle = true, Formatter = "handle", Width = 30, HeaderSort = false, Resizable = false },

            // 状態でまとめたときの見出し
            GroupHeader = new List<GroupHeaderFunc>
            {
                (value, count, _, _) => $"{TaskStatuses.Labels[(string)value!]} ({count})",
            },

            // 右クリックで、選んだ行の状態をまとめて変える
            RowContextMenu = TaskStatuses.Labels
                .Select(x => new GridMenuItem($"「{x.Value}」にする", c => SetStatus(c.Row!, x.Key)))
                .ToList(),
            Columns =
            {
                new ColumnDefinition("タスク", "Title")
                {
                    MinWidth = 160,
                    HeaderFilter = "input",
                    HeaderFilterPlaceholder = "絞り込み",
                    Editor = "input",
                    Validators = new List<string> { "required", "maxLength:100" },
                    BottomCalc = "count",
                },
                new ColumnDefinition("状態", "Status")
                {
                    Width = 90,
                    Formatter = "lookup",
                    FormatterParams = ToParams(statuses),
                    Editor = "list",
                    EditorParams = new ParamBag().With("values", statuses),
                },
                new ColumnDefinition("担当", "MemberId")
                {
                    Width = 90,
                    Formatter = "lookup",
                    FormatterParams = ToParams(names),
                    Editor = "list",
                    EditorParams = new ParamBag().With("values", names),
                },
                DateColumn("開始", "StartDate"),
                DueDateColumn(),
                new ColumnDefinition("見積", "EstimateHours")
                {
                    Width = 80,
                    HozAlign = HorizontalAlign.Right,
                    Editor = "number",
                    Validators = new List<string> { "required", "numeric", "min:0" },
                    BottomCalc = "sum",
                },
                new ColumnDefinition("実績", "ActualHours")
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
        // 選ばれていない行を右クリックしたときは、その行だけを変える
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
            Placeholder = "作業記録はありません",
            SelectableRows = true,
            SelectableRowsRangeMode = "click",
            EditTriggerEvent = EditTrigger.DoubleClick,
            History = true,
            Columns =
            {
                DateColumn("日付", "WorkDate", "required"),
                new ColumnDefinition("担当", "MemberId")
                {
                    Width = 90,
                    Formatter = "lookup",
                    FormatterParams = ToParams(names),
                    Editor = "list",
                    EditorParams = new ParamBag().With("values", names),
                },
                new ColumnDefinition("時間", "Hours")
                {
                    Width = 80,
                    HozAlign = HorizontalAlign.Right,
                    Editor = "number",
                    Validators = new List<string> { "required", "numeric", "min:0.25", "max:24" },
                    BottomCalc = "sum",
                },
                new ColumnDefinition("メモ", "Notes") { Editor = "input" },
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
        var column = DateColumn("期限", "DueDate");

        // 期限が開始より前になる値は、受け付けない
        column.ValidatorFunctions = new List<ValidatorFunc>
        {
            (cell, value, _) => value is not DateTime due || ((TaskItem)cell.Row.Data).StartDate is not { } start || due >= start,
        };

        // 期限を過ぎて、まだ終わっていないタスクは赤くする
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

    // 実績が見積を超えたら赤くする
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
