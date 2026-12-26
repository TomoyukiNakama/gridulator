# クリック等のイベント

## できること

- セルと見出しとグループの見出しの、クリック、ダブルクリック、右クリックと、マウスが乗ったことを、イベントで受け取れます。
- 行のクリックと、マウスが行の上に来たこと・離れたことを、イベントで受け取れます。行ごとに自分のコンテキストメニューを出せます（表にメニューを出させることもできます: [メニューとポップアップ](menus.md)）。
- マウスの位置などの点にある、セル、行、列を調べられます。
- フォーカスのあるセルが変わったことを受け取れます。コードからフォーカスを移せます。
- リンクの書式（`link`）のセルがクリックされたことを受け取れます。URL を開くかどうかは、アプリで決めます。
- 並べ替え、絞り込み、編集、行や列の追加や削除なども、イベントで受け取れます。

イベントは 2 か所にあります。

- **表（`GridTable`）のイベント**: WinForms、WPF、Avalonia のどれでも同じです。`Load` が返す `GridTable`（またはコントロールの `Table`）に登録します。
- **コントロール（`GridControl`）のメンバー**: `LinkClicked` イベント、`FocusedCell` プロパティ、`GetCellAt`・`GetRowAt`・`GetColumnAt` メソッドです。UI ごとに書き方が少し違います。

## 最小のコード

セルと見出しのクリックを受け取ります。
`table` は、コントロールの `Load` が返した `GridTable` です。

