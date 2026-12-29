using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;

namespace Gridulator.Docs.Tracker.Avalonia;

public partial class MainWindow : Window
{
    // <window>
    private readonly TrackerScreen _screen;

    public MainWindow(string databasePath)
    {
        InitializeComponent();

        var repository = new TrackerRepository(new TrackerDatabase(databasePath));
        var members = repository.GetMembers();

        // Give the settings to the grids, and connect them to the database
        var tasks = Tasks.Load(TrackerGrids.Tasks(members));
        _screen = new TrackerScreen(
            repository,
            Projects.Load(TrackerGrids.Projects()),
            tasks,
            WorkLogs.Load(TrackerGrids.WorkLogs(members)),
            action => Dispatcher.UIThread.Post(action));

        _screen.StatusChanged += message => Status.Text = message;
        tasks.History.Changed += (_, _) =>
        {
            UndoButton.IsEnabled = tasks.History.CanUndo;
            RedoButton.IsEnabled = tasks.History.CanRedo;
        };
        Closing += (_, _) => _screen.SaveLayout();
    }
    // </window>

    // <buttons>
    private void OnAddTask(object? sender, RoutedEventArgs e)
    {
        if (_screen.AddTask() is not { } row) return;

        // Show the new row, and start by typing its name
        Tasks.ScrollToRow(row);
        Tasks.Table!.Edit.BeginEdit(row.GetCell("Title")!);
    }

    private void OnDeleteTasks(object? sender, RoutedEventArgs e) => _screen.DeleteTasks();

    private void OnUndo(object? sender, RoutedEventArgs e) => Tasks.Table!.History.Undo();

    private void OnRedo(object? sender, RoutedEventArgs e) => Tasks.Table!.History.Redo();

    private void OnGroup(object? sender, RoutedEventArgs e) => _screen.GroupByStatus(GroupBox.IsChecked == true);

    private void OnHideDone(object? sender, RoutedEventArgs e) => _screen.HideDone(HideDoneBox.IsChecked == true);

    private void OnAddWorkLog(object? sender, RoutedEventArgs e)
    {
        if (_screen.AddWorkLog() is { } row) WorkLogs.ScrollToRow(row);
    }

    private void OnDeleteWorkLogs(object? sender, RoutedEventArgs e) => _screen.DeleteWorkLogs();
    // </buttons>
}
