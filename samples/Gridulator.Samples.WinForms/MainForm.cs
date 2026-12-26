using System.Collections;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using Gridulator.Rendering;
using Gridulator.WinForms;

namespace Gridulator.Samples.WinForms;

/// <summary>Demo window: the shared demo table plus toggles for the main features.</summary>
public sealed class MainForm : Form
{
    private readonly GridControl _grid = new() { Dock = DockStyle.Fill };
    private readonly ToolStripStatusLabel _status = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };

    public MainForm()
    {
        Text = "Gridulator - WinForms";
        ClientSize = new Size(1100, 650);
        StartPosition = FormStartPosition.CenterScreen;
        Grid = _grid.Load(DemoData.CreateOptions());

        // The rows come from a BindingList bound through DataSource: changes to the list show in the grid.
        // ClearData empties this list; ReplaceData switches DataSource to the new list.
        _grid.DataSource = new BindingList<Dictionary<string, object?>>(DemoData.CreateRows());

        var tools = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        tools.Items.Add(Toggle("Group by gender", on => { if (on) Grid.Groups.SetGroupBy("gender"); else Grid.Groups.SetGroupBy(); }));
        tools.Items.Add(Toggle("Pagination", on => Grid.Pages.SetEnabled(on)));
        tools.Items.Add(Toggle("Midnight theme", on => Grid.Theme = on ? GridTheme.Midnight : GridTheme.Default));
        tools.Items.Add(Toggle("日本語", on => Grid.Localize.SetLocale(on ? "ja" : "default")));
        tools.Items.Add(Toggle("Freeze top rows", on => DemoData.SetTopRowsFrozen(Grid, on)));
        tools.Items.Add(Toggle("Fit to data", on =>
        {
            // FitDataTable: the grid ends at the last column; with AutoSize, the control takes only the width of the columns.
            DemoData.SetFitDataTable(Grid, on);
            _grid.Dock = on ? DockStyle.Left : DockStyle.Fill;
            _grid.AutoSize = on;
        }));
        tools.Items.Add(Toggle("Show notes", on => DemoData.SetNotesVisible(Grid, on)));
        tools.Items.Add(Toggle("Progress slider", on => DemoData.SetProgressSlider(Grid, on)));
        tools.Items.Add(Toggle("Cell ranges", on => { DemoData.SetCellRanges(Grid, on); UpdateStatus(); }));
        tools.Items.Add(Toggle("Move rows", on => DemoData.SetMovableRows(Grid, on)));
        tools.Items.Add(Toggle("Resize rows", on => Grid.Options.ResizableRows = on));
        tools.Items.Add(Toggle("Responsive", on => DemoData.SetResponsive(Grid, on)));
        tools.Items.Add(new ToolStripSeparator());
        tools.Items.Add(Button("Add row", () =>
        {
            var row = Grid.AddRow(DemoData.NewPerson(Grid.GetDataCount() + 1), top: true);
            _grid.ScrollToRow(row);
        }));
        tools.Items.Add(Button("Delete selected", () =>
        {
            foreach (var row in Grid.Selection.SelectedRows.ToList()) Grid.DeleteRow(row);
        }));
        tools.Items.Add(Button("Tree...", ShowTree));
        tools.Items.Add(Button("Undo", () => Grid.History.Undo()));
        tools.Items.Add(Button("Redo", () => Grid.History.Redo()));
        tools.Items.Add(Button("Clear filters", () => { Grid.Filter.ClearHeaderFilter(); Grid.Filter.ClearFilter(); }));
        tools.Items.Add(Button("Export...", ExportFile));
        tools.Items.Add(Button("Import...", ImportFile));
        tools.Items.Add(new ToolStripSeparator());
        tools.Items.Add(Button("Clear data", () => { Grid.ClearData(); ResetStatus(); }));
        tools.Items.Add(Button("Reload data", () =>
        {
            Grid.ReplaceData(new BindingList<Dictionary<string, object?>>(DemoData.CreateRows()));
            ResetStatus();
        }));
        tools.Items.Add(Button("Add to collection", () =>
        {
            // Adds a row to the bound list itself, not through the grid: it shows only while the grid watches it.
            if (_grid.DataSource is not IList list) return;
            list.Insert(0, DemoData.NewPerson(list.Count + 1));
            UpdateStatus();
        }));

        var statusStrip = new StatusStrip();
        statusStrip.Items.Add(_status);

        Controls.Add(_grid);
        Controls.Add(tools);
        Controls.Add(statusStrip);

        Grid.DataFiltered += (_, _) => UpdateStatus();
        Grid.RowSelectionChanged += (_, _) => UpdateStatus();
        Grid.RowClick += (_, e) => { _clicked = e.Row; UpdateStatus(); };
        Grid.FocusedCellChanged += (_, e) => { _focused = e.NewCell; UpdateStatus(); };
        Grid.SelectRange.RangeChanged += (_, _) => UpdateStatus();
        Grid.SelectRange.RangeAdded += (_, _) => UpdateStatus();
        Grid.CellEdited += (_, e) => _status.Text = $"Edited {e.Cell.Field}: {e.Cell.OldValue} → {e.Cell.Value}";
        Grid.CellDoubleClick += (_, e) => _status.Text = DemoData.DescribeDoubleClick(e.Cell);
        Grid.HeaderDoubleClick += (_, e) => _status.Text = $"Header double-clicked: {e.Column.Title}";
        Grid.GroupContextMenu += (_, e) => _status.Text = $"Group right-clicked: {e.Group.Key} ({e.Group.AllRows.Count()} rows)";
        Grid.ValidationFailed += (_, e) => _status.Text = $"Invalid {e.Cell.Field}: {string.Join(", ", e.Errors)}";
        _grid.LinkClicked += (_, url) =>
        {
            if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        };
        UpdateStatus();
    }

    public GridTable Grid { get; }

    public GridControl GridControl => _grid;

    private Row? _clicked;
    private Cell? _focused;

    private void UpdateStatus() => _status.Text = DemoData.Describe(Grid, _clicked, _focused, _grid.DataSource as IList);

    private void ResetStatus()
    {
        _clicked = null;
        _focused = null;
        UpdateStatus();
    }

    // A data tree in its own window: select a row to select the people under it; the count includes expanded rows.
    private void ShowTree()
    {
        var tree = new Form { Text = "Tree", Width = 640, Height = 360, StartPosition = FormStartPosition.CenterParent };
        var grid = new GridControl { Dock = DockStyle.Fill };
        grid.Load(DemoData.CreateTreeOptions());
        tree.Controls.Add(grid);
        tree.Show(this);
    }

    private static ToolStripButton Toggle(string text, Action<bool> apply)
    {
        var button = new ToolStripButton(text) { CheckOnClick = true };
        button.CheckedChanged += (_, _) => apply(button.Checked);
        return button;
    }

    private static ToolStripButton Button(string text, Action action)
    {
        var button = new ToolStripButton(text);
        button.Click += (_, _) => action();
        return button;
    }

    private void ExportFile()
    {
        using var dialog = new SaveFileDialog { Filter = DemoData.ExportFilter, FileName = "data.csv" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        using var stream = File.Create(dialog.FileName);
        DemoData.Export(Grid, stream, dialog.FileName);
    }

    private void ImportFile()
    {
        using var dialog = new OpenFileDialog { Filter = DemoData.ImportFilter };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        string? error = null;
        void OnError(object? sender, string message) => error = message;
        Grid.Import.ImportError += OnError;
        try
        {
            if (!DemoData.Import(Grid, File.ReadAllText(dialog.FileName), dialog.FileName))
            {
                MessageBox.Show(this, error, "Import", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        finally
        {
            Grid.Import.ImportError -= OnError;
        }
    }
}
