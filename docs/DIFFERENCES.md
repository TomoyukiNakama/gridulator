# Tabulator との違い

Gridulator は Tabulator（基準: `6a77caf`, v6.7.1）を C# に移したものです。
この文書は、上流の Tabulator と動きや作りが違う所をまとめたものです。
移植の進み具合は [PORTING.md](PORTING.md) を見てください。

違いは次の 4 種類に分けています。

1. [仕組みの置き換え](#1-仕組みの置き換え): JavaScript と HTML の仕組みを .NET のものに置き換えた所
2. [動きを変えた所](#2-動きを変えた所): 同じ機能で、Gridulator の動きが上流と違う所
3. [Gridulator にだけある機能](#3-gridulator-にだけある機能)
4. [まだ移植していない機能](#4-まだ移植していない機能)

最後に、[上流と違うと誤解しやすいが、同じ動きの所](#5-上流と同じ動きの所誤解しやすいもの)も載せています。

## 1. 仕組みの置き換え

| 上流 | Gridulator |
|---|---|
| DOM の要素を作って表を組み立てる | 自分で描く（owner-draw）。常に見えている行だけを描く |
| オプションのオブジェクト | 型付きのクラス（`TableOptions`、`ColumnDefinition`）。名前の文字列（`Sorter = "number"`）と関数の両方を受ける |
| 行のデータ（JS のオブジェクト） | `IDictionary<string, object?>` と、任意のクラス（POCO）の両方 |
| HTML を返す formatter | 描く内容を表す `CellContent`。HTML は使えない |
| CSS のクラスとテーマ | `GridTheme`（色・フォント・余白） |
| Promise | `Task` / `ValueTask` |
| `RowComponent` などのラッパー | `Row`、`Cell`、`Column` を直接公開する |
| メニュー | 各 UI のネイティブメニュー（WinForms `ContextMenuStrip`、WPF/Avalonia `ContextMenu`）。項目の名前は HTML ではなく文字 |
| ポップアップの中身（HTML か要素） | 文字列か、関数が返す各 UI のコントロール（WinForms `Control`、WPF `UIElement`、Avalonia `Control`） |
| `locale: true`（ブラウザーの言語） | `Locale = TableOptions.SystemLocale`（`"system"`）。OS の表示言語（`CultureInfo.CurrentUICulture`）を使う。`Locale` は文字列なので `true` の代わりに決まった値にした |
| 配列を見張る reactiveData | `INotifyCollectionChanged`、`IBindingList`、`INotifyPropertyChanged` を購読する |
| ブラウザーの日付・時刻の入力（`date`、`time`、`datetime` エディタ） | 各 UI の部品。WinForms は `DateTimePicker`（時刻は ↑↓ のボタン付き）。WPF は `DatePicker`、Avalonia は `CalendarDatePicker`。WPF と Avalonia の時刻は `HH:mm` を打つ入力欄で、`datetime` は日付の部品と時刻の入力欄を横に並べる。日付は OS の地域の形式で出る（ブラウザーも同じ） |
| `star`・`progress` エディタ（セルの中の SVG と div） | Core の `GridPainter` が描き、`GridController` がマウスとキーを受ける。3 つの UI で同じ動き |
| `range` エディタ（ブラウザーの `input type="range"`） | 各 UI のスライダー（WinForms `TrackBar`、WPF/Avalonia `Slider`）。`TrackBar` は整数だけなので、`min` からの刻みの数で持つ |
| fitDataTable で表の要素が縮む | コントロールは自分で大きさを変えられないので、求める幅として返す（WPF/Avalonia: Measure、WinForms: `GetPreferredSize` と `AutoSize`） |

## 2. 動きを変えた所

### 型があることによる違い

上流の JavaScript には型がありません。C# では項目に型があるため、次のように決めました。

- **並べ替え:** `Sorter` を指定しないとき、`DateTime`/`DateTimeOffset` の列は日時として、`TimeSpan` の列は数として並べ替える（上流は JS の Date を文字列として扱う）。
- **編集:** 項目の型に変換できない値（`int` の項目に "abc" など）は確定しない。エディタを開いたまま、エラー `"type"` で `ValidationFailed` を起こす。`ValidationMode` に関係なく同じ。
- **貼り付け:** 項目の型に変換できない値は、そのセルだけ飛ばす。
- **`"in"`（絞り込みと入力チェック）:** 数どうしは、.NET の型（`int`、`double`、`decimal` など）が違っても値で比べる（JavaScript の数は 1 種類なので、上流でも同じ値なら合う）。文字と数は上流と同じく別物。
- **AutoColumns:** 日時の列は `yyyy-MM-dd`（時刻があれば `yyyy-MM-dd HH:mm:ss`）で表示する。クリップボードと書き出しは元の値のまま。
- **`date`・`time`・`datetime` エディタ:** 値が `DateTime`、`DateTimeOffset`、`TimeSpan`（.NET では `DateOnly`、`TimeOnly` も）なら、その型のまま入れる。`date` は時刻を、`time` は日付を、元の値のまま残す（上流は文字か、`format: true` のときの luxon の DateTime）。
- **tickCross の tristate:** C# に `undefined` がないので、`null` は常に「空」の状態として扱う。

### 操作の違い

- **キーボードと固定した行:** 上流では固定した行にキーボードで移れない。Gridulator では矢印キーや Tab で移れる。
- **固定した行からの範囲操作:** "range" の貼り付けと Shift+クリックの範囲選択は、矢印キーと同じ順（固定した行 → スクロールする行）でたどる。上流では固定した行から始められない。
- **ヘッダフィルタの Esc:** 文字・リスト・tickCross のヘッダフィルタで Esc を押すと、開いたときの値に戻す（上流は何もしない）。
- **メニューとポップアップ:**
  - 1 回の操作で開くのは 1 つだけ。セルの設定が行の設定より、メニューがポップアップより先（上流はセルのメニューと行のポップアップが同時に開くことがある）。
  - クリックでメニューやポップアップを開いたときは、編集を始めない。
  - 開く前に、開いているエディタを確定する。検証で確定できなければ開かない。
  - `DblClickPopup` はダブルクリックで開く（上流はクリックで開く誤りがある）。
- **クリックのイベント:** エディタを開くクリックでも `CellClick` と `RowClick` は起きる。
- **`EditTrigger.Focus`:** クリック、Tab/Shift+Tab、`FocusedCell` の設定で編集を始める。矢印キー・Page Up/Down・Home/End でセルを移っても編集しない（上流ではこれらのキーはフォーカスを動かさない）。マウスでは離したときに開く（上流は押したとき）。tickCross のセルはフォーカスが移っても切り替えない。
- **エディタの上のダブルクリック:** `CellDoubleClick` と `RowDoubleClick` は起きるが、ダブルクリックのメニューとポップアップは開かない（上流は開く）。
- **`date`・`time`・`datetime` エディタの ↑↓:** 時刻の入力欄では、カーソルが `:` より前なら時、後なら分を 1 つ増減する。日付の部品では日を 1 日増減する（ブラウザーは年・月・日のうちカーソルのある所を増減する）。`datetime` では Tab で日付から時刻に移り、時刻で Tab を押すと次のセルに移る。
- **`progress` エディタのドラッグ:** セルのどこを押しても、棒の端がそこに動いてドラッグが始まる（上流は右端の 5px のつまみからだけ）。
- **`star` エディタの ←→:** 0 から星の数までで止まる（上流は値が範囲の外に出続け、見た目だけ端で止まる）。
- **`star` エディタの Tab:** 値を確定して次のセルに移る（上流はフォーカスが外れて取り消しになる）。
- **`star` エディタのマウス:** セルの外にマウスが出ると、今の値の星に戻す（上流は最後に乗せた星のまま）。
- **時刻の秒:** エディタは分までを出す。分が変わっていなければ、秒は元の値のまま残す。
- **tickCross の編集:** エディタを出さないので、上流の「エディタの中で Enter を押す」ときの癖は移していない。Enter と F2 も、クリックと同じように値を 1 つ進める。

### データとイベントの違い

- **履歴:** `History.Changed` は記録、Undo、Redo、Clear のたびに起きる（上流は Undo と Redo のときだけ）。
- **行の取得:** `GetRow(null)` は `null` を返す（上流は `false`）。
- **`AddData`（先頭に追加）:** 戻り値を入力した順に返す。上流は逆の順で返すが、呼び出し元の配列も逆にする。C# では呼び出し元の配列を変えない。
- **ReactiveData:**
  - 既定でオン（上流はオフ）。
  - グリッドでの行の追加と削除を、元のコレクションにも反映する（上流は反映しない）。
  - コレクションの構造は UI スレッドからしか変えられない（ほかのスレッドからだと例外）。
  - `ClearData` と `"replace"` の貼り付けは、表が変えられるコレクション（読み取り専用でない `ObservableCollection`、`BindingList`、`BindingSource`、`DataView`）なら、その中身を空にする・入れ替える。追いかけるのは同じコレクションのまま（上流は新しい配列に切り替える）。それ以外のデータでは上流と同じく切り替える。
  - `SetData`・`ReplaceData` などで表が別のデータに切り替わると、コントロールの `ItemsSource`（WPF/Avalonia は `SetCurrentValue` なのでバインディングは残る）と `DataSource` もそのデータに変わる。`ItemsSource`/`DataSource` を使っていないときは変えない。
- **クリップボードに入れる列:** 上流の `clipboard` 列オプションの代わりに、`Download != false` で表示中の列を使う。`Download = true` でも、隠した列は入れない。
- **書き出しの見出し:** `TitleDownload` は CSV の見出しにだけ効く。上流の JSON も実際には常に field 名を使う。

### 存在しない名前

- 設定に書いた名前（`Formatter`、`Sorter`、`Editor`、`HeaderFilter`、`HeaderFilterFunc`、`Validators`、`TopCalc`/`BottomCalc`、`TopCalcFormatter`/`BottomCalcFormatter`、`PaginationCounter`、`InitialFilter` の比べ方）が存在しないときは、上流と同じく例外にせず、上流と同じ既定に戻す（書式は plaintext、並べ替えはデータから選ぶ、編集できない、ヘッダフィルタなし、ヘッダフィルタの比べ方は既定、その検証・集計・条件は使わない、件数は出さない）。
- 上流の `console.warn` の代わりに `Trace.TraceWarning` で警告を書く。列を作るとき（`PaginationCounter` は表を作るとき）に 1 回だけ。関数（`FormatterFunction` など）があって名前を使わないときは書かない。
- メソッドの引数の名前（`SetFilter`、`AddFilter`、`SearchRows` の比べ方）は `ArgumentException`（上流は警告して無視）。コードの書き間違いはその場で分かるようにする。
- `Editor` と `HeaderFilter` は上流の名前に加えて、古い `"select"` と `"autocomplete"` も受ける（`"list"` と同じ）。

### 表示とレイアウトの違い

- **利用者が変えた列の幅:** FitDataFill と FitDataTable で利用者が変えた幅は、表の幅が変わっても戻さない（上流は表の幅が変わるたびに戻す）。
- **FitDataTable で幅を広げたとき:** コントロールを列より広く置いたときは、縦のスクロールバーがコントロールの右端に出る。
- **見出しのメニューボタン:** `HeaderMenu` と `HeaderPopup` の両方がある列では、ボタンを 1 つだけ描き、メニューを開く。
- **`RowHeight` を決めたときの画像:** セルに入らない画像は、縦横の比を保って縮める（上流ははみ出した分を切る）。
- **行の高さを測る時:** 行が変わったとき（並べ替え、絞り込み、データの変更、列の幅の変更）に、伸びる列（`textarea`、複数行の `json`、`image`、`FormatterFunction` の列）を全部の行で測る。上流は描いた行から測る。伸びる列がない表では測らない。
- **セルの縦の位置:** `VertAlign` の既定は `Middle`。上流は `vertAlign` を書かないと上に寄る。高くなった行で、ほかのセルの文字が上流は上、Gridulator は真ん中に出る。
- **画像の `width`/`height`:** 数（ピクセル）だけ。上流は CSS の文字（`"50%"`、`"3em"` など）も受ける。
- **読めない画像:** 上流はブラウザーの壊れた画像の印を出す。Gridulator はパスや URL の文字を灰色で出す。
- **画像の読み直し:** 画像は表ごとに 1 回だけ読む（ブラウザーのキャッシュに当たる）。相対パスは今のフォルダーから（上流はページの URL から）。

## 3. Gridulator にだけある機能

- **位置からの取得:** `GridControl.GetCellAt`、`GetRowAt`、`GetColumnAt`（マウスの下のセル・行・列）
- **フォーカスのあるセル:** `GridControl.FocusedCell`（読み書きできる）と `GridTable.FocusedCellChanged`
- **列のイベント:** `GridTable.ColumnAdded`、`GridTable.ColumnDeleted`
- **キーボードでメニューを開く:** Shift+F10 かアプリケーションキーで、フォーカスのあるセルのメニューを開く
- **グループ化をやめる:** `GroupRowsModule.SetGroupBy()`（引数なし）
- **ページサイズの選択欄の `0`:** 一覧に 0 を入れると「All」（すべての行）になる。空の一覧は、上流の `true`（今の行数の 1〜4 倍）と同じ

## 4. まだ移植していない機能

### モジュールごと

- **未着手:** MoveRows（行のドラッグ移動）、ResizeRows、ResponsiveLayout、Spreadsheet、SelectRange（セルの範囲選択）、Import
- **移植しない:** Ajax（`HttpClient` を使う別の設計にする予定）、HtmlTableImport、Print、Comms（上流の内部用）
- **一部だけ:**
  - Download: CSV と JSON の文字列だけ（xlsx と pdf はない）
  - Localize: `default` と `ja` だけ
  - DataLoader: ローカルのデータだけ（Ajax なし）

### 機能ごと

- **イベント:** セル・見出しにマウスが乗ったときのイベント、`headerContext`/`headerDblClick` のイベント、グループのイベント、タッチ（tap、tapHold）、`pageSizeChanged`
- **ページ分け:** `paginationAddRow`
- **書き出し:** `download` の関数形。計算の行（上流は既定で CSV・JSON・クリップボードに生の値で入れる。Gridulator は入れない）
- **ポップアップ:** コードから開く（`component.popup()`）、表示する位置の指定、`onRendered`
- **メニューの項目:** アイコン、チェック、ショートカットの表示
- **データツリー:** `dataTreeSelectPropagate`、`dataTreeChildColumnCalcs`、独自の展開アイコン

## 5. 上流と同じ動きの所（誤解しやすいもの）

次の動きは上流と同じです。不具合に見えることがありますが、上流に合わせています。

- **並べ替え・絞り込みとページ:** 並べ替えや絞り込みをしても、今のページのまま。ページの数が減って今のページがなくなったときは、最後のページを出す。`PageLoaded` は起きない。
- **1 ページ目に戻るとき:**
  - `SetPageSize` では 1 ページ目に戻り、`PageLoaded` が起きる。
  - `SetData`、`ClearData`、`SetGroupBy` では 1 ページ目に戻るが、`PageLoaded` は起きない。
  - `ReplaceData` ではページとスクロールの位置を保つ。
- **FitDataStretch:** 利用者が列の幅を変えた後、次のレイアウトで最後の列をまた伸ばす。隙間がなければデータの幅に戻す。
- **列の境目のダブルクリック:** `Width`（ピクセルでも割合でも）と `MaxInitialWidth` を無視して、データの幅に合わせる。
- **列の幅の測り方:** 計算の行（太字）と固定した行も測る。
- **貼り付け:**
  - `"insert"` は `AddRowPos` の位置に追加する。
  - `"update"` で見つからない行は追加する。
  - 行ごとに貼り付ける動作で値が 1 つだけのときは、何もしない。
- **固定した行と絞り込み:** 固定した行は、絞り込みで隠れる行でも出したまま。ページ分けとグループ化では数えない。計算の行には含める。
- **`star`・`progress` エディタの取り消し:** ほかのセルのクリック、表の外へのフォーカスの移動、↑↓ キーでは、値を確定せずに取り消す（上流の blur と同じ）。テキストの入力欄のエディタは、同じ操作で確定する。
- **`star` エディタの星の横のクリック:** 0 で確定する。
- **`date` エディタの `min`/`max`:** `date` だけで効く。`time` と `datetime` では効かない。
- **`format` のない `date` エディタ:** 値が `yyyy-MM-dd`（`time` は `HH:mm`、`datetime` は `yyyy-MM-ddTHH:mm`）でない文字なら、空の状態で開く。確定した値もその形の文字になる。
- **`date`・`time`・`datetime` エディタの ↑↓:** 既定（`verticalNavigation` が `"editor"`）では値を変え、上下のセルには移らない。`"table"` にすると上下のセルに移る。
- **`"float"` の入力チェック:** 小数部分がある数だけを通し、整数（`5`）は通さない。小数と整数の両方を通すのは `"numeric"`。
- **`"in"` の入力チェック:** `"in:1|2"` の候補は文字なので、数の値（数値のエディタで入れた `1`）は通らない。
- **`"in"` の絞り込みに配列でないもの:** どの行も通さず、警告を書く（Gridulator は絞り込みを決めたときに 1 回、上流は行ごと）。
- **データツリーの空の子の配列:** 空のコレクションでも子があるものとして、開くボタンを出す。子の行を全部消すと、子のプロパティを消す（`null` にする）。
- **データツリーとすべて選ぶ:** `SelectAll`（Ctrl+A、見出しのチェックボックス）は、いちばん上の段の行だけを選ぶ。
- **見出しのチェックボックス:** 1 行でも選択していれば解除し、1 行も選択していなければ全部選ぶ。
- **行の高さ:** `RowHeight` を書かないと、折り返した文字（`textarea`、複数行の `json`）や画像に合わせて、その行だけ高くなる（上流の `normalizeHeight`）。`RowHeight` を書くと、どの行もその高さ。
- **データツリーの子の一覧:** 子のコレクションが変わったとき、上流は子の行をすべて作り直す。Gridulator は残った子の行を使い回し、開閉の状態と選択を保つ。.NET では配列への追加を知る方法がないので、追うのは `ObservableCollection` と `BindingList`（上流は配列の push などを置き換えて追う）。
- **計算の行の既定:** 既定の `ColumnCalcsMode.Group`（上流の `columnCalcs: true`）では、グループ化している間は表全体の計算の行を隠し、グループごとの計算の行だけを出す。グループ化を解除すると戻る。グループ化中も表全体の計算の行を出すには `ColumnCalcsMode.Both`。
- **計算の行の表示:** 列の `Formatter` は使わない。`TopCalcFormatter`/`BottomCalcFormatter` がなければ値をそのまま文字にする。
- **編集できるセルのダブルクリック:** 1 回目のクリックでエディタが開いても、`CellDoubleClick` と `RowDoubleClick` が起きる（上流では dblclick がエディタからセルに伝わる）。
- **`EditTrigger.Focus` と `Click` の違い:** `Focus` はフォーカスが移ったとき（Tab など）にも編集を始め、`Click` はクリックのときだけ。
