# 移植状況

基準: Tabulator `6a77caf` (v6.7.1)。状態: ⬜ 未着手 / 🟨 一部 / ✅ 完了 / ➖ 移植しない

上流と動きが違う所の一覧は [DIFFERENCES.md](DIFFERENCES.md) にまとめている。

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
| FrozenRows | `frozenRows` | 0 | ✅ | FrozenRowsModule / GridView / GridPainter | `FrozenRows`（数）・`FrozenRowsValues`+`FrozenRowsField`（配列）・`FrozenRowsFunction`（関数）、`Row.Freeze/Unfreeze/IsFrozen`。表示パイプライン優先度 10 で除外。見出し・上の集計行の下に描画、縦は固定・横は列と一緒。上流と違い矢印キーで固定行と本体の間を移動できる |
| GroupRows | `groupRows` | 0 | ✅ | GroupRowsModule | 複数段、開閉、グループ計算行 |
| History | `history` | 0 | ✅ | HistoryModule | cellEdit/rowAdd/rowDelete。Ctrl+Z/Y |
| HtmlTableImport | `htmlTableImport` | 0 | ➖ |  | 移植しない |
| Import | `import` | 0 | ⬜ |  | 未着手（ClipboardModule.ParseTable で一部代替） |
| Interaction | `interaction` | 0 | 🟨 | GridController | cellClick/cellDblClick/headerClick イベント |
| Keybindings | `keybindings` | 0 | ✅ | GridController.KeyDown | デスクトップ向けに拡張 |
| Layout | `layout` | 0 | ✅ | ColumnLayout | fitData 系 / fitColumns |
| Localize | `localize` | 0 | 🟨 | LocalizeModule | default / ja のみ |
| Menu | `menu` | 0 | ✅ | MenuModule (internal) / GridMenuItem / GridController | row/cell/header/group の Context・Click・DblClick メニューと headerMenu（見出しの左に ⋮ ボタンを GridPainter で描画、HeaderMenuIcon）。リストと関数形式（`*Function`、関数優先）。項目は label/LabelFunction・action・disabled/DisabledFunction・separator・submenu。MenuOpened/MenuClosed。表示は IGridHost.ShowMenu でネイティブメニュー（ContextMenuStrip / WPF ContextMenu / Avalonia ContextMenu）。差: 1 操作で開くのは 1 つ（セル→行、メニュー→ポップアップの順）、クリックのメニューを開いたら編集を始めない、Shift+F10/Apps キーで焦点セルのメニュー（上流なし）、label は HTML ではなく文字。未移植: tapHold、menuContainer（ネイティブメニューのため不要） |
| MoveColumns | `moveColumn` | 0 | ✅ | GridController | ヘッダのドラッグ |
| MoveRows | `moveRow` | 0 | ⬜ |  | 未着手 |
| Mutator | `mutator` | 0 | ✅ | MutatorModule |  |
| Page | `page` | 0 | ✅ | PageModule | ローカルのみ。カウンタ rows/pages |
| Popup | `popup` | 0 | ✅ | PopupModule (internal) / GridController | row/cell/header/group の Context・Click・DblClick ポップアップと headerPopup（HeaderPopupIcon）。内容は HTML ではなく文字（固定の string または関数）か、関数が返す各 UI のコントロール（WinForms Control / WPF UIElement / Avalonia Control）。IGridHost.ShowPopup で light-dismiss のポップアップ。PopupOpened/PopupClosed。差: dblClickPopup はダブルクリックで開く（上流は cell-click に登録している誤り）。未移植: component.popup()（コードから開く）、表示位置の指定、onRendered、tapHold |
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

## 上流との差・Gridulator 独自の動き（不具合修正で決めたもの）

