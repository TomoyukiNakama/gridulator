# クリック等のイベント

## できること

- セルのクリックとダブルクリック、見出しのクリックを、イベントで受け取れます。
- リンクの書式（`link`）のセルがクリックされたことを受け取れます。URL を開くかどうかは、アプリで決めます。
- 並べ替え、絞り込み、編集、行の追加や削除なども、イベントで受け取れます。

イベントは 2 か所にあります。

- **表（`GridTable`）のイベント**: WinForms、WPF、Avalonia のどれでも同じです。`Load` が返す `GridTable`（またはコントロールの `Table`）に登録します。
- **コントロール（`GridControl`）のイベント**: `LinkClicked` だけです。UI ごとに書き方が少し違います。

## 最小のコード

セルと見出しのクリックを受け取ります。
`table` は、コントロールの `Load` が返した `GridTable` です。

[!code-csharp[](../../../samples/Docs/En/Shared/Features/EventsExamples.cs#click)]

`Status` は、例のクラスの文字のプロパティです。自分の画面のラベルなどに置き換えてください。

## 結果の画像

クリックのイベントは、マウスの操作でしか起きないので、このページの例では画像と出力を作っていません。
リンクのセルの画像は、下の「[リンクのクリック](#リンクのクリック)」にあります。

## よく使う設定

### クリックのイベント

| イベント | 起きるとき | 引数 |
|---|---|---|
| `CellClick` | セルの上でマウスの左ボタンを押して、同じセルの上で離したとき | `e.Cell`（セル）、`e.Modifiers`（押していた Shift、Ctrl、Alt キー） |
| `CellDoubleClick` | セルをダブルクリックしたとき（2 回目に押したとき） | `CellClick` と同じ |
| `HeaderClick` | 見出しの上でマウスの左ボタンを押して、同じ見出しの上で離したとき | `e.Column`（列） |

`e.Modifiers` は `KeyModifiers` の組み合わせです。`(e.Modifiers & KeyModifiers.Control) != 0` のように調べます。

起きる順と、起きないときです。

- ダブルクリックでは、1 回目のクリックで `CellClick`、2 回目で `CellDoubleClick` が起きます。
- 編集できるセルをクリックすると、`CellClick` の後に編集が始まります。
  このとき 2 回目のクリックはエディタに届くので、`CellDoubleClick` は起きません。
  `TableOptions.EditTriggerEvent` を `EditTrigger.DoubleClick` にすると起きます（[編集](editing.md)）。
- 並べ替えのできる見出しでは、並べ替えた後に `HeaderClick` が起きます。`e.Column.SortDirection` は新しい向きです。
- 見出しの右端（列の幅を変える所）、見出しの下の絞り込みの入力欄、見出しをドラッグして列を動かしたときは、`HeaderClick` は起きません。
- データツリー（子の行を持つ表）の、開閉の印をクリックしたときは、`CellClick` は起きません。
- 編集中の値が入力チェックで止められているとき（[入力チェック](validation.md)）は、ほかのセルをクリックしても `CellClick` は起きません。
  並べ替えのできる見出しをクリックしても、並べ替えも `HeaderClick` も起きません。
- 右ボタンと中ボタンでは、どのイベントも起きません。

**行のクリックのイベントはありません。**
`CellClick` の `e.Cell.Row` で、クリックした行がわかります。行のデータは `e.Cell.Row.Data` です。

次のイベントは**未対応**です。

- 右クリックしたセルを知るイベント（セルごとのコンテキストメニューは作れません）
- マウスがセルや行の上に来たことを知るイベント
- フォーカスのあるセルが変わったことを知るイベント

### リンクのクリック

列の書式を `"link"` にすると、セルの値がリンクとして表示されます。

[!code-csharp[](../../../samples/Docs/En/Shared/Features/EventsExamples.cs#link)]

![コードの列がリンクとして表示された表](../images/features/events-link.png)

| `FormatterParams` の設定 | 意味 |
|---|---|
| `urlPrefix` | URL の前に付ける文字 |
| `url` | URL を決める。文字か、セルから URL を作る関数（`Func<Cell, string>`） |
| `urlField` | URL が入っている項目名 |
| `label` | 表示する文字。文字か関数（`Func<Cell, string>`） |
| `labelField` | 表示する文字が入っている項目名 |

リンクのセルをクリックすると、コントロールの `LinkClicked` イベントが起きます。
引数は URL の文字です。**URL は自動では開きません。**
開くには、イベントの中で自分で開きます。

WinForms:

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.WinForms/Features/LinkClickedExample.cs#linkclicked)]

WPF:

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Wpf/Features/LinkClickedExample.cs#linkclicked)]

Avalonia:

[!code-csharp[](../../../samples/Docs/En/Gridulator.Docs.En.Avalonia/Features/LinkClickedExample.cs#linkclicked)]

`LinkClicked` は、`CellClick` の後に起きます。
リンクの列が編集できるとき（`Editor` があるとき）は、クリックで編集が始まり、`LinkClicked` は起きません。

### そのほかのイベント

表（`GridTable`）のイベントです。どの UI でも同じです。

| イベント | 起きるとき | 説明のページ |
|---|---|---|
| `DataLoaded` | `SetData` でデータを入れ替えたとき。表を作った後に `ItemsSource` や `DataSource` を変えたときも起きます | |
| `DataChanged` | データが変わったとき（入れ替え、行の追加・削除、値の変更、元に戻す） | |
| `RowAdded`、`RowDeleted` | 行を足したとき、消したとき | |
| `RowUpdated` | `row.Update` などで行の値を変えたとき | |
| `CellValueChanged` | セルの値が変わったとき | [編集](editing.md) |
| `CellEdited` | 編集で値が変わったとき | [編集](editing.md) |
| `ValidationFailed` | 入力した値が条件に合わなかったとき | [入力チェック](validation.md) |
| `DataSorted` | 並べ替えたとき | [並べ替え](sorting.md) |
| `DataFiltered` | 絞り込んだとき | [絞り込み](filtering.md) |
| `RowSelectionChanged` | 行の選択が変わったとき | |
| `ColumnResized`、`ColumnMoved`、`ColumnVisibilityChanged` | 列の幅、順、表示が変わったとき | |
| `GroupVisibilityChanged` | グループを開いたとき、閉じたとき | |
| `PageLoaded` | ページを移ったとき | |

`GridTable` の中の機能ごとのイベントです。

| イベント | 起きるとき | 説明のページ |
|---|---|---|
| `table.Edit.CellEditing` | 編集を始めたとき | [編集](editing.md) |
| `table.Edit.CellEditCancelled` | 編集を取り消したとき | [編集](editing.md) |
| `table.History.Changed` | 元に戻したとき、やり直したとき | [元に戻す・やり直し](history.md) |
| `table.Clipboard.Copied` | 行をコピーしたとき。引数はコピーした文字 | |
| `table.Clipboard.Pasted` | 貼り付けたとき。引数は変わった行 | |
| `table.DataTree.RowExpanded`、`RowCollapsed` | データツリーの子の行を開いたとき、閉じたとき | |
| `table.Localize.LocaleChanged` | 表示の言語を変えたとき | |

## 注意点

- 表のイベントは、`Load` で表を作った後に登録します。`Load` をもう一度呼ぶと新しい `GridTable` ができるので、登録し直してください。
- `Load` に渡した `Data` や、`Load` の前に設定した `ItemsSource`、`DataSource` を読み込んだときは、イベントを登録する前なので `DataLoaded` を受け取れません。
- Ctrl+C で、選んだセルを 1 つだけコピーしたときは、`table.Clipboard.Copied` は起きません。行を選んでいるときのコピーでは起きます。
