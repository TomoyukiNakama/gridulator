# 移植状況

基準: Tabulator `6a77caf` (v6.7.1)。状態: ⬜ 未着手 / 🟨 Core のみ / 🟦 一部プラットフォーム / ✅ 完了

## Core

| 上流 | 状態 | Core | WinForms | WPF | Avalonia | メモ |
|---|---|---|---|---|---|---|
| `core/Tabulator.js` | ⬜ | | | | | |
| `core/RowManager.js` | ⬜ | | | | | |
| `core/ColumnManager.js` | ⬜ | | | | | |
| `core/FooterManager.js` | ⬜ | | | | | |
| `core/Module.js` | ⬜ | | | | | |
| `core/tools/InternalEventBus.js` | ⬜ | | | | | |
| `core/tools/ExternalEventBus.js` | ⬜ | | | | | |
| `core/tools/OptionsList.js` | ⬜ | | | | | |
| `core/tools/DataLoader.js` | ⬜ | | | | | |
| `core/row/Row.js` | ⬜ | | | | | |
| `core/cell/Cell.js` | ⬜ | | | | | |
| `core/column/Column.js` | ⬜ | | | | | |
| `core/rendering/renderers/BasicVertical.js` | ⬜ | | | | | |
| `core/rendering/renderers/BasicHorizontal.js` | ⬜ | | | | | |
| `core/rendering/renderers/VirtualDomVertical.js` | ⬜ | | | | | |
| `core/rendering/renderers/VirtualDomHorizontal.js` | ⬜ | | | | | |

## モジュール（initOrder 順）

| モジュール | moduleName | initOrder | 状態 | Core | WinForms | WPF | Avalonia | メモ |
|---|---|---|---|---|---|---|---|---|
| Persistence | `persistence` | -10 | ⬜ | | | | | |
| Accessor | `accessor` | 0 | ⬜ | | | | | |
| Ajax | `ajax` | 0 | ⬜ | | | | | |
| Clipboard | `clipboard` | 0 | ⬜ | | | | | |
| ColumnCalcs | `columnCalcs` | 0 | ⬜ | | | | | |
| Comms | `comms` | 0 | ⬜ | | | | | |
| DataTree | `dataTree` | 0 | ⬜ | | | | | |
| Download | `download` | 0 | ⬜ | | | | | |
| Edit | `edit` | 0 | ⬜ | | | | | |
| Export | `export` | 0 | ⬜ | | | | | |
| Filter | `filter` | 0 | ⬜ | | | | | |
| Format | `format` | 0 | ⬜ | | | | | |
| FrozenColumns | `frozenColumns` | 0 | ⬜ | | | | | |
| FrozenRows | `frozenRows` | 0 | ⬜ | | | | | |
| GroupRows | `groupRows` | 0 | ⬜ | | | | | |
| History | `history` | 0 | ⬜ | | | | | |
| HtmlTableImport | `htmlTableImport` | 0 | ⬜ | | | | | |
| Import | `import` | 0 | ⬜ | | | | | |
| Interaction | `interaction` | 0 | ⬜ | | | | | |
| Keybindings | `keybindings` | 0 | ⬜ | | | | | |
| Layout | `layout` | 0 | ⬜ | | | | | |
| Localize | `localize` | 0 | ⬜ | | | | | |
| Menu | `menu` | 0 | ⬜ | | | | | |
| MoveColumns | `moveColumn` | 0 | ⬜ | | | | | |
| MoveRows | `moveRow` | 0 | ⬜ | | | | | |
| Mutator | `mutator` | 0 | ⬜ | | | | | |
| Page | `page` | 0 | ⬜ | | | | | |
| Popup | `popup` | 0 | ⬜ | | | | | |
| Print | `print` | 0 | ⬜ | | | | | |
| ReactiveData | `reactiveData` | 0 | ⬜ | | | | | |
| ResizeColumns | `resizeColumns` | 0 | ⬜ | | | | | |
| ResizeRows | `resizeRows` | 0 | ⬜ | | | | | |
| ResizeTable | `resizeTable` | 0 | ⬜ | | | | | |
| ResponsiveLayout | `responsiveLayout` | 0 | ⬜ | | | | | |
| SelectRow | `selectRow` | 0 | ⬜ | | | | | |
| Sort | `sort` | 0 | ⬜ | | | | | |
| Spreadsheet | `spreadsheet` | 0 | ⬜ | | | | | |
| Tooltip | `tooltip` | 0 | ⬜ | | | | | |
| Validate | `validate` | 0 | ⬜ | | | | | |
| SelectRange | `selectRange` | 1 | ⬜ | | | | | |

## 移植しない／置き換えるもの

- `HtmlTableImport`, `Print`: HTML 前提。必要なら .NET 向けに別設計。
- `Ajax`: `HttpClient` ベースのデータローダとして再設計。
- HTML 文字列を返す formatter: `ICellRenderer` に置き換え。
