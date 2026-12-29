using Microsoft.Data.Sqlite;

namespace Gridulator.Docs.Tracker;

/// <summary>Connects the three grids to the database. The button actions are here too; the window only calls them.</summary>
public sealed class TrackerScreen
{
    private const string LayoutKey = "tasks.columns";

    private readonly TrackerRepository _repository;
    private readonly GridTable _projects;
    private readonly GridTable _tasks;
    private readonly GridTable _workLogs;
    private readonly Action<Action> _post;
    private Project? _project;
    private TaskItem? _task;

    /// <param name="repository">Reads and writes the database.</param>
    /// <param name="projects">The project grid.</param>
    /// <param name="tasks">The task grid.</param>
    /// <param name="workLogs">The work log grid.</param>
    /// <param name="post">How to run something on the UI thread after the current work has finished.</param>
    public TrackerScreen(TrackerRepository repository, GridTable projects, GridTable tasks, GridTable workLogs, Action<Action> post)
    {
        _repository = repository;
        _projects = projects;
        _tasks = tasks;
        _workLogs = workLogs;
        _post = post;

        ConnectSelection();
        ConnectTasks();
        ConnectWorkLogs();

        // Restore the column widths and order from last time
        if (_repository.GetSetting(LayoutKey) is { } layout) _tasks.Persistence.Restore(layout, PersistenceParts.Columns);

        _projects.SetData(_repository.GetProjects());
        if (_projects.GetRows() is { Count: > 0 } rows) rows[0].Select();
    }

    /// <summary>Reports what was saved. Shown at the bottom of the window.</summary>
    public event Action<string>? StatusChanged;

    // <selection>
    private void ConnectSelection()
    {
        // When a project is selected, show its tasks
        _projects.RowSelectionChanged += (_, e) =>
        {
            if (e.Selected.Count > 0) ShowTasks((Project)e.Selected[0].Data);
        };

        // When a task is selected, show its work logs
        _tasks.RowSelectionChanged += (_, e) =>
        {
            if (e.Selected.Count > 0) ShowWorkLogs((TaskItem)e.Selected[e.Selected.Count - 1].Data);
        };
    }

    private void ShowTasks(Project project)
    {
        if (project == _project) return;
        _project = project;
        _tasks.SetData(_repository.GetTasks(project.Id));
        ShowWorkLogs(null);
    }

    private void ShowWorkLogs(TaskItem? task)
    {
        if (task == _task) return;
        _task = task;
        _workLogs.SetData(task is null ? null : _repository.GetWorkLogs(task.Id));
    }
    // </selection>

    // <save>
    private void ConnectTasks()
    {
        // A value changed: by editing, and also by undo and redo
        _tasks.CellValueChanged += (_, e) =>
        {
            Save((TaskItem)e.Cell.Row.Data);
            if (e.Cell.Field == "Status") _post(RefreshView);
        };

        // A row was added: a new one, or a deleted one brought back by undo
        _tasks.RowAdded += (_, e) =>
        {
            Save((TaskItem)e.Row.Data);
            SaveOrder();
        };

        // A row was deleted: by the user, or by undoing an addition
        _tasks.RowDeleted += (_, e) =>
        {
            var task = (TaskItem)e.Row.Data;
            Try(() => _repository.DeleteTask(task), $"Deleted \"{task.Title}\"");
            if (task == _task) ShowWorkLogs(null);
        };

        // A row was moved. Undo and redo do not raise RowMoved, so also check when the history changes
        _tasks.RowMoved += (_, e) =>
        {
            // Moving a row to another group also changes its status
            Save((TaskItem)e.Row.Data);
            SaveOrder();
        };
        _tasks.History.Changed += (_, _) => SaveOrder();
    }

    private void Save(TaskItem task) => Try(() => _repository.SaveTask(task), $"Saved \"{task.Title}\"");
    // </save>

    // <order>
    private void SaveOrder()
    {
        // RowRange.All is every row in its own order, whatever the sorting and filtering
        var changed = new List<TaskItem>();
        var index = 0;
        foreach (var row in _tasks.GetRows(RowRange.All))
        {
            index++;
            var task = (TaskItem)row.Data;
            if (task.Id == 0 || task.SortIndex == index) continue;
            task.SortIndex = index;
            changed.Add(task);
        }

        if (changed.Count > 0) Try(() => _repository.SaveTaskOrder(changed), null);
    }
    // </order>

