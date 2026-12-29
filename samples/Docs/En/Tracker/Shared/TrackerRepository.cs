using Dapper;

namespace Gridulator.Docs.Tracker;

/// <summary>Reads and writes the database. All SQL is here.</summary>
public sealed class TrackerRepository
{
    private readonly TrackerDatabase _database;

    public TrackerRepository(TrackerDatabase database) => _database = database;

    // <read>
    public IReadOnlyList<Member> GetMembers()
    {
        using var connection = _database.Open();
        return connection.Query<Member>("SELECT id, name FROM members ORDER BY id").ToList();
    }

    public IReadOnlyList<Project> GetProjects()
    {
        using var connection = _database.Open();
        return connection.Query<Project>(
            """
            SELECT p.id, p.code, p.name,
                   COALESCE(100.0 * SUM(t.status = 'done') / COUNT(t.id), 0) AS progress
            FROM projects p
            LEFT JOIN tasks t ON t.project_id = p.id AND t.deleted_at IS NULL
            GROUP BY p.id
            ORDER BY p.id
            """).ToList();
    }

    public IReadOnlyList<TaskItem> GetTasks(int projectId)
    {
        using var connection = _database.Open();
        return connection.Query<TaskItem>(
            """
            SELECT t.id, t.project_id, t.member_id, t.title, t.status, t.start_date, t.due_date,
                   t.estimate_hours, t.sort_index,
                   (SELECT COALESCE(SUM(w.hours), 0.0) FROM work_logs w
                    WHERE w.task_id = t.id AND w.deleted_at IS NULL) AS actual_hours
            FROM tasks t
            WHERE t.project_id = @projectId AND t.deleted_at IS NULL
            ORDER BY t.sort_index, t.id
            """, new { projectId }).ToList();
    }

    public IReadOnlyList<WorkLog> GetWorkLogs(int taskId)
    {
        using var connection = _database.Open();
        return connection.Query<WorkLog>(
            """
            SELECT id, task_id, member_id, work_date, hours, notes
            FROM work_logs
            WHERE task_id = @taskId AND deleted_at IS NULL
            ORDER BY work_date, id
            """, new { taskId }).ToList();
    }
    // </read>

    // <write>
    /// <summary>Saves a task. Adds a new task, and brings back a deleted one.</summary>
    public void SaveTask(TaskItem task)
    {
        using var connection = _database.Open();
        if (task.Id == 0)
        {
            // Add it, and get the number the database gave it
            task.Id = connection.ExecuteScalar<int>(
                """
                INSERT INTO tasks (project_id, member_id, title, status, start_date, due_date, estimate_hours, sort_index)
                VALUES (@ProjectId, @MemberId, @Title, @Status, @StartDate, @DueDate, @EstimateHours, @SortIndex);
                SELECT last_insert_rowid();
                """, task);
            return;
        }

        connection.Execute(
            """
            UPDATE tasks
            SET member_id = @MemberId, title = @Title, status = @Status, start_date = @StartDate,
                due_date = @DueDate, estimate_hours = @EstimateHours, deleted_at = NULL
            WHERE id = @Id
            """, task);
    }

    /// <summary>Deletes a task. The row stays, with the time of deletion (soft delete).</summary>
    public void DeleteTask(TaskItem task)
    {
        using var connection = _database.Open();
        connection.Execute("UPDATE tasks SET deleted_at = @now WHERE id = @Id", new { task.Id, now = DateTime.UtcNow });
    }

    /// <summary>Saves the order. If one update fails, all of them are cancelled.</summary>
    public void SaveTaskOrder(IEnumerable<TaskItem> tasks)
    {
        using var connection = _database.Open();
        using var transaction = connection.BeginTransaction();
        connection.Execute("UPDATE tasks SET sort_index = @SortIndex WHERE id = @Id", tasks, transaction);
        transaction.Commit();
    }
    // </write>

    public void SaveWorkLog(WorkLog log)
    {
        using var connection = _database.Open();
        if (log.Id == 0)
        {
            log.Id = connection.ExecuteScalar<int>(
                """
                INSERT INTO work_logs (task_id, member_id, work_date, hours, notes)
                VALUES (@TaskId, @MemberId, @WorkDate, @Hours, @Notes);
                SELECT last_insert_rowid();
                """, log);
            return;
        }

        connection.Execute(
            """
            UPDATE work_logs
            SET member_id = @MemberId, work_date = @WorkDate, hours = @Hours, notes = @Notes, deleted_at = NULL
            WHERE id = @Id
            """, log);
    }

    public void DeleteWorkLog(WorkLog log)
    {
        using var connection = _database.Open();
        connection.Execute("UPDATE work_logs SET deleted_at = @now WHERE id = @Id", new { log.Id, now = DateTime.UtcNow });
    }

    // <settings>
    public string? GetSetting(string key)
    {
        using var connection = _database.Open();
        return connection.QuerySingleOrDefault<string>("SELECT value FROM settings WHERE key = @key", new { key });
    }

    public void SaveSetting(string key, string value)
    {
        using var connection = _database.Open();
        connection.Execute(
            """
            INSERT INTO settings (key, value) VALUES (@key, @value)
            ON CONFLICT(key) DO UPDATE SET value = excluded.value
            """, new { key, value });
    }
    // </settings>
}
