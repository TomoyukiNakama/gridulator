using System.Data;
using System.IO;
using Dapper;
using Microsoft.Data.Sqlite;

namespace Gridulator.Docs.Tracker;

/// <summary>Opens the SQLite file. If the file does not exist, creates the tables and the example data.</summary>
public sealed class TrackerDatabase
{
    // <schema>
    private const string Schema = """
        CREATE TABLE projects (
            id    INTEGER PRIMARY KEY,
            code  TEXT NOT NULL UNIQUE,
            name  TEXT NOT NULL
        );

        CREATE TABLE members (
            id    INTEGER PRIMARY KEY,
            name  TEXT NOT NULL
        );

        CREATE TABLE tasks (
            id             INTEGER PRIMARY KEY,
            project_id     INTEGER NOT NULL REFERENCES projects(id),
            member_id      INTEGER REFERENCES members(id),
            title          TEXT NOT NULL,
            status         TEXT NOT NULL CHECK (status IN ('todo', 'doing', 'done')),
            start_date     TEXT,
            due_date       TEXT,
            estimate_hours REAL NOT NULL DEFAULT 0 CHECK (estimate_hours >= 0),
            sort_index     INTEGER NOT NULL DEFAULT 0,
            deleted_at     TEXT
        );

        CREATE TABLE work_logs (
            id         INTEGER PRIMARY KEY,
            task_id    INTEGER NOT NULL REFERENCES tasks(id),
            member_id  INTEGER REFERENCES members(id),
            work_date  TEXT NOT NULL,
            hours      REAL NOT NULL CHECK (hours > 0),
            notes      TEXT NOT NULL DEFAULT '',
            deleted_at TEXT
        );

        CREATE TABLE settings (
            key    TEXT PRIMARY KEY,
            value  TEXT NOT NULL
        );

        CREATE INDEX ix_tasks_project ON tasks(project_id);
        CREATE INDEX ix_work_logs_task ON work_logs(task_id);
        """;
    // </schema>

    // <open>
    private readonly string _connectionString;

    public TrackerDatabase(string path)
    {
        // Match column names like project_id to properties like ProjectId
        DefaultTypeMap.MatchNamesWithUnderscores = true;

        _connectionString = new SqliteConnectionStringBuilder { DataSource = path, ForeignKeys = true }.ToString();
        if (new FileInfo(path) is not { Exists: true, Length: > 0 }) Create();
    }

    public IDbConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();
        return connection;
    }

    private void Create()
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();
        connection.Execute(Schema, transaction: transaction);
        SampleData.Insert(connection, transaction);
        transaction.Commit();
    }
    // </open>
}
