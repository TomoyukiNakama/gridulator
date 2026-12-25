# 移植状況

基準: Tabulator `6a77caf` (v6.7.1)。状態: ⬜ 未着手 / 🟨 一部 / ✅ 完了 / ➖ 移植しない

プラットフォーム層（WinForms / WPF / Avalonia）は共通の `GridView`・`GridPainter`・`GridController` を使うため、
Core で ✅ の機能は 3 プラットフォームすべてで動く（エディタとヘッダフィルタの表示のみ各プラットフォーム実装）。

## Core

| 上流 | 状態 | Gridulator | メモ |
|---|---|---|---|
| `core/Tabulator.js` | ✅ | GridTable | 公開 API・モジュール生成順・イベント |
| `core/RowManager.js` | ✅ | RowManager | data/display パイプライン（優先度付き）、refreshActiveData の段階 |
| `core/ColumnManager.js` | ✅ | ColumnManager | 列グループ、表示切替、移動、幅、凍結の分類 |
| `core/FooterManager.js` | ✅ | GridView/GridPainter | フッタはページボタンとカウンタのみ |
| `core/Module.js` | ✅ | GridModule |  |
| `core/tools/InternalEventBus.js` | 🟨 | — | モジュール間は直接呼び出しと internal イベントで代替 |
| `core/tools/ExternalEventBus.js` | ✅ | GridTable の .NET event |  |
| `core/tools/OptionsList.js` | ✅ | TableOptions / ColumnDefinition | 型付きプロパティ |
| `core/tools/DataLoader.js` | 🟨 | GridTable.SetData | ローカルデータのみ（Ajax なし） |
| `core/row/Row.js` | ✅ | Row / GroupRow / CalcRow | Component ラッパーは作らず直接公開 |
| `core/cell/Cell.js` | ✅ | Cell |  |
| `core/column/Column.js` | ✅ | Column |  |
| `core/rendering/renderers/BasicVertical.js` | ✅ | GridView | 描画ベースのため常に仮想化 |
| `core/rendering/renderers/BasicHorizontal.js` | ✅ | GridView |  |
| `core/rendering/renderers/VirtualDomVertical.js` | ✅ | GridView.VisibleRowRange | 累積オフセット＋二分探索 |
| `core/rendering/renderers/VirtualDomHorizontal.js` | ✅ | GridView / GridPainter | 可視列のみ描画（クリップ） |

## モジュール（initOrder 順）

