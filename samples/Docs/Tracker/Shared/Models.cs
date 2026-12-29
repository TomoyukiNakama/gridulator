using System.ComponentModel;

namespace Gridulator.Docs.Tracker;

// <models>
/// <summary>プロジェクト。左の表の 1 行。</summary>
public sealed class Project : INotifyPropertyChanged
{
    private double _progress;

    public int Id { get; set; }

    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    /// <summary>完了したタスクの割合（0～100）。データベースの列ではなく、タスクから計算する。</summary>
    public double Progress
    {
        get => _progress;
        set
        {
            _progress = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Progress)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>タスク。右上の表の 1 行。</summary>
public sealed class TaskItem : INotifyPropertyChanged
{
    private double _actualHours;

    /// <summary>データベースの番号。0 は、まだ保存していないタスク。</summary>
    public int Id { get; set; }

    public int ProjectId { get; set; }

    public string Title { get; set; } = "";

    public string Status { get; set; } = TaskStatuses.ToDo;

    /// <summary>担当者。決まっていなければ null。</summary>
    public int? MemberId { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? DueDate { get; set; }

    public double EstimateHours { get; set; }

    /// <summary>作業記録の時間の合計。</summary>
    public double ActualHours
    {
        get => _actualHours;
        set
        {
            _actualHours = value;

            // 表の外で値を変えるので、表に知らせる
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActualHours)));
        }
    }

    /// <summary>表の中での並び順。</summary>
    public int SortIndex { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>作業記録。右下の表の 1 行。</summary>
public sealed class WorkLog
{
    public int Id { get; set; }

    public int TaskId { get; set; }

    public int? MemberId { get; set; }

    public DateTime WorkDate { get; set; }

    public double Hours { get; set; }

    public string Notes { get; set; } = "";
}

/// <summary>担当者。</summary>
public sealed class Member
{
    public int Id { get; set; }

    public string Name { get; set; } = "";
}
// </models>

/// <summary>タスクの状態。データベースには英語の短い名前で入れ、画面では Labels の文字を見せる。</summary>
public static class TaskStatuses
{
    public const string ToDo = "todo";
    public const string Doing = "doing";
    public const string Done = "done";

    public static IReadOnlyDictionary<string, string> Labels { get; } = new Dictionary<string, string>
    {
        [ToDo] = "未着手",
        [Doing] = "作業中",
        [Done] = "完了",
    };
}
