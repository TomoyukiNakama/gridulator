using System.ComponentModel;

namespace Gridulator.Docs.Tracker;

// <models>
/// <summary>A project. One row of the grid on the left.</summary>
public sealed class Project : INotifyPropertyChanged
{
    private double _progress;

    public int Id { get; set; }

    public string Code { get; set; } = "";

    public string Name { get; set; } = "";

    /// <summary>Percentage of finished tasks (0-100). Calculated from the tasks, not stored.</summary>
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

/// <summary>A task. One row of the grid at the top right.</summary>
public sealed class TaskItem : INotifyPropertyChanged
{
    private double _actualHours;

    /// <summary>The number in the database. 0 means not saved yet.</summary>
    public int Id { get; set; }

    public int ProjectId { get; set; }

    public string Title { get; set; } = "";

    public string Status { get; set; } = TaskStatuses.ToDo;

    /// <summary>The person in charge, or null if not decided.</summary>
    public int? MemberId { get; set; }

    public DateTime? StartDate { get; set; }

    public DateTime? DueDate { get; set; }

    public double EstimateHours { get; set; }

    /// <summary>Total hours of the work logs.</summary>
    public double ActualHours
    {
        get => _actualHours;
        set
        {
            _actualHours = value;

            // This value changes outside the grid, so tell the grid
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ActualHours)));
        }
    }

    /// <summary>The position in the grid.</summary>
    public int SortIndex { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged;
}

/// <summary>A work log. One row of the grid at the bottom right.</summary>
public sealed class WorkLog
{
    public int Id { get; set; }

    public int TaskId { get; set; }

    public int? MemberId { get; set; }

    public DateTime WorkDate { get; set; }

    public double Hours { get; set; }

    public string Notes { get; set; } = "";
}

/// <summary>A member of the team.</summary>
public sealed class Member
{
    public int Id { get; set; }

    public string Name { get; set; } = "";
}
// </models>

/// <summary>Task states. The database stores the short name; the screen shows the text in Labels.</summary>
public static class TaskStatuses
{
    public const string ToDo = "todo";
    public const string Doing = "doing";
    public const string Done = "done";

    public static IReadOnlyDictionary<string, string> Labels { get; } = new Dictionary<string, string>
    {
        [ToDo] = "To do",
        [Doing] = "In progress",
        [Done] = "Done",
    };
}
