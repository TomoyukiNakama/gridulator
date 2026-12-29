# Build a task tracker (1): Read a database into three grids

These three pages build a "task tracker" screen that is connected to a database.
The database is SQLite, and the code reads and writes it with Dapper.
SQLite is a database that is stored in one file. You do not need a server.
Dapper is a library that puts the results of SQL into your classes.

1. **Read a database into three grids** (this page)
2. [Edit and save to the database](tracker-edit.md)
3. [Reorder, group and remember the columns](tracker-group.md)

For the basics (column definitions and how to edit), first read one of the [WinForms](winforms.md), [WPF](wpf.md) or [Avalonia](avalonia.md) tutorials.

## What you can do

- Show the contents of a database in a grid
- Select a project in the left grid to show its tasks in the right grid
- Select a task to show its work logs in the bottom grid
- Show names instead of database numbers (such as member numbers)
- Show overdue tasks in red

The finished app is in the repository. You can run it as it is.

```powershell
git clone https://github.com/TomoyukiNakama/gridulator.git
cd gridulator
dotnet run --project samples/Docs/En/Tracker/Gridulator.Docs.En.Tracker.Wpf -f net10.0-windows
```

For WinForms or Avalonia, change the last line to one of these.

```powershell
dotnet run --project samples/Docs/En/Tracker/Gridulator.Docs.En.Tracker.WinForms -f net10.0-windows
dotnet run --project samples/Docs/En/Tracker/Gridulator.Docs.En.Tracker.Avalonia
```

You only need the .NET 10 SDK.
The first time you run it, the app creates `tracker.db` with sample data in the same folder as the executable.
To go back to the first state, close the app and delete `tracker.db`.

## Minimal code

### 1. Prepare

In your own project, add two packages besides Gridulator.

```powershell
dotnet add package Dapper
dotnet add package Microsoft.Data.Sqlite
```

The code is in the five files below. All three UIs share them. Only the window is different.

| File | Role |
|---|---|
| `Models.cs` | The classes for one row of data |
| `TrackerDatabase.cs` | Opens the database file, and creates it if it does not exist |
| `TrackerRepository.cs` | Reads and writes with SQL |
| `TrackerGrids.cs` | The settings of the three grids |
| `TrackerScreen.cs` | Connects the grids to the database |

### 2. Create the tables

A project has tasks, and a task has work logs.

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerDatabase.cs#schema)]

- `sort_index` is the order that the user made on the screen.
- `deleted_at` is the time of deletion. Deleted rows stay in the database, and the queries leave them out. This makes it possible to undo a deletion.
- `settings` holds settings of the screen, such as column widths.

This part opens the file. If there is no file, it creates the tables and the sample data.

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerDatabase.cs#open)]

### 3. Create the classes for one row

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/Models.cs#models)]

The code changes `Progress` and `ActualHours`.
The classes implement `INotifyPropertyChanged` to tell the grid about these changes.

### 4. Read the data

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerRepository.cs#read)]

When the column names in SQL match the property names, Dapper fills in the values.
`ToList` turns the result of `Query` into a list, and the list goes to the grid as it is.

### 5. Write the grid settings

This is the project grid on the left.

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerGrids.cs#projects)]

This is the task grid. It also has the settings for editing and reordering. Pages 2 and 3 explain them.

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerGrids.cs#tasks)]

The due date column has its own method.
`FormatterFunction` is a function that decides what to draw in the cell. Here it makes overdue tasks red.

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerGrids.cs#due)]

### 6. Connect the grids

`RowSelectionChanged` occurs when the user selects a row.
The code uses the data of the selected row, and replaces the contents of the next grid with `SetData`.

[!code-csharp[](../../../samples/Docs/En/Tracker/Shared/TrackerScreen.cs#selection)]

### 7. Put them on the screen

Place three grids, and pass the settings to `Load`.
`Load` returns a `GridTable` (the grid's model). Pass it to `TrackerScreen`.

#### WPF

[!code-xml[](../../../samples/Docs/En/Tracker/Gridulator.Docs.En.Tracker.Wpf/MainWindow.xaml#layout)]

[!code-csharp[](../../../samples/Docs/En/Tracker/Gridulator.Docs.En.Tracker.Wpf/MainWindow.xaml.cs#window)]

#### WinForms

[!code-csharp[](../../../samples/Docs/En/Tracker/Gridulator.Docs.En.Tracker.WinForms/MainForm.cs#layout)]

[!code-csharp[](../../../samples/Docs/En/Tracker/Gridulator.Docs.En.Tracker.WinForms/MainForm.cs#window)]

#### Avalonia

[!code-xml[](../../../samples/Docs/En/Tracker/Gridulator.Docs.En.Tracker.Avalonia/MainWindow.axaml#layout)]

[!code-csharp[](../../../samples/Docs/En/Tracker/Gridulator.Docs.En.Tracker.Avalonia/MainWindow.axaml.cs#window)]

## Result

The third task is selected. The bottom grid shows its work logs.

WPF:

![The task tracker in WPF](../images/wpf/tracker-start.png)

WinForms:

![The task tracker in WinForms](../images/winforms/tracker-start.png)

Avalonia:

![The task tracker in Avalonia](../images/avalonia/tracker-start.png)

## Common settings

| Setting | Meaning | Default |
|---|---|---|
| `TableOptions.SelectableRows` | Lets the user select rows | `false` |
| `TableOptions.SelectableRowsMax` | The maximum number of selected rows | None |
| `TableOptions.SelectableRowsRangeMode` | How to select rows. With `"click"`, a click selects only that row. Ctrl+click adds a row, and Shift+click selects a range | `"drag"` (each click turns the selection of the row on or off) |
| `TableOptions.Placeholder` | The text to show when there are no rows | None |
| `"lookup"` in `ColumnDefinition.Formatter` | Shows the text that `FormatterParams` gives for the value | – |
| `ColumnDefinition.FormatterFunction` | A function that decides what to draw in the cell | None |

For details, see [Row selection](../features/selection.md) and [Formatters](../features/formatters.md).

## Notes

- With `"click"`, a click on another row raises `RowSelectionChanged` twice: first with no selected rows, then with the new row. The sample does nothing when no row is selected.
- `SetData` replaces everything in the grid. The selection and the undo history are cleared too.
- SQLite has no date type. In this sample, dates are saved as text, and Dapper turns them back into `DateTime`.
- On .NET Framework (`net472`), set `PlatformTarget` to `x64` in the project. SQLite uses a native DLL for each CPU type. Without this setting, the build may use the 32-bit DLL, and the app fails when it starts. The sample projects already have this setting.
- This sample reads and writes the database on the UI thread. This is fine for a small local file. With many rows or a database on a server, read on another thread, and then call `SetData` on the UI thread.

## Read next

- [Build a task tracker (2): Edit and save to the database](tracker-edit.md)