    // <try>
    private void Try(Action save, string? message)
    {
        try
        {
            save();
            UpdateProgress();
            if (message is not null) StatusChanged?.Invoke(message);
        }
        catch (SqliteException ex)
        {
            // The grid already has the new value, so load the data from the database again.
            // Do it after the current event has finished, not in the middle of it
            _post(Reload);
            StatusChanged?.Invoke($"Could not save: {ex.Message}");
        }
    }

    /// <summary>Loads the current project from the database again.</summary>
    public void Reload()
    {
        if (_project is not { } project) return;
        _project = null;
        ShowTasks(project);
    }
    // </try>

    private void UpdateProgress()
    {
        var tasks = _tasks.GetData().Cast<TaskItem>().ToList();
        _project!.Progress = tasks.Count == 0 ? 0 : 100.0 * tasks.Count(t => t.Status == TaskStatuses.Done) / tasks.Count;
    }

    // <workLogs>
    private void ConnectWorkLogs()
    {
        _workLogs.CellValueChanged += (_, e) => SaveWorkLog((WorkLog)e.Cell.Row.Data);
        _workLogs.RowAdded += (_, e) => SaveWorkLog((WorkLog)e.Row.Data);
        _workLogs.RowDeleted += (_, e) =>
        {
            var log = (WorkLog)e.Row.Data;
            Try(() => _repository.DeleteWorkLog(log), "Deleted the work log");
            UpdateActualHours();
        };
    }

    private void SaveWorkLog(WorkLog log)
    {
        Try(() => _repository.SaveWorkLog(log), "Saved the work log");
        UpdateActualHours();
    }

    // Put the total of the work logs in "Actual" of the task grid. TaskItem reports the change, so the grid is redrawn
    private void UpdateActualHours()
    {
        if (_task is not null) _task.ActualHours = _workLogs.GetData().Cast<WorkLog>().Sum(x => x.Hours);
    }
    // </workLogs>

    // <actions>
    /// <summary>Adds a task, below the selected row if there is one.</summary>
    public Row? AddTask()
    {
        if (_project is null) return null;
        var selected = _tasks.Selection.SelectedRows;
        var task = new TaskItem { ProjectId = _project.Id, Title = "New task", StartDate = DateTime.Today };
        return _tasks.AddRow(task, top: false, relativeTo: selected.Count > 0 ? selected[selected.Count - 1] : null);
    }

    public void DeleteTasks()
    {
        // Deleting changes the selection, so copy it with ToList first
        foreach (var row in _tasks.Selection.SelectedRows.ToList()) row.Delete();
    }

    public Row? AddWorkLog() => _task is null
        ? null
        : _workLogs.AddRow(new WorkLog { TaskId = _task.Id, MemberId = _task.MemberId, WorkDate = DateTime.Today, Hours = 1 });

    public void DeleteWorkLogs()
    {
        foreach (var row in _workLogs.Selection.SelectedRows.ToList()) row.Delete();
    }
    // </actions>

    // <group>
    /// <summary>Groups the tasks by status. False stops grouping.</summary>
    public void GroupByStatus(bool on)
    {
        if (on) _tasks.Groups.SetGroupBy("Status");
        else _tasks.Groups.SetGroupBy();
    }

    /// <summary>Hides finished tasks. False shows them.</summary>
    public void HideDone(bool on)
    {
        if (on) _tasks.Filter.SetFilter("Status", "!=", TaskStatuses.Done);
        else _tasks.Filter.ClearFilter();
    }

    // A changed value does not run grouping and filtering again. Do it here when a status changes
    private void RefreshView()
    {
        if (_tasks.Groups.IsEnabled) _tasks.Groups.SetGroupBy("Status");
        _tasks.Filter.Refresh();
    }
    // </group>

    // <layout>
    /// <summary>Saves the column widths and order. Called when the window closes.</summary>
    public void SaveLayout() => _repository.SaveSetting(LayoutKey, _tasks.Persistence.Save(PersistenceParts.Columns));
    // </layout>
}
