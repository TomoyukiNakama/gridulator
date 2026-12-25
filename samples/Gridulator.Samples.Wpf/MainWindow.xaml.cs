using System.Diagnostics;
using System.Windows;
using System.Windows.Controls.Primitives;
using Gridulator.Rendering;
using Microsoft.Win32;

namespace Gridulator.Samples.Wpf;

/// <summary>Demo window: the shared demo table plus toggles for the main features.</summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Table = Grid.Load(DemoData.CreateOptions());
        Table.DataFiltered += (_, _) => UpdateStatus();
        Table.RowSelectionChanged += (_, _) => UpdateStatus();
        Table.RowClick += (_, e) => { _clicked = e.Row; UpdateStatus(); };
        Table.FocusedCellChanged += (_, e) => { _focused = e.NewCell; UpdateStatus(); };
        Table.CellEdited += (_, e) => Status.Text = $"Edited {e.Cell.Field}: {e.Cell.OldValue} → {e.Cell.Value}";
        Table.ValidationFailed += (_, e) => Status.Text = $"Invalid {e.Cell.Field}: {string.Join(", ", e.Errors)}";
        Grid.LinkClicked += (_, url) =>
        {
            if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        };
        UpdateStatus();
    }

    public GridTable Table { get; }

    private Row? _clicked;
    private Cell? _focused;

    private void UpdateStatus() => Status.Text = DemoData.Describe(Table, _clicked, _focused);

    private static bool IsOn(object sender) => ((ToggleButton)sender).IsChecked == true;

    private void OnGroup(object sender, RoutedEventArgs e)
    {
        if (IsOn(sender)) Table.Groups.SetGroupBy("gender");
        else Table.Groups.SetGroupBy();
    }

    private void OnPaging(object sender, RoutedEventArgs e) => Table.Pages.SetEnabled(IsOn(sender));

    private void OnFreeze(object sender, RoutedEventArgs e) => DemoData.SetTopRowsFrozen(Table, IsOn(sender));

    private void OnFitData(object sender, RoutedEventArgs e)
    {
        // FitDataTable: the grid ends at the last column; aligned left, the control takes only the width of the columns.
        DemoData.SetFitDataTable(Table, IsOn(sender));
        Grid.HorizontalAlignment = IsOn(sender) ? HorizontalAlignment.Left : HorizontalAlignment.Stretch;
    }

    private void OnTheme(object sender, RoutedEventArgs e) => Table.Theme = IsOn(sender) ? GridTheme.Midnight : GridTheme.Default;

    private void OnLocale(object sender, RoutedEventArgs e) => Table.Localize.SetLocale(IsOn(sender) ? "ja" : "default");

    private void OnAddRow(object sender, RoutedEventArgs e)
    {
        var row = Table.AddRow(new Dictionary<string, object?> { ["id"] = Table.GetDataCount() + 1, ["name"] = "New person", ["progress"] = 0, ["rating"] = 0, ["car"] = false }, top: true);
        Grid.ScrollToRow(row);
    }

    private void OnDeleteSelected(object sender, RoutedEventArgs e)
    {
        foreach (var row in Table.Selection.SelectedRows.ToList()) Table.DeleteRow(row);
    }

    private void OnUndo(object sender, RoutedEventArgs e) => Table.History.Undo();

    private void OnRedo(object sender, RoutedEventArgs e) => Table.History.Redo();

    private void OnClearFilters(object sender, RoutedEventArgs e)
    {
        Table.Filter.ClearHeaderFilter();
        Table.Filter.ClearFilter();
    }

    private void OnExport(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "data.csv" };
        if (dialog.ShowDialog(this) == true) System.IO.File.WriteAllText(dialog.FileName, Table.Export.ToCsv(bom: true));
    }
}
