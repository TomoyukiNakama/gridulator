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
    private readonly Button _undo = new() { Text = "元に戻す", AutoSize = true, Enabled = false };
    private readonly Button _redo = new() { Text = "やり直し", AutoSize = true, Enabled = false };
    private readonly CheckBox _group = new() { Text = "状態でまとめる", AutoSize = true, Margin = new Padding(12, 7, 0, 0) };
    private readonly CheckBox _hideDone = new() { Text = "完了を隠す", AutoSize = true, Margin = new Padding(12, 7, 0, 0) };

    private void BuildLayout()
    {
        Text = "作業管理";
        ClientSize = new Size(1120, 640);

        // 左にプロジェクト、右上にタスク、右下に作業記録
        var right = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, Size = new Size(800, 600), SplitterDistance = 370 };
        right.Panel1.Controls.Add(_tasks);
        right.Panel1.Controls.Add(ButtonRow(
            NewButton("タスクを追加", OnAddTask), NewButton("選んだタスクを削除", (_, _) => _screen.DeleteTasks()),
            _undo, _redo, _group, _hideDone));
        right.Panel2.Controls.Add(_workLogs);
        right.Panel2.Controls.Add(ButtonRow(
            NewButton("作業記録を追加", OnAddWorkLog), NewButton("選んだ記録を削除", (_, _) => _screen.DeleteWorkLogs())));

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

        // 表に設定を渡し、データベースとつなぐ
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

        // 足した行を見せて、名前の入力から始める
        _tasks.ScrollToRow(row);
        _tasks.Table!.Edit.BeginEdit(row.GetCell("Title")!);
    }

    private void OnAddWorkLog(object? sender, EventArgs e)
    {
        if (_screen.AddWorkLog() is { } row) _workLogs.ScrollToRow(row);
    }
    // </buttons>

    /// <summary>文書の画像のために、操作した後の状態を作る。</summary>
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
