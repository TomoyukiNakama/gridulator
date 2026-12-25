# メニューとポップアップ

## できること

- 行、セル、列の見出し、グループの見出しを、右クリック・クリック・ダブルクリックしたときに、メニューを出せます。
- 列の見出しにメニューボタンを出せます。ボタンを押すと、その列のメニューが開きます。
- 区切り線、灰色で選べない項目、子メニューを使えます。
- 関数で、行やセルごとにメニューを作れます。メニューを出さないこともできます。
- ポップアップ（ほかの所を押すと閉じる小さな窓）に、文字や自分のコントロールを出せます。

メニューは、UI ごとの標準のコンテキストメニューで出します。WinForms は `ContextMenuStrip`、WPF と Avalonia は `ContextMenu` です。
設定は表のオプションに書くので、コードは WinForms、WPF、Avalonia で同じです。
メニューやポップアップの設定をしなければ、何も出ません。

## 最小のコード

行を右クリックしたときに、メニューを出します。

[!code-csharp[](../../../../samples/Docs/Shared/Features/MenusExamples.cs#row)]

メニューは `GridMenuItem` のリストです。`new GridMenuItem(文字, 処理)` で、選んだときに処理を実行する項目を作ります。
処理は `GridComponent` を受け取ります。メニューを開いた表の部分です。
行のメニューでは、`c.Row` が行、`c.Cell` がマウスの下のセルです。
`Status` は、例のクラスの文字のプロパティです。自分の画面のラベルなどに置き換えてください。

## 結果の画像

メニューは、マウスの操作で開く別の窓なので、この機能ガイドの画像には写りません。
下の画像は、`HeaderMenu` が見出しに出すメニューボタンです（「[見出しのメニューボタン](#見出しのメニューボタン)」を参照）。

![商品名と分類の見出しの左にメニューボタンがある表](../images/features/menus-header.png)

## よく使う設定

### メニューを開く場所

場所ごとに、リストの設定と、関数の設定（同じ名前の後ろに `Function`）があります。
関数は、開くたびにメニューを作ります。両方を設定したときは、関数を使います。

`TableOptions` の設定:

| 設定 | メニューを開くとき | `c.Kind` |
|---|---|---|
| `RowContextMenu` | データの行を右クリックしたとき | `Row` |
| `RowClickMenu` | データの行をクリックしたとき | `Row` |
| `RowDblClickMenu` | データの行をダブルクリックしたとき | `Row` |
| `GroupContextMenu` | グループの見出しを右クリックしたとき（[グループ化](grouping.md)） | `Group` |
| `GroupClickMenu` | グループの見出しをクリックしたとき | `Group` |
| `GroupDblClickMenu` | グループの見出しをダブルクリックしたとき | `Group` |

`ColumnDefinition` の設定:

| 設定 | メニューを開くとき | `c.Kind` |
|---|---|---|
| `HeaderMenu` | 見出しのメニューボタンを押したとき | `Column` |
| `HeaderContextMenu` | 見出しを右クリックしたとき | `Column` |
| `HeaderClickMenu` | 見出しをクリックしたとき | `Column` |
| `HeaderDblClickMenu` | 見出しをダブルクリックしたとき | `Column` |
| `ContextMenu` | その列のセルを右クリックしたとき | `Cell` |
| `ClickMenu` | その列のセルをクリックしたとき | `Cell` |
| `DblClickMenu` | その列のセルをダブルクリックしたとき | `Cell` |

既定値は、どれも `null`（メニューなし）です。
メニューはマウスの位置に開きます。右クリックでは、押した所と同じ所でボタンを離したときに開きます。

### 処理が受け取るもの

| `GridComponent` のプロパティ | 値 |
|---|---|
| `Kind` | `Cell`、`Row`、`Column`、`Group` のどれか |
| `Table` | 表（`GridTable`） |
| `Cell` | セル。行のメニューでは、マウスの下のセル |
| `Row` | データの行（`Cell` と `Row` のとき） |
| `Column` | 列（`Column` と `Cell` のとき） |
| `Group` | グループ（`Group` のとき） |

### メニューの項目

| `GridMenuItem` のメンバー | 意味 | 既定値 |
|---|---|---|
| `Label` | 項目の文字。そのままの文字で出す | `null`（空） |
| `LabelFunction` | `GridComponent` から文字を作る。`Label` の代わりに使う | `null` |
| `Action` | 項目を選んだときに実行する処理 | `null`（何もしない） |
| `Disabled` | `true` にすると、灰色で表示する。選んでも何もしない | `false` |
| `DisabledFunction` | `GridComponent` から `Disabled` を決める | `null` |
| `Menu` | 子メニューの項目。子メニューのある項目は、子メニューを開き、`Action` は実行しない | `null` |
| `Separator` | `true` にすると、区切り線になる。`GridMenuItem.CreateSeparator()` で作れる | `false` |

### セルごとのメニュー

関数を使うと、行やセルごとに項目を変えられます。`null`（または空のリスト）を返すと、メニューを出しません。

[!code-csharp[](../../../../samples/Docs/Shared/Features/MenusExamples.cs#cell)]

在庫の列のセルを右クリックすると、行のメニューではなく、列のメニューが開きます。
列の関数が `null` を返したときは、行のメニュー（`RowContextMenu`）があれば、それが開きます。

### 見出しのメニューボタン

`HeaderMenu` を設定すると、見出しの題名の左に、メニューボタン（縦に並んだ 3 つの点）が出ます。
ボタンを押すと、メニューが開きます。列は並べ替えず、`HeaderClick` も起きません。

[!code-csharp[](../../../../samples/Docs/Shared/Features/MenusExamples.cs#header)]

`HeaderMenuIcon` を設定すると、3 つの点の代わりに、その文字をボタンに出します。
列の幅を中身から決めるときは、ボタンの幅だけ列が広くなります。

### キーボードで開く

コンテキストメニューのキー、または Shift+F10 を押すと、フォーカスのあるセル（フォーカスの枠があるセル）を右クリックしたときと同じメニューが開きます。
メニューはセルの下に開きます。

### メニューのイベント

`GridTable` は、メニューが開いたときに `MenuOpened`、閉じたとき（項目を選んだとき、選ばずに閉じたとき）に `MenuClosed` を起こします。
`e.Component` は、メニューを開いた `GridComponent` です。

[!code-csharp[](../../../../samples/Docs/Shared/Features/MenusExamples.cs#events)]

### ポップアップ

ポップアップは、マウスの位置の小さな窓に、内容を出します。ほかの所を押すと閉じます。
設定の名前は、メニューの設定の `Menu` を `Popup` に変えたものです。
`TableOptions` の `RowContextPopup`、`RowClickPopup`、`RowDblClickPopup`、`GroupContextPopup`、`GroupClickPopup`、`GroupDblClickPopup` と、
`ColumnDefinition` の `HeaderPopup`、`HeaderContextPopup`、`HeaderClickPopup`、`HeaderDblClickPopup`、`ContextPopup`、`ClickPopup`、`DblClickPopup` です。

`Function` の付かない設定は、決まった文字です。`Function` の付く設定は、開くたびに内容を作ります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/MenusExamples.cs#popup)]

関数は、UI のコントロールを返すこともできます。そのコントロールを、そのままポップアップに出します。

WinForms（`Control`）:

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.WinForms/Features/PopupControlExample.cs#popupcontrol)]

WPF（`UIElement`）:

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Wpf/Features/PopupControlExample.cs#popupcontrol)]

Avalonia（`Control`）:

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Avalonia/Features/PopupControlExample.cs#popupcontrol)]

`null` か空の文字を返すと、ポップアップを出しません。
`HeaderPopup` も、見出しにボタンを出します（ボタンの文字は `HeaderPopupIcon` で決めます）。
`GridTable` は、メニューのイベントと同じように、`PopupOpened` と `PopupClosed` を起こします。

## 注意点

- 1 回のマウスの操作で開くのは、メニューかポップアップの 1 つだけです。セルの設定が行の設定より先で、メニューがポップアップより先です。
  たとえば、列の `ContextMenu` と `RowContextMenu` の両方を設定すると、その列のセルを右クリックしたときは、列のメニューだけが開きます。
- クリックのメニュー（`ClickMenu`、`RowClickMenu`）を開いても、行の選択とクリックのイベントは起きます。ただし編集は始まりません。
  メニューを開いたクリックでは、セルの編集を始めません。ダブルクリックのメニューも、ダブルクリックで始まる編集の代わりに開きます。
- 見出しのクリックのメニューは、列を並べ替えた後に開きます。グループの見出しのクリックのメニューは、グループを開いたり閉じたりした後に開きます。
  グループを変えたくないときは、`TableOptions.GroupToggleOnHeaderClick` を `false` にします。
- セルの編集中は、編集を確定してからメニューを開きます。[入力チェック](validation.md)で確定できないときは、メニューを開きません。
- 右クリックでは、行を選択せず、フォーカスも移しません。
- 項目の文字とポップアップの文字は、そのままの文字です。HTML は使えません。`&`（WinForms）と `_`（WPF、Avalonia）は、アクセスキーではなく、そのまま出ます。
- 1 つの列に `HeaderMenu` と `HeaderPopup` の両方を設定すると、ボタンは 1 つだけ出て、メニューを開きます。
- ポップアップに返したコントロールは、ポップアップが閉じたときに外すので、同じコントロールをまた返せます。
- 未対応: 項目のアイコン、チェックの印、項目に出すショートカットキー、コードからポップアップを開くこと、メニューやポップアップを出す位置を決めること。
- 「[イベント](events.md)」のページのイベント（`RowContextMenu`、`CellContextMenu`）は、メニューを開く前に起きます。
