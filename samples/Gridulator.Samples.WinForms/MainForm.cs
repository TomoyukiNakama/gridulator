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
        tools.Items.Add(new ToolStripSeparator());
        tools.Items.Add(Button("Add row", () =>
        {
            var row = Grid.AddRow(new Dictionary<string, object?> { ["id"] = Grid.GetDataCount() + 1, ["name"] = "New person", ["progress"] = 0, ["rating"] = 0, ["car"] = false }, top: true);
            _grid.ScrollToRow(row);
        }));
        tools.Items.Add(Button("Delete selected", () =>
        {
            foreach (var row in Grid.Selection.SelectedRows.ToList()) Grid.DeleteRow(row);
        }));
        tools.Items.Add(Button("Undo", () => Grid.History.Undo()));
        tools.Items.Add(Button("Redo", () => Grid.History.Redo()));
        tools.Items.Add(Button("Clear filters", () => { Grid.Filter.ClearHeaderFilter(); Grid.Filter.ClearFilter(); }));
        tools.Items.Add(Button("Export CSV...", ExportCsv));

        var statusStrip = new StatusStrip();
        statusStrip.Items.Add(_status);

        Controls.Add(_grid);
        Controls.Add(tools);
        Controls.Add(statusStrip);

        Grid.DataFiltered += (_, _) => UpdateStatus();
        Grid.RowSelectionChanged += (_, _) => UpdateStatus();
        Grid.RowClick += (_, e) => { _clicked = e.Row; UpdateStatus(); };
        Grid.FocusedCellChanged += (_, e) => { _focused = e.NewCell; UpdateStatus(); };
        Grid.CellEdited += (_, e) => _status.Text = $"Edited {e.Cell.Field}: {e.Cell.OldValue} → {e.Cell.Value}";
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

    private void UpdateStatus() => _status.Text = DemoData.Describe(Grid, _clicked, _focused);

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

    private void ExportCsv()
    {
        using var dialog = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "data.csv" };
        if (dialog.ShowDialog(this) == DialogResult.OK) File.WriteAllText(dialog.FileName, Grid.Export.ToCsv(bom: true));
    }
}
