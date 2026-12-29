using Microsoft.Data.Sqlite;

namespace Gridulator.Docs.Tracker;

/// <summary>3 つの表とデータベースをつなぐ。ボタンの処理もここにあり、画面はそれを呼ぶだけ。</summary>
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

    /// <param name="repository">データベースの読み書き。</param>
    /// <param name="projects">プロジェクトの表。</param>
    /// <param name="tasks">タスクの表。</param>
    /// <param name="workLogs">作業記録の表。</param>
    /// <param name="post">今の処理が終わった後に、UI スレッドで動かす方法。</param>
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

        // 前回の列の幅と順を戻す
        if (_repository.GetSetting(LayoutKey) is { } layout) _tasks.Persistence.Restore(layout, PersistenceParts.Columns);

        _projects.SetData(_repository.GetProjects());
        if (_projects.GetRows() is { Count: > 0 } rows) rows[0].Select();
    }

    /// <summary>保存の結果などを知らせる。画面の下に出す。</summary>
    public event Action<string>? StatusChanged;

    // <selection>
    private void ConnectSelection()
    {
        // プロジェクトを選んだら、そのタスクを出す
        _projects.RowSelectionChanged += (_, e) =>
        {
            if (e.Selected.Count > 0) ShowTasks((Project)e.Selected[0].Data);
        };

        // タスクを選んだら、その作業記録を出す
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
        // 値が変わった。編集のほか、元に戻す・やり直しでも起きる
        _tasks.CellValueChanged += (_, e) =>
        {
            Save((TaskItem)e.Cell.Row.Data);
            if (e.Cell.Field == "Status") _post(RefreshView);
        };

        // 行が増えた。追加のほか、消した行を元に戻したときにも起きる
        _tasks.RowAdded += (_, e) =>
        {
            Save((TaskItem)e.Row.Data);
            SaveOrder();
        };

        // 行が消えた。削除のほか、追加した行を元に戻したときにも起きる
        _tasks.RowDeleted += (_, e) =>
        {
            var task = (TaskItem)e.Row.Data;
            Try(() => _repository.DeleteTask(task), $"「{task.Title}」を削除しました");
            if (task == _task) ShowWorkLogs(null);
        };

        // 行を動かした。元に戻す・やり直しでは RowMoved が起きないので、履歴の変化でも確かめる
        _tasks.RowMoved += (_, e) =>
        {
            // 別のグループに動かすと、状態も変わっている
            Save((TaskItem)e.Row.Data);
            SaveOrder();
        };
        _tasks.History.Changed += (_, _) => SaveOrder();
    }

    private void Save(TaskItem task) => Try(() => _repository.SaveTask(task), $"「{task.Title}」を保存しました");
    // </save>

    // <order>
    private void SaveOrder()
    {
        // RowRange.All は、並べ替えや絞り込みに関係なく、元の並びのすべての行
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
            // 表の値はもう変わっているので、データベースの内容で読み直す。
            // 表のイベントの途中で中身を入れ替えないように、今の処理が終わってから行う
            _post(Reload);
            StatusChanged?.Invoke($"保存できませんでした: {ex.Message}");
        }
    }

    /// <summary>今のプロジェクトを、データベースから読み直す。</summary>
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
            Try(() => _repository.DeleteWorkLog(log), "作業記録を削除しました");
            UpdateActualHours();
        };
    }

    private void SaveWorkLog(WorkLog log)
    {
        Try(() => _repository.SaveWorkLog(log), "作業記録を保存しました");
        UpdateActualHours();
    }

    // 作業記録の合計を、タスクの表の「実績」に入れる。TaskItem が変更を知らせるので、表も描き直される
    private void UpdateActualHours()
    {
        if (_task is not null) _task.ActualHours = _workLogs.GetData().Cast<WorkLog>().Sum(x => x.Hours);
    }
    // </workLogs>

    // <actions>
    /// <summary>タスクを足す。選んだ行があれば、その下に入れる。</summary>
    public Row? AddTask()
    {
        if (_project is null) return null;
        var selected = _tasks.Selection.SelectedRows;
        var task = new TaskItem { ProjectId = _project.Id, Title = "新しいタスク", StartDate = DateTime.Today };
        return _tasks.AddRow(task, top: false, relativeTo: selected.Count > 0 ? selected[selected.Count - 1] : null);
    }

    public void DeleteTasks()
    {
        // 消すと選択も変わるので、先に ToList で写しておく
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
    /// <summary>状態ごとにまとめる。false ならやめる。</summary>
    public void GroupByStatus(bool on)
    {
        if (on) _tasks.Groups.SetGroupBy("Status");
        else _tasks.Groups.SetGroupBy();
    }

    /// <summary>完了したタスクを隠す。false なら出す。</summary>
    public void HideDone(bool on)
    {
        if (on) _tasks.Filter.SetFilter("Status", "!=", TaskStatuses.Done);
        else _tasks.Filter.ClearFilter();
    }

    // 値が変わっても、グループ分けと絞り込みはやり直されない。状態が変わったら、ここでやり直す
    private void RefreshView()
    {
        if (_tasks.Groups.IsEnabled) _tasks.Groups.SetGroupBy("Status");
        _tasks.Filter.Refresh();
    }
    // </group>

    // <layout>
    /// <summary>列の幅と順を保存する。画面を閉じるときに呼ぶ。</summary>
    public void SaveLayout() => _repository.SaveSetting(LayoutKey, _tasks.Persistence.Save(PersistenceParts.Columns));
    // </layout>
}