- **Sort**: `Sorter` 未指定のとき `DateTime`/`DateTimeOffset` は "datetime"、`TimeSpan` は "number" と推測する。"number" sorter は日時をエポックミリ秒、`TimeSpan` を総ミリ秒で比べる。AutoColumns も同じ sorter を付ける（上流は JS Date を "string"）。Luxon → .NET の日時書式の変換で、引用符・エスケープの中の文字は変えない。
- **Edit**: 項目の型に変換できない値（int に "abc" など）は確定を拒否し、エラー "type" で `ValidationFailed`（`ValidationMode` に関係なくエディタを開いたまま。上流は型がない）。tickCross の `trueValue`/`falseValue` は上流 `tickCross.js` と同じ。`tristate` はクリック／Space 1 回を上流の change 1 回とみなし、チェックあり → なし → `indeterminateValue`（既定 null）→ あり と回る。null・""・`indeterminateValue` は空から始まる（C# に undefined がないので null は常に空）。上流の「エディタ内で Enter」（チェックありが空になる等）の癖は移さない（Gridulator はエディタを出さず、Enter/F2 も 1 回分進める）。
- **Clipboard**: 貼り付けで値を項目の型に変換できないときは、そのセル／項目を飛ばす（range/update: 変えない、insert/replace: 新しいオブジェクトの初期値）。項目の setter の例外は呼び出し元へ。行単位の貼り付けも引用符を読む（上流は \n/\t で分けるだけだが、上流のコピーは引用符を付けない）。1 セルの Ctrl+C でも `Copied`。行単位の動作で値が 1 つだけなら何もしない（上流と同じ）。
- **Filter**: `SetFilter`/`AddFilter` は状態を変える前に種類を確かめる。`DataFiltered` は絞り込みの段が動くたびに起きる（上流と同じ）。ヘッダフィルタの文字入力で Esc を押すと、開いたときの値に戻す（上流の cancel は何もしない）。tickCross のヘッダフィルタは ✔/✘ で表示。
- **Validate**: `Cell.ClearValidation` は `ValidateModule.ClearValidation(cell)` と同じ。
- **History**: Undo は再生の前に位置を更新する（データのイベントの中で件数が正しい）。`History.Changed` は記録・Undo・Redo・Clear で起きる（上流は historyUndo/historyRedo だけ）。
- **Rows**: `GetRows(All)` はコピーを返す（上流も新しい配列）。`GetRow(null)` は null（上流は false）。`AddData(top)` は表を入力順に保ち、戻り値も入力順（上流は逆順で返すが、呼び出し元の配列も逆にするので対応は保たれる。C# は呼び出し元を変えない）。
- **DataTree**: 子の項目を作り直すときは宣言型のコレクション（`T[]`、インターフェースは `List<T>`、それ以外は具象型）。
- **SelectRow**: 見出しのチェックボックスは 1 行でも選択があれば解除、なければ全選択（上流と同じ）。
- **Download**: `ToJson` は CSV と同じ列（上流 `Export.columnVisCheck`）。`ColumnDefinition.Download` は `bool?`: null = 表示中かつ field あり、true = 隠していても書き出す（field がなくても CSV は空の値、JSON はキーなし）、false = 書き出さない。関数形（`download: function`）は未移植。`TitleDownload` は CSV の見出しだけに効く（上流 json は `getTitleDownload()` を見るが Column.titleDownload が定義から設定されないので常に field）。クリップボードは上流の `clipboard` 列オプションの代わりに `Download != false` と表示中の列を使う（true でも隠した列は入れない）。
- **Persistence**: 今の表示状態を保存する（上流 `column.visible`）。未確定の幅（0）は保存しない。
- **Column.Show**: 幅のない列は次のレイアウトで幅を決める（上流 `reinitializeWidth`）。
- **ReactiveData**: UI スレッド以外からの変更の例外メッセージは英語（ほかの例外と同じ）。
- **WPF**: エディタは Measure と Arrange で同じ大きさで測る（違うとレイアウトが止まらなくなった）。
- **Data API**: `updateOrAddData` → `GridTable.UpdateOrAddData`（新しい行は `CreateDataObject` で作り、`AddRowPos` に 1 行ずつ追加）。`replaceData` → `GridTable.ReplaceData`（スクロールとページを保つ、autoColumns なし）。`SetData`/`ClearData` は上流どおりスクロールを左上、ページを 1 に戻す（最初の読み込みは `PaginationInitialPage` を保つ）。
- **Clipboard（上流に合わせた）**: insert は `AddRowPos` に従う（上流 `addData(data)`）。update は `updateOrAddData`（見つからない行は追加）。`clipboardPasteError` → `ClipboardModule.PasteError`。
- **Interaction**: rowClick/rowDblClick/rowContext/cellContext/rowMouseEnter/rowMouseLeave → `RowClick`/`RowDoubleClick`/`RowContextMenu`/`CellContextMenu`/`RowMouseEnter`/`RowMouseLeave`（GridController から 3 UI 共通）。差: エディタを開くクリックでも CellClick/RowClick は起きる。未実装: セル・見出しのマウスオーバー、headerContext/headerDblClick、group* イベント、tap（メニューとポップアップは Menu/Popup で開ける。Shift+F10/アプリケーションキーでセルのメニューも開く）。
- **Gridulator 独自の API**: `GridControl.GetCellAt/GetRowAt/GetColumnAt`、`GridTable.FocusedCellChanged` と `GridControl.FocusedCell`（get/set）、`GridTable.ColumnAdded/ColumnDeleted`（上流にない）。
- **Layout**: fitDataTable は最後の列で表を終え、列の幅の合計を求める幅にする（WPF/Avalonia: Measure、WinForms: `GetPreferredSize` + `AutoSize`）。割合の幅はスクロールバーを含むコントロールの幅が基準（fitColumns は除いた幅）。fitDataFill/fitDataTable は幅が変わると割合の幅を再計算。差: 利用者が変えた幅は表の幅の変更で戻さない。fitDataStretch は利用者が幅を変えた後、次のレイアウトで最後の列を伸ばす／隙間がなければデータの幅に戻す（上流と同じ）。
- **Page**: `PaginationSizeSelector`（Core で描く一覧。0 = All、空 = 1〜4 倍）。`SetPageSize` → 1 ページ目 + `PageLoaded`。`SetData`・`SetGroupBy` → 1 ページ目（`PageLoaded` なし）。並べ替え・絞り込みは今のページのまま（上流どおり）。未移植: `pageSizeChanged` イベント、`paginationAddRow`。
- **GroupRows**: 列グループの見出しは `HeaderHozAlign` に従う（既定は左。上流 `_buildGroupHeader`）。`SetGroupBy()`（引数なし）でグループ化をやめる。表の集計行は `RefreshData` のたびに `ColumnCalcs` とグループ化の有無から作り直すので、上流の `reinitializeCalcs`（`columnCalcs: true` で解除時に表の集計行を戻す）と同じ結果になる。対応: `ColumnCalcsMode.Group` = 上流 `true`、`Both` = `"both"`、`Table` = `"table"`。差: 既定は `Both`（上流の既定 `true` はグループ化中に表の集計行を消す）。上流の `"group"`（グループ化していなくても表の集計行を出さない）に当たる値はない。
- **HeaderFilter**: 文字・リスト・tickCross のヘッダフィルタで Esc を押すと、開いたときの値に戻す（Gridulator 独自。上流の cancel は何もしない）。
- **AutoColumns（Gridulator 独自）**: `DateTime`/`DateTimeOffset` の列は `yyyy-MM-dd`（時刻があれば `yyyy-MM-dd HH:mm:ss`）で表示。クリップボードと書き出しは元の値。
- **FrozenRows と範囲**: 矢印キー・"range" 貼り付け・Shift+クリック（`SelectableRowsRangeMode = "click"`）は同じ行の順番（固定行 → 表示行。`FrozenRowsModule.RowsInNavigationOrder`）。上流: range 貼り付けは SelectRange の activeRange（表示行だけ）から始まり `activeRows` を進むので固定行からは始められない。Shift+クリックは `getDisplayRowIndex` が固定行で false（slice で 0 扱い）なので、先頭の表示行からになり固定行は入らない。
- **ResizeColumns**: ハンドルのダブルクリックは上流どおり `reinitializeWidth(true)`。`Width`（px・%）と `MaxInitialWidth` を無視してデータに合わせ、固定幅にする（以前は `Width` に戻していた）。幅が変わったときだけ `ColumnResized`。
- **列幅の測定（fitData 系）**: 上流 `fitToData` は `column.cells` を測り、計算行のセル（`ColumnCalcs.generateRow` が push する）と固定行も入る。計算行は太字（`.tabulator-calcs`）で測る（以前は通常の太さで測り、FitDataTable で Salary の合計が切れていた）。固定行も測る。

## 移植しない／置き換えるもの

- `HtmlTableImport`, `Print`: HTML 前提。必要なら .NET 向けに別設計。
- `Ajax`: `HttpClient` ベースのデータローダとして再設計。
- HTML 文字列を返す formatter: `CellContent`（描画用の記述）に置き換え。
