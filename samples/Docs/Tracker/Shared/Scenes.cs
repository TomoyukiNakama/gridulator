using System.IO;

namespace Gridulator.Docs.Tracker;

/// <summary>
/// 文書の画像のために、操作した後の状態を作る（チュートリアルのコードではない）。
/// 場面: start（最初の画面）、edit（状態を一覧から選んでいる）、group（状態でまとめた）。
/// </summary>
internal static class Scenes
{
    public static string CreateTemporaryDatabase()
    {
        var name = System.Reflection.Assembly.GetEntryAssembly()!.GetName().Name;
        var path = Path.Combine(Path.GetTempPath(), name + ".snapshot.db");
        File.Delete(path);
        return path;
    }

    public static void Prepare(string scene, GridTable tasks, Action checkGroup)
    {
        var rows = tasks.GetRows(RowRange.Display);
        rows[2].Select();
        switch (scene)
        {
            case "edit":
                tasks.Edit.BeginEdit(rows[3].GetCell("Status")!);
                break;
            case "group":
                checkGroup();
                break;
        }
    }
}
