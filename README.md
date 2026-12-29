# Gridulator

A data grid control for WinForms, WPF and Avalonia, modelled on the JavaScript grid library [Tabulator](https://github.com/tabulator-tables/tabulator) (MIT).

**Documentation:** https://tomoyukinakama.github.io/gridulator/ — tutorials for WinForms, WPF and Avalonia, and a feature guide.

Japanese / 日本語: https://tomoyukinakama.github.io/gridulator/ja/

All the logic lives in a shared, UI-independent Core: sorting, filtering, grouping, paging, editing and validation, history, selection, clipboard, column calculations, tree data, persistence and virtual scrolling. Each platform only draws the grid and passes input through.

**.NET 10 is the primary target** (tests run on .NET 10 and .NET Framework 4.7.2).
.NET 8 builds are still shipped, but Microsoft support for .NET 8 (and .NET 9) ended on 2026-11-10; they are not tested routinely.
.NET Framework 4.7.2 or later is supported by the WinForms and WPF packages.

| Package | Targets |
|---|---|
| `Gridulator.Core` | netstandard2.0, net8.0, net10.0 |
| `Gridulator.WinForms` | net472, net8.0-windows, net10.0-windows |
| `Gridulator.Wpf` | net472, net8.0-windows, net10.0-windows |
| `Gridulator.Avalonia` | net8.0, net10.0 (Avalonia 12) |

## Install

Preview versions are on NuGet. Add the package for your UI; `Gridulator.Core` comes with it.

```powershell
dotnet add package Gridulator.WinForms --prerelease
dotnet add package Gridulator.Wpf --prerelease
dotnet add package Gridulator.Avalonia --prerelease
```

## Build and run

```powershell
dotnet build Gridulator.slnx
dotnet test Gridulator.slnx
dotnet run --project samples/Gridulator.Samples.WinForms -f net10.0-windows
dotnet run --project samples/Gridulator.Samples.Wpf -f net10.0-windows
dotnet run --project samples/Gridulator.Samples.Avalonia
```

Porting status per Tabulator module: [docs/PORTING.md](https://github.com/TomoyukiNakama/gridulator/blob/main/docs/PORTING.md).
License: [MIT](https://github.com/TomoyukiNakama/gridulator/blob/main/LICENSE). Third-party notices: [THIRD-PARTY-NOTICES.md](https://github.com/TomoyukiNakama/gridulator/blob/main/THIRD-PARTY-NOTICES.md).

Status: early development (preview). The public API may change between preview versions.
