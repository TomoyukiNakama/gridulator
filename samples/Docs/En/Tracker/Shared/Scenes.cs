using System.IO;

namespace Gridulator.Docs.Tracker;

/// <summary>
/// Prepares the state after an operation, for the images in the documentation (not part of the tutorial code).
/// Scenes: start (first screen), edit (choosing a status from the list), group (grouped by status).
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
