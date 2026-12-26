using System.Collections;
using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Layout;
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

        // The rows come from an ObservableCollection bound through ItemsSource: changes to the collection show in the
        // grid. ClearData empties this collection; ReplaceData switches ItemsSource to the new collection.
        Grid.ItemsSource = new ObservableCollection<Dictionary<string, object?>>(DemoData.CreateRows());
        Table.DataFiltered += (_, _) => UpdateStatus();
        Table.RowSelectionChanged += (_, _) => UpdateStatus();
        Table.RowClick += (_, e) => { _clicked = e.Row; UpdateStatus(); };
        Table.FocusedCellChanged += (_, e) => { _focused = e.NewCell; UpdateStatus(); };
        Table.SelectRange.RangeChanged += (_, _) => UpdateStatus();
        Table.SelectRange.RangeAdded += (_, _) => UpdateStatus();
        Table.CellEdited += (_, e) => Status.Text = $"Edited {e.Cell.Field}: {e.Cell.OldValue} → {e.Cell.Value}";
        Table.CellDoubleClick += (_, e) => Status.Text = DemoData.DescribeDoubleClick(e.Cell);
        Table.HeaderDoubleClick += (_, e) => Status.Text = $"Header double-clicked: {e.Column.Title}";
        Table.GroupContextMenu += (_, e) => Status.Text = $"Group right-clicked: {e.Group.Key} ({e.Group.AllRows.Count()} rows)";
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

    private void UpdateStatus() => Status.Text = DemoData.Describe(Table, _clicked, _focused, Grid.ItemsSource as IList);

    private static bool IsOn(object? sender) => sender is ToggleButton { IsChecked: true };

    private void OnGroup(object? sender, RoutedEventArgs e)
    {
        if (IsOn(sender)) Table.Groups.SetGroupBy("gender");
        else Table.Groups.SetGroupBy();
    }

    private void OnNotes(object? sender, RoutedEventArgs e) => DemoData.SetNotesVisible(Table, IsOn(sender));

    private void OnProgressSlider(object? sender, RoutedEventArgs e) => DemoData.SetProgressSlider(Table, IsOn(sender));

    private void OnResizeRows(object? sender, RoutedEventArgs e) => Table.Options.ResizableRows = IsOn(sender);

    private void OnResponsive(object? sender, RoutedEventArgs e) => DemoData.SetResponsive(Table, IsOn(sender));

    private void OnMoveRows(object? sender, RoutedEventArgs e) => DemoData.SetMovableRows(Table, IsOn(sender));

    private void OnCellRanges(object? sender, RoutedEventArgs e)
    {
        DemoData.SetCellRanges(Table, IsOn(sender));
        UpdateStatus();
    }

    private void OnFreeze(object? sender, RoutedEventArgs e) => DemoData.SetTopRowsFrozen(Table, IsOn(sender));

    private void OnFitData(object? sender, RoutedEventArgs e)
    {
        // FitDataTable: the grid ends at the last column; aligned left, the control takes only the width of the columns.
        DemoData.SetFitDataTable(Table, IsOn(sender));
        Grid.HorizontalAlignment = IsOn(sender) ? HorizontalAlignment.Left : HorizontalAlignment.Stretch;
    }

    private void OnPaging(object? sender, RoutedEventArgs e) => Table.Pages.SetEnabled(IsOn(sender));

    private void OnTheme(object? sender, RoutedEventArgs e) => Table.Theme = IsOn(sender) ? GridTheme.Midnight : GridTheme.Default;

    private void OnLocale(object? sender, RoutedEventArgs e) => Table.Localize.SetLocale(IsOn(sender) ? "ja" : "default");

    private void OnAddRow(object? sender, RoutedEventArgs e)
    {
        var row = Table.AddRow(DemoData.NewPerson(Table.GetDataCount() + 1), top: true);
        Grid.ScrollToRow(row);
    }

    private void OnDeleteSelected(object? sender, RoutedEventArgs e)
    {
        foreach (var row in Table.Selection.SelectedRows.ToList()) Table.DeleteRow(row);
    }

    private void OnClearData(object? sender, RoutedEventArgs e)
    {
        Table.ClearData();
        ResetStatus();
    }

    private void OnReloadData(object? sender, RoutedEventArgs e)
    {
        Table.ReplaceData(new ObservableCollection<Dictionary<string, object?>>(DemoData.CreateRows()));
        ResetStatus();
    }

    // Adds a row to the bound collection itself, not through the grid: it shows only while the grid watches it.
    private void OnAddToCollection(object? sender, RoutedEventArgs e)
    {
        if (Grid.ItemsSource is not IList list) return;
        list.Insert(0, DemoData.NewPerson(list.Count + 1));
        UpdateStatus();
    }

    private void ResetStatus()
    {
        _clicked = null;
        _focused = null;
        UpdateStatus();
    }

    // A data tree in its own window: select a row to select the people under it; the count includes expanded rows.
    private void OnTree(object? sender, RoutedEventArgs e)
    {
        var grid = new Gridulator.Avalonia.GridControl();
        grid.Load(DemoData.CreateTreeOptions());
        new Window { Title = "Tree", Width = 640, Height = 360, Content = grid }.Show(this);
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
            DefaultExtension = "csv",
            FileTypeChoices = new[]
            {
                new FilePickerFileType("CSV") { Patterns = new[] { "*.csv" } },
                new FilePickerFileType("Excel") { Patterns = new[] { "*.xlsx" } },
                new FilePickerFileType("HTML") { Patterns = new[] { "*.html" } },
                new FilePickerFileType("JSON Lines") { Patterns = new[] { "*.jsonl" } },
            },
        });
        if (file is null) return;
        await using var stream = await file.OpenWriteAsync();
        DemoData.Export(Table, stream, file.Name);
    }

    private async void OnImport(object? sender, RoutedEventArgs e)
    {
        var files = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            FileTypeFilter = new[] { new FilePickerFileType("CSV or JSON") { Patterns = new[] { "*.csv", "*.json" } } },
        });
        if (files.Count == 0) return;
        string text;
        await using (var stream = await files[0].OpenReadAsync())
        using (var reader = new StreamReader(stream))
        {
            text = await reader.ReadToEndAsync();
        }

        string? error = null;
        void OnError(object? s, string message) => error = message;
        Table.Import.ImportError += OnError;
        try
        {
            if (!DemoData.Import(Table, text, files[0].Name))
            {
                var dialog = new Window
                {
                    Title = "Import",
                    Width = 420,
                    SizeToContent = SizeToContent.Height,
                    WindowStartupLocation = WindowStartupLocation.CenterOwner,
                    Content = new TextBlock { Text = error, Margin = new global::Avalonia.Thickness(16), TextWrapping = global::Avalonia.Media.TextWrapping.Wrap },
                };
                await dialog.ShowDialog(this);
            }
        }
        finally
        {
            Table.Import.ImportError -= OnError;
        }
    }
}
