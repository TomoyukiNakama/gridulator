# 元に戻す・やり直し

## できること

- 編集や、行の追加・削除を、元に戻せます（アンドゥ）。戻したものを、もう一度やり直せます（リドゥ）。
- キーボードでは Ctrl+Z で元に戻し、Ctrl+Y でやり直します。
- コードから元に戻したり、やり直したりできます。戻せる数も調べられます。

この機能は、何も設定しないと使えません。`TableOptions.History` を true にします。

## 最小のコード

[!code-csharp[](../../../../samples/Docs/Shared/Features/HistoryExamples.cs#options)]

## 結果の画像

元に戻しても、表の見た目は編集する前と同じになるだけです。そのため、このページには画像がありません。
代わりに、下の「[コードから元に戻す](#コードから元に戻す)」で、値と戻せる数の変わり方を出力で示します。

## よく使う設定

### キー操作

| キー | 動き |
|---|---|
| Ctrl+Z | 元に戻します |
| Ctrl+Y | やり直します |
| Ctrl+Shift+Z | やり直します |

キー操作は、表にフォーカスがあるときに使えます。
エディタで入力している間の Ctrl+Z は、入力欄の中の文字を戻す操作になります。表の履歴は戻りません。

`TableOptions.Keybindings` を false にすると、これらのキーは使えません。コードからは使えます。

### コードから元に戻す

元に戻す操作は、`GridTable` の `History` にあります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/HistoryExamples.cs#code)]

[!code-text[](output/history-basic.txt)]

| メソッドとプロパティ | 意味 |
|---|---|
| `Undo()` | 1 つ元に戻します。戻すものがないときは false を返します |
| `Redo()` | 1 つやり直します。やり直すものがないときは false を返します |
| `CanUndo`、`CanRedo` | 元に戻せるか、やり直せるか |
| `UndoSize`、`RedoSize` | 元に戻せる数、やり直せる数 |
| `Clear()` | 履歴をすべて消します |

元に戻した後に新しく編集すると、やり直せる操作は消えます。
履歴の数に上限はありません。

### ボタンを押せるかどうかを更新する

「元に戻す」「やり直し」のボタンを置くときは、`table.History.Changed` イベントで、ボタンを押せるかどうかを更新します。

[!code-csharp[](../../../../samples/Docs/Shared/Features/HistoryExamples.cs#state)]

`History.Changed` は、履歴が変わるたびに起きます。

- 操作が履歴に入ったとき（編集、行の追加・削除など）
- 元に戻したときと、やり直したとき
- 履歴が消えたとき（`Clear()`、`SetData`、`ReplaceData`）

ハンドラの中では、`CanUndo`、`CanRedo`、`UndoSize`、`RedoSize` はもう新しい値です。
元に戻すときややり直すときに起きる `DataChanged` や `CellValueChanged` のハンドラの中でも、新しい値です。

### 履歴に残る操作

| 操作 | 履歴に残るか |
|---|---|
| エディタでの編集 | 残る |
| `cell.SetValue`、`row.Update`、`table.UpdateRow`、`table.UpdateData` | 残る |
| 貼り付け（Ctrl+V） | 残る。ただし `TableOptions.ClipboardPasteAction` が `"replace"` のときは、`SetData` と同じで履歴が消えます |
| `table.AddRow`、`table.AddData` での行の追加 | 残る。複数の行を足したときは、1 行ずつ戻ります |
| `table.DeleteRow`、`row.Delete` での行の削除 | 残る |
| `table.SetData` か `table.ReplaceData`（データの入れ替え） | 残らない。履歴はすべて消えます |
| `ItemsSource` や `DataSource` のコレクションへの追加・削除、項目のプロパティの変更 | 残らない |
| 並べ替え、絞り込み、列の幅や順の変更、行の選択 | 残らない |

消した行を元に戻すと、行は消す前の位置に戻ります。
`ObservableCollection` などと連動しているときは、コレクションにも戻ります。

### 元に戻したときのイベント

[!code-csharp[](../../../../samples/Docs/Shared/Features/HistoryExamples.cs#events)]

編集で 150 にした後、元に戻して、やり直したときの出力です。

[!code-text[](output/history-events.txt)]

- `History.Changed` は、編集が履歴に入ったとき（`CellValueChanged` より前）、元に戻した後、やり直した後に起きます。
- 元に戻したときとやり直したときは、`CellValueChanged` が起きます。`e.Source` は `CellChangeSource.History` です。
- `CellEdited` は起きません。
- 行の追加を元に戻すと `RowDeleted`、削除を元に戻すと `RowAdded` が起きます。

## 注意点

- `TableOptions.History` の既定値は false です。false の間の操作は、後から true にしても履歴にありません。
- 元に戻した値は、入力チェック（[入力チェック](validation.md)）をしません。
- セルの値を元に戻しても、並べ替えと絞り込みはやり直しません。
- 貼り付けで複数のセルや行を変えたときも、1 つずつ戻ります。まとめて 1 回では戻りません。
- データツリー（子の行を持つ表）の、子の行の削除は履歴に残りません。
