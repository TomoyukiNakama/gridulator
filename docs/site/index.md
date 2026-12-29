# Gridulator

Gridulator is a table (data grid) control for WinForms, WPF and Avalonia apps.

Start with the tutorial for the UI you use. The [feature guide](features/index.md) explains each feature on its own page.

- [WinForms tutorial](tutorials/winforms.md)
- [WPF tutorial](tutorials/wpf.md)
- [Avalonia tutorial](tutorials/avalonia.md)
- [Build a task tracker](tutorials/tracker-display.md): read this after one of the above. In three pages, you build a screen that is connected to an SQLite database

## What it can do

- One core (`Gridulator.Core`) shows the same table in WinForms, WPF and Avalonia.
- Sorting, filtering, editing, validation, grouping, calculations, pagination, tree data, range selection with the clipboard, export and import, and more.
- Only the visible rows are drawn, so it stays fast with many rows.

## Supported platforms

| UI | Supported .NET |
|---|---|
| WinForms, WPF | .NET Framework 4.7.2 and later, .NET 8 and later |
| Avalonia | .NET 8 and later |

Preview versions are on NuGet: [`Gridulator.WinForms`](https://www.nuget.org/packages/Gridulator.WinForms), [`Gridulator.Wpf`](https://www.nuget.org/packages/Gridulator.Wpf) and [`Gridulator.Avalonia`](https://www.nuget.org/packages/Gridulator.Avalonia). The [tutorials](tutorials/wpf.md) show how to add them.

## Three terms

| Term | Meaning |
|---|---|
| Control (`GridControl`) | The component you place on the screen. There is one for each UI |
| Table (`GridTable`) | Holds the data and the state, such as sorting and selection. Get it from the control's `Table` |
| Column definition (`ColumnDefinition`) | Settings of a column: header, field to show, width, format and so on |

## Other pages

- [How-to](howto.md): short answers to "I want to..." questions
- [Troubleshooting](troubleshooting.md): common problems
- [Differences from Tabulator](tabulator.md): for people who have used Tabulator
- [API reference](api/Gridulator.yml): all types and members

[日本語のドキュメント](ja/index.md)