[!code-csharp[](../../../../samples/Docs/Shared/Features/EventsExamples.cs#click)]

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
| `CellContextMenu` | セルの上でマウスの右ボタンを押して、同じセルの上で離したとき | `CellClick` と同じ |
| `HeaderClick` | 見出しの上でマウスの左ボタンを押して、同じ見出しの上で離したとき | `e.Column`（列） |
| `HeaderDoubleClick` | 見出しをダブルクリックしたとき（2 回目の `HeaderClick` のすぐ後） | `e.Column`（列） |
| `HeaderContextMenu` | 見出しの上でマウスの右ボタンを押して、同じ見出しの上で離したとき | `e.Column`（列） |

`e.Modifiers` は `KeyModifiers` の組み合わせです。`(e.Modifiers & KeyModifiers.Control) != 0` のように調べます。

起きる順と、起きないときです。

- ダブルクリックでは、1 回目のクリックで `CellClick`、2 回目で `CellDoubleClick` が起きます。
- 編集できるセルをクリックすると、`CellClick` の後に編集が始まります。
  ダブルクリックの 2 回目のクリックはエディタに届きますが、`CellDoubleClick` は起きます。エディタは開いたままです。
  開いているエディタの中でダブルクリックしても、`CellDoubleClick` が起きます（[編集](editing.md)）。
- 並べ替えのできる見出しでは、並べ替えた後に `HeaderClick` が起きます。`e.Column.SortDirection` は新しい向きです。
- 見出しの右端（列の幅を変える所）、見出しの下の絞り込みの入力欄、見出しをドラッグして列を動かしたときは、`HeaderClick` は起きません。
- データツリー（子の行を持つ表）の、開閉の印をクリックしたときは、`CellClick` は起きません。
- 編集中の値が入力チェックで止められているとき（[入力チェック](validation.md)）は、ほかのセルをクリックしても `CellClick` は起きません。
  並べ替えのできる見出しをクリックしても、並べ替えも `HeaderClick` も起きません。
- 右ボタンで起きるのは、`CellContextMenu`（と下の `RowContextMenu`）だけです。行の選択、フォーカスの移動、編集の開始は起きません。
- 中ボタンでは、どのイベントも起きません。

### マウスが乗ったときのイベント

| イベント | 起きるとき | 引数 |
|---|---|---|
| `CellMouseEnter` | マウスがセルの上に来たとき | `e.Cell`（セル） |
| `CellMouseLeave` | マウスがセルから離れたとき、コントロールの外に出たとき | `e.Cell`（セル） |
| `HeaderMouseEnter` | マウスが見出し（絞り込みの入力欄と ⋮ のボタンを含む）の上に来たとき | `e.Column`（列） |
| `HeaderMouseLeave` | マウスが見出しから離れたとき | `e.Column`（列） |

- 離れたイベントが、次に来たイベントより先に起きます。
- マウスを動かしたときに起きます。スクロールでマウスの下のセルが変わっても、マウスを動かすまでは起きません。

### グループの見出しのイベント

[グループ化](grouping.md)した表の、グループの見出しの行のイベントです。引数の `e.Group` がグループです（`e.Group.Key` で分けた値、`e.Group.AllRows` で中の行）。

| イベント | 起きるとき |
|---|---|
| `GroupClick` | グループの見出しをクリックしたとき（開閉の後） |
| `GroupDoubleClick` | ダブルクリックしたとき（2 回目の `GroupClick` のすぐ後） |
| `GroupContextMenu` | 右ボタンを押して、同じ見出しの上で離したとき |
| `GroupMouseEnter` | マウスがグループの見出しの上に来たとき |
| `GroupMouseLeave` | マウスがグループの見出しから離れたとき |

### 行のイベント

行のイベントで、マウスがどの行の上にあるかがわかります。起きるのはデータの行だけです。グループの見出しや計算の行では起きません。

[!code-csharp[](../../../../samples/Docs/Shared/Features/EventsExamples.cs#row)]

| イベント | 起きるとき | 引数 |
|---|---|---|
| `RowClick` | `CellClick` のすぐ後 | `e.Row`（行）、`e.Cell`（マウスの下のセル）、`e.Modifiers`（押していたキー） |
| `RowDoubleClick` | `CellDoubleClick` のすぐ後 | `RowClick` と同じ |
| `RowContextMenu` | `CellContextMenu` のすぐ後（右ボタンを離したとき） | `RowClick` と同じ |
| `RowMouseEnter` | マウスが行の上に来たとき | `e.Row`（行） |
| `RowMouseLeave` | マウスが行から離れたとき、コントロールの外に出たとき | `e.Row`（行） |

- `RowClick` と `RowDoubleClick` は、`CellClick` と `CellDoubleClick` と同じときに起きます（上の一覧を見てください）。
  たとえば、1 回目のクリックで編集が始まったときも、`RowDoubleClick` は起きます。
- 行の、最後の列より右の部分はセルではありません。クリックしてもクリックのイベントは起きず、マウスを動かすと `RowMouseLeave` が起きます。
- マウスの下の行が消されたときは、その行の `RowMouseLeave` は起きません。

### コンテキストメニュー

一番簡単なのは、表にメニューを出させる方法です。`TableOptions.RowContextMenu` か `ColumnDefinition.ContextMenu` を設定します。
「[メニューとポップアップ](menus.md)」を参照してください。

`RowContextMenu`（または `CellContextMenu`）の中で、自分で作ったメニューを出すこともできます。たとえば、画面にすでにあるメニューを使うときです。
このときは、表のメニューの設定を同時にしないでください。メニューが 2 つ開きます。

WinForms:

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.WinForms/Features/MouseExample.cs#contextmenu)]

WPF:

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Wpf/Features/MouseExample.cs#contextmenu)]

Avalonia:

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Features/MouseExample.cs#contextmenu)]

### マウスの下のセル

コントロールの `GetCellAt` は、点にあるセルを返します。コントロールのマウスのイベントの中で使い、たとえばマウスの下の値を表示します。

WinForms（点はピクセルで、`e.Location` のとおり）:

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.WinForms/Features/MouseExample.cs#hittest)]

WPF:

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Wpf/Features/MouseExample.cs#hittest)]

Avalonia:

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Features/MouseExample.cs#hittest)]

| `GridControl` のメソッド | 返すもの |
|---|---|
| `GetCellAt(点)` | 点にあるデータのセル。なければ `null` |
| `GetRowAt(点)` | 点にあるデータの行。なければ `null`。行の、最後の列より右の部分も入ります。グループの見出しと計算の行では `null` です |
| `GetColumnAt(点)` | 点にある列。なければ `null`。見出しの上ならその列（または列グループ）、行の上なら点の下の列です |

点は、コントロールから見た位置です。WPF と Avalonia は `e.GetPosition(grid)`、WinForms はピクセルの位置 `e.Location` を渡します。
行と見出しの外（スクロールバー、ページのボタン、コントロールの外）では、どのメソッドも `null` を返します。

### フォーカスのあるセル

フォーカスのあるセルは、フォーカスの枠が付いたセルです。矢印キーで動き、Enter や文字の入力で編集が始まります。
`GridTable` の `FocusedCellChanged` で、変わったことがわかります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/EventsExamples.cs#focus)]

`e.OldCell` はそれまでフォーカスがあったセル、`e.NewCell` は今フォーカスがあるセルです。どちらも `null` のことがあります。
このイベントは、クリック、キー、編集、`FocusedCell` プロパティで変わったときと、フォーカスのある行が消されたとき、その列が隠されたときに起きます。

フォーカスのあるセルは、コントロールの `FocusedCell` で読み書きします。WinForms、WPF、Avalonia で書き方は同じです。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.WinForms/Features/MouseExample.cs#focus)]

- `FocusedCell` を設定すると、そのセルが見える所までスクロールします。キーボードのフォーカスはコントロールに移りません。
- 既定の `EditTriggerEvent`（`EditTrigger.Focus`）では、編集できる別のセルを `FocusedCell` に設定すると、そのセルの編集が始まり、エディタにキーボードのフォーカスが移ります（[編集](editing.md)）。
- ほかのセルを編集中なら、先に編集を確定します。入力チェックで止められたとき（[入力チェック](validation.md)）は、フォーカスは移りません。
- 表示されていないセル（絞り込みで外れた行や別のページの行、隠した列、別の表のセル）を設定すると、`ArgumentException` が起きます。
- `null` を設定すると、フォーカスがなくなります。

次のイベントは**未対応**です。

- タッチ操作のイベント（タップ、長押し）
- マウスのボタンを押したとき・離したとき・動かしたときのセルや見出しのイベント。代わりに、コントロールのマウスのイベントで `GetCellAt` や `GetColumnAt` を使ってください。

### リンクのクリック

列の書式を `"link"` にすると、セルの値がリンクとして表示されます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/EventsExamples.cs#link)]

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

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.WinForms/Features/LinkClickedExample.cs#linkclicked)]

WPF:

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Wpf/Features/LinkClickedExample.cs#linkclicked)]

Avalonia:

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Features/LinkClickedExample.cs#linkclicked)]

`LinkClicked` は、`CellClick` の後に起きます。
リンクの列が編集できるとき（`Editor` があるとき）は、クリックで編集が始まり、`LinkClicked` は起きません。

### そのほかのイベント

表（`GridTable`）のイベントです。どの UI でも同じです。

| イベント | 起きるとき | 説明のページ |
|---|---|---|
| `DataLoaded` | `SetData` か `ReplaceData` でデータを入れ替えたとき。表を作った後に `ItemsSource` や `DataSource` を変えたときも起きます | |
| `DataChanged` | データが変わったとき（入れ替え、行の追加・削除、値の変更、元に戻す） | |
| `RowAdded`、`RowDeleted` | 行を足したとき、消したとき | |
| `RowUpdated` | `row.Update` などで行の値を変えたとき | |
| `CellValueChanged` | セルの値が変わったとき | [編集](editing.md) |
| `CellEdited` | 編集で値が変わったとき | [編集](editing.md) |
| `ValidationFailed` | 入力した値が条件に合わなかったとき | [入力チェック](validation.md) |
| `DataSorted` | 並べ替えたとき | [並べ替え](sorting.md) |
| `DataFiltered` | 絞り込んだとき。行を追加したときと、データを入れ替えたときにも起きます | [絞り込み](filtering.md) |
| `RowSelectionChanged` | 行の選択が変わったとき | |
| `ColumnResized`、`ColumnMoved`、`ColumnVisibilityChanged` | 列の幅、順、表示が変わったとき | [列の幅とレイアウト](layout.md) |
| `ColumnAdded`、`ColumnDeleted` | `AddColumn` で列を足したとき、`DeleteColumn` で列を消したとき | [列の幅とレイアウト](layout.md) |
| `GroupVisibilityChanged` | グループを開いたとき、閉じたとき | |
| `PageLoaded` | ページを移ったとき | |

`GridTable` の中の機能ごとのイベントです。

| イベント | 起きるとき | 説明のページ |
|---|---|---|
| `table.Edit.CellEditing` | 編集を始めたとき | [編集](editing.md) |
| `table.Edit.CellEditCancelled` | 編集を取り消したとき | [編集](editing.md) |
| `table.History.Changed` | 履歴が変わったとき（操作が入ったとき、元に戻したとき、やり直したとき、履歴が消えたとき） | [元に戻す・やり直し](history.md) |
| `table.Clipboard.Copied` | 行をコピーしたとき。引数はコピーした文字 | |
| `table.Clipboard.Pasted` | 貼り付けたとき。引数は変わった行 | [クリップボード](clipboard.md) |
| `table.Clipboard.PasteError` | 文字を貼り付けられなかったとき。引数はその文字 | [クリップボード](clipboard.md) |
| `table.DataTree.RowExpanded`、`RowCollapsed` | データツリーの子の行を開いたとき、閉じたとき | |
| `table.Localize.LocaleChanged` | 表示の言語を変えたとき | |

## 注意点

- 表のイベントは、`Load` で表を作った後に登録します。`Load` をもう一度呼ぶと新しい `GridTable` ができるので、登録し直してください。
- `Load` に渡した `Data` や、`Load` の前に設定した `ItemsSource`、`DataSource` を読み込んだときは、イベントを登録する前なので `DataLoaded` を受け取れません。
- Ctrl+C で、選んだセルを 1 つだけコピーしたときは、`table.Clipboard.Copied` は起きません。行を選んでいるときのコピーでは起きます。
