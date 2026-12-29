using System.Drawing;
using System.Windows.Forms;
using Gridulator.WinForms;

namespace Gridulator.Docs.Tracker.WinForms;

public class MainForm : Form
{
    // <layout>
    private readonly GridControl _projects = new() { Dock = DockStyle.Fill };
    private readonly GridControl _tasks = new() { Dock = DockStyle.Fill };
    private readonly GridControl _workLogs = new() { Dock = DockStyle.Fill };
    private readonly Label _status = new() { Dock = DockStyle.Bottom, AutoSize = false, Height = 24 };
    private readonly Button _undo = new() { Text = "Undo", AutoSize = true, Enabled = false };
    private readonly Button _redo = new() { Text = "Redo", AutoSize = true, Enabled = false };
    private readonly CheckBox _group = new() { Text = "Group by status", AutoSize = true, Margin = new Padding(12, 7, 0, 0) };
    private readonly CheckBox _hideDone = new() { Text = "Hide done", AutoSize = true, Margin = new Padding(12, 7, 0, 0) };

    private void BuildLayout()
    {
        Text = "Task tracker";
        ClientSize = new Size(1120, 640);

        // Projects on the left, tasks at the top right, work logs at the bottom right
        var right = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, Size = new Size(800, 600), SplitterDistance = 370 };
        right.Panel1.Controls.Add(_tasks);
        right.Panel1.Controls.Add(ButtonRow(
            NewButton("Add task", OnAddTask), NewButton("Delete selected", (_, _) => _screen.DeleteTasks()),
            _undo, _redo, _group, _hideDone));
        right.Panel2.Controls.Add(_workLogs);
        right.Panel2.Controls.Add(ButtonRow(
            NewButton("Add work log", OnAddWorkLog), NewButton("Delete selected", (_, _) => _screen.DeleteWorkLogs())));

        var main = new SplitContainer { Dock = DockStyle.Fill, Size = new Size(1120, 600), SplitterDistance = 300 };
        main.Panel1.Controls.Add(_projects);
        main.Panel2.Controls.Add(right);
        Controls.Add(main);
        Controls.Add(_status);
    }
    // </layout>

    // <window>
    private readonly TrackerScreen _screen;

    public MainForm(string databasePath)
    {
        BuildLayout();

        var repository = new TrackerRepository(new TrackerDatabase(databasePath));
        var members = repository.GetMembers();

        // Give the settings to the grids, and connect them to the database
        var tasks = _tasks.Load(TrackerGrids.Tasks(members));
        _screen = new TrackerScreen(
            repository,
            _projects.Load(TrackerGrids.Projects()),
            tasks,
            _workLogs.Load(TrackerGrids.WorkLogs(members)),
            action => BeginInvoke(action));

        _screen.StatusChanged += message => _status.Text = message;
        tasks.History.Changed += (_, _) =>
        {
            _undo.Enabled = tasks.History.CanUndo;
            _redo.Enabled = tasks.History.CanRedo;
        };
        FormClosing += (_, _) => _screen.SaveLayout();

        _undo.Click += (_, _) => tasks.History.Undo();
        _redo.Click += (_, _) => tasks.History.Redo();
        _group.CheckedChanged += (_, _) => _screen.GroupByStatus(_group.Checked);
        _hideDone.CheckedChanged += (_, _) => _screen.HideDone(_hideDone.Checked);
    }
    // </window>

    // <buttons>
    private void OnAddTask(object? sender, EventArgs e)
    {
        if (_screen.AddTask() is not { } row) return;

        // Show the new row, and start by typing its name
        _tasks.ScrollToRow(row);
        _tasks.Table!.Edit.BeginEdit(row.GetCell("Title")!);
    }

    private void OnAddWorkLog(object? sender, EventArgs e)
    {
        if (_screen.AddWorkLog() is { } row) _workLogs.ScrollToRow(row);
    }
    // </buttons>

    /// <summary>Prepares the state for the images in the documentation.</summary>
    internal void PrepareScene(string scene) => Scenes.Prepare(scene, _tasks.Table!, () => _group.Checked = true);

    private static Button NewButton(string text, EventHandler click)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += click;
        return button;
    }

    private static FlowLayoutPanel ButtonRow(params Control[] controls)
    {
        var panel = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
        panel.Controls.AddRange(controls);
        return panel;
    }
}
