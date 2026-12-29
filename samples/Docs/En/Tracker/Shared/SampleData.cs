using System.Data;
using Dapper;

namespace Gridulator.Docs.Tracker;

/// <summary>The example data. Dates are relative to the day the file is created.</summary>
internal static class SampleData
{
    public static void Insert(IDbConnection connection, IDbTransaction transaction)
    {
        connection.Execute("INSERT INTO members (id, name) VALUES (@Id, @Name)", new[]
        {
            new Member { Id = 1, Name = "Alice" },
            new Member { Id = 2, Name = "Ben" },
            new Member { Id = 3, Name = "Chloe" },
        }, transaction);

        connection.Execute("INSERT INTO projects (id, code, name) VALUES (@Id, @Code, @Name)", new[]
        {
            new Project { Id = 1, Code = "WEB", Name = "Website renewal" },
            new Project { Id = 2, Code = "STK", Name = "Stock control app" },
            new Project { Id = 3, Code = "MOV", Name = "Office move" },
        }, transaction);

        var task = 0;
        AddTask(1, 1, "Review the current pages", "done", -20, -14, 8, (1, -18, 5), (1, -16, 3.5));
        AddTask(1, 3, "Design the screens", "done", -14, -7, 16, (3, -12, 7), (3, -10, 6.5));
        AddTask(1, 2, "Build the top page", "doing", -7, -1, 12, (2, -5, 6), (2, -3, 7.5));
        AddTask(1, 1, "Build the contact form", "doing", -3, 4, 10, (1, -1, 2.5));
        AddTask(1, null, "Check the pages on phones", "todo", 3, 8, 6);
        AddTask(1, 3, "Write the release steps", "todo", 7, 10, 3);
        AddTask(2, 2, "Collect requirements", "done", -10, -5, 6, (2, -9, 4), (2, -7, 2));
        AddTask(2, 2, "Design the database", "doing", -4, 3, 10, (2, -2, 5));
        AddTask(2, 1, "Build the receiving screen", "todo", 4, 12, 20);
        AddTask(2, null, "Build the stocktaking screen", "todo", 12, 20, 20);
        AddTask(3, 3, "Choose a moving company", "doing", -5, 2, 4, (3, -4, 1.5));
        AddTask(3, 1, "Arrange the cabling", "todo", 5, 15, 5);

        void AddTask(int project, int? member, string title, string status, int start, int due, double estimate, params (int Member, int Day, double Hours)[] logs)
        {
            task++;
            connection.Execute(
                """
                INSERT INTO tasks (id, project_id, member_id, title, status, start_date, due_date, estimate_hours, sort_index)
                VALUES (@Id, @ProjectId, @MemberId, @Title, @Status, @StartDate, @DueDate, @EstimateHours, @SortIndex)
                """,
                new TaskItem
                {
                    Id = task,
                    ProjectId = project,
                    MemberId = member,
                    Title = title,
                    Status = status,
                    StartDate = DateTime.Today.AddDays(start),
                    DueDate = DateTime.Today.AddDays(due),
                    EstimateHours = estimate,
                    SortIndex = task,
                }, transaction);
            foreach (var log in logs)
            {
                connection.Execute(
                    "INSERT INTO work_logs (task_id, member_id, work_date, hours) VALUES (@TaskId, @MemberId, @WorkDate, @Hours)",
                    new WorkLog { TaskId = task, MemberId = log.Member, WorkDate = DateTime.Today.AddDays(log.Day), Hours = log.Hours },
                    transaction);
            }
        }
    }
}
