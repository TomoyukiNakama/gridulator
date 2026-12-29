using System.Data;
using Dapper;

namespace Gridulator.Docs.Tracker;

/// <summary>最初に入れておく例のデータ。日付は、作った日を基準にする。</summary>
internal static class SampleData
{
    public static void Insert(IDbConnection connection, IDbTransaction transaction)
    {
        connection.Execute("INSERT INTO members (id, name) VALUES (@Id, @Name)", new[]
        {
            new Member { Id = 1, Name = "佐藤" },
            new Member { Id = 2, Name = "鈴木" },
            new Member { Id = 3, Name = "高橋" },
        }, transaction);

        connection.Execute("INSERT INTO projects (id, code, name) VALUES (@Id, @Code, @Name)", new[]
        {
            new Project { Id = 1, Code = "WEB", Name = "会社サイトの改修" },
            new Project { Id = 2, Code = "STK", Name = "在庫管理アプリ" },
            new Project { Id = 3, Code = "MOV", Name = "事務所の移転" },
        }, transaction);

        var task = 0;
        AddTask(1, 1, "今のページを調べる", "done", -20, -14, 8, (1, -18, 5), (1, -16, 3.5));
        AddTask(1, 3, "画面のデザインを作る", "done", -14, -7, 16, (3, -12, 7), (3, -10, 6.5));
        AddTask(1, 2, "トップページを作る", "doing", -7, -1, 12, (2, -5, 6), (2, -3, 7.5));
        AddTask(1, 1, "問い合わせフォームを作る", "doing", -3, 4, 10, (1, -1, 2.5));
        AddTask(1, null, "スマートフォンでの表示を確かめる", "todo", 3, 8, 6);
        AddTask(1, 3, "公開の手順をまとめる", "todo", 7, 10, 3);
        AddTask(2, 2, "必要な機能を聞き取る", "done", -10, -5, 6, (2, -9, 4), (2, -7, 2));
        AddTask(2, 2, "データベースを設計する", "doing", -4, 3, 10, (2, -2, 5));
        AddTask(2, 1, "入荷の画面を作る", "todo", 4, 12, 20);
        AddTask(2, null, "棚卸しの画面を作る", "todo", 12, 20, 20);
        AddTask(3, 3, "引っ越し業者を決める", "doing", -5, 2, 4, (3, -4, 1.5));
        AddTask(3, 1, "配線を手配する", "todo", 5, 15, 5);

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
