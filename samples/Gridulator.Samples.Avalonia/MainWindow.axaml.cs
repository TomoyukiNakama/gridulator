using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Gridulator.Rendering;

namespace Gridulator.Samples.Avalonia;

/// <summary>Demo window: the shared demo table plus toggles for the main features.</summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Table = Grid.Load(DemoData.CreateOptions());
        Table.DataFiltered += (_, _) => UpdateStatus();
        Table.RowSelectionChanged += (_, _) => UpdateStatus();
        Table.CellEdited += (_, e) => Status.Text = $"Edited {e.Cell.Field}: {e.Cell.OldValue} → {e.Cell.Value}";
        Table.ValidationFailed += (_, e) => Status.Text = $"Invalid {e.Cell.Field}: {string.Join(", ", e.Errors)}";
        Grid.LinkClicked += (_, url) =>
        {
            if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase)) Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        };
        UpdateStatus();
    }

    public GridTable Table { get; }

    private void UpdateStatus() =>
        Status.Text = $"{Table.RowManager.ActiveRows.Count} of {Table.GetDataCount()} rows, {Table.Selection.SelectedRows.Count} selected";

    private static bool IsOn(object? sender) => sender is ToggleButton { IsChecked: true };

    private void OnGroup(object? sender, RoutedEventArgs e)
    {
        if (IsOn(sender)) Table.Groups.SetGroupBy("gender");
        else Table.Groups.SetGroupBy(Array.Empty<string>());
    }

    private void OnPaging(object? sender, RoutedEventArgs e) => Table.Pages.SetEnabled(IsOn(sender));

    private void OnTheme(object? sender, RoutedEventArgs e) => Table.Theme = IsOn(sender) ? GridTheme.Midnight : GridTheme.Default;

    private void OnLocale(object? sender, RoutedEventArgs e) => Table.Localize.SetLocale(IsOn(sender) ? "ja" : "default");

    private void OnAddRow(object? sender, RoutedEventArgs e)
    {
        var row = Table.AddRow(new Dictionary<string, object?> { ["id"] = Table.GetDataCount() + 1, ["name"] = "New person", ["progress"] = 0, ["rating"] = 0, ["car"] = false }, top: true);
        Grid.View!.ScrollToRow(row);
    }

    private void OnDeleteSelected(object? sender, RoutedEventArgs e)
    {
        foreach (var row in Table.Selection.SelectedRows.ToList()) Table.DeleteRow(row);
    }

    private void OnUndo(object? sender, RoutedEventArgs e) => Table.History.Undo();

    private void OnRedo(object? sender, RoutedEventArgs e) => Table.History.Redo();

    private void OnClearFilters(object? sender, RoutedEventArgs e)
    {
        Table.Filter.ClearHeaderFilter();
        Table.Filter.ClearFilter();
    }

    private async void OnExport(object? sender, RoutedEventArgs e)
    {
        var file = await StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            SuggestedFileName = "data.csv",
            FileTypeChoices = new[] { new FilePickerFileType("CSV") { Patterns = new[] { "*.csv" } } },
        });
        if (file is null) return;
        await using var stream = await file.OpenWriteAsync();
        await using var writer = new StreamWriter(stream);
        await writer.WriteAsync(Table.Export.ToCsv(bom: true));
    }
}