| モジュール | moduleName | initOrder | 状態 | Gridulator | メモ |
|---|---|---|---|---|---|
| Persistence | `persistence` | -10 | ✅ | PersistenceModule | sort/filter/headerFilter/group/page/columns を文字列（JSON）で Save / Restore、起動時は TableOptions.InitialState。保存先はアプリ側 |
| Accessor | `accessor` | 0 | ✅ | MutatorModule.GetAccessedData |  |
| Ajax | `ajax` | 0 | ➖ |  | 移植しない（HttpClient で別設計） |
| Clipboard | `clipboard` | 0 | ✅ | ClipboardModule | コピー/貼り付け（insert/update/replace/range）。Ctrl+C/V |
| ColumnCalcs | `columnCalcs` | 0 | ✅ | ColumnCalcsModule | 表・グループの top/bottom |
| Comms | `comms` | 0 | ➖ |  | 内部用。不要 |
| DataTree | `dataTree` | 0 | ✅ | DataTreeModule | display priority 30。展開/折りたたみ、子の sort/filter、addTreeChild、子の削除。未: dataTreeSelectPropagate, dataTreeChildColumnCalcs, 独自の展開アイコン |
| Download | `download` | 0 | 🟨 | ExportModule | CSV / JSON 文字列のみ。xlsx/pdf なし |
| Edit | `edit` | 0 | ✅ | EditModule | input/number/textarea/list/tickCross 等。各プラットフォームでエディタ表示。項目の型に変換できない値（int に "abc" など）は確定を拒否し、エラー "type" で ValidationFailed（上流は型がないので C# 独自。ValidationMode に関係なくエディタを開いたまま） |
| Export | `export` | 0 | 🟨 | ExportModule |  |
| Filter | `filter` | 0 | ✅ | FilterModule | ヘッダフィルタ（テキスト/リスト/tickCross） |
| Format | `format` | 0 | ✅ | FormatModule | HTML 系は CellContent に置換 |
| FrozenColumns | `frozenColumns` | 0 | ✅ | ColumnManager / GridView | 左右凍結 |
| FrozenRows | `frozenRows` | 0 | ⬜ |  | 未着手 |
| GroupRows | `groupRows` | 0 | ✅ | GroupRowsModule | 複数段、開閉、グループ計算行 |
| History | `history` | 0 | ✅ | HistoryModule | cellEdit/rowAdd/rowDelete。Ctrl+Z/Y |
| HtmlTableImport | `htmlTableImport` | 0 | ➖ |  | 移植しない |
| Import | `import` | 0 | ⬜ |  | 未着手（ClipboardModule.ParseTable で一部代替） |
| Interaction | `interaction` | 0 | 🟨 | GridController | cellClick/cellDblClick/headerClick イベント |
| Keybindings | `keybindings` | 0 | ✅ | GridController.KeyDown | デスクトップ向けに拡張 |
| Layout | `layout` | 0 | ✅ | ColumnLayout | fitData 系 / fitColumns |
| Localize | `localize` | 0 | 🟨 | LocalizeModule | default / ja のみ |
| Menu | `menu` | 0 | ⬜ |  | 未着手 |
| MoveColumns | `moveColumn` | 0 | ✅ | GridController | ヘッダのドラッグ |
| MoveRows | `moveRow` | 0 | ⬜ |  | 未着手 |
| Mutator | `mutator` | 0 | ✅ | MutatorModule |  |
| Page | `page` | 0 | ✅ | PageModule | ローカルのみ。カウンタ rows/pages |
| Popup | `popup` | 0 | ⬜ |  | 未着手（Menu/Tooltip の前提） |
| Print | `print` | 0 | ➖ |  | 移植しない |
| ReactiveData | `reactiveData` | 0 | ✅ | ReactiveDataModule (internal) | 配列の差し替えではなく INotifyCollectionChanged / IBindingList / INotifyPropertyChanged を購読。既定 true（上流 false）。グリッドでの行追加・削除・編集を通知付きコレクションへ書き戻す（上流は行の追加・削除を書き戻さない）。構造変更は UI スレッドのみ（他スレッドは例外）、項目のプロパティ変更は UI スレッドへ送ってまとめる。データツリーの子配列の監視（watchTreeChildren）は未移植。各コントロールの ItemsSource（WPF/Avalonia）/ DataSource（WinForms） |
| ResizeColumns | `resizeColumns` | 0 | ✅ | GridController | ドラッグ、ダブルクリックで自動幅 |
| ResizeRows | `resizeRows` | 0 | ⬜ |  |  |
| ResizeTable | `resizeTable` | 0 | ✅ | 各 GridControl | サイズ変更で再レイアウト |
| ResponsiveLayout | `responsiveLayout` | 0 | ⬜ |  |  |
| SelectRow | `selectRow` | 0 | ✅ | SelectRowModule | click/drag モード、rowSelection 列 |
| Sort | `sort` | 0 | ✅ | SortModule | 9 種、複数列、tristate |
| Spreadsheet | `spreadsheet` | 0 | ⬜ |  |  |
| Tooltip | `tooltip` | 0 | ✅ | GridView.GetTooltip + 各プラットフォームの標準ツールチップ | セル（関数 / `ColumnDefinition.ValueTooltip`=true 相当）、ヘッダ、ページボタン |
| Validate | `validate` | 0 | ✅ | ValidateModule | blocking/highlight/manual |
| SelectRange | `selectRange` | 1 | ⬜ |  | 未着手 |

## 移植しない／置き換えるもの

- `HtmlTableImport`, `Print`: HTML 前提。必要なら .NET 向けに別設計。
- `Ajax`: `HttpClient` ベースのデータローダとして再設計。
- HTML 文字列を返す formatter: `CellContent`（描画用の記述）に置き換え。
