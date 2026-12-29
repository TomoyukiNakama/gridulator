# 作業管理の画面を作る (3): 並べ替える・まとめる・列の幅を覚える

[前のページ](tracker-edit.md)までの画面に、タスクを見やすく整理する操作を加えます。

## できること

- 行をドラッグして順番を変え、その順番を保存する
- タスクを状態ごとにまとめ、まとまりごとに合計を出す
- 行を別のまとまりにドラッグして、状態を変える
- 完了したタスクを隠す
- 右クリックで、選んだタスクの状態をまとめて変える
- 列の幅と順を、次に起動したときに戻す

## 最小のコード

### 1. 行の順番を保存する

表の設定で `MovableRows` を true にすると、行をドラッグで動かせます。
`RowHeader` は左端に固定される列です。ここに `RowHandle` を付けた列を置くと、その列（つまみ）をつかんだときだけ行が動きます。
この 2 つは、[1 ページ目](tracker-display.md)のタスクの表の設定に入っています。

動かした後、順番の変わったタスクだけを保存します。

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerScreen.cs#order)]

`RowMoved` は、ドラッグしたときにだけ起きます。元に戻す・やり直しでは起きません。
そこで、履歴が変わると起きる `History.Changed` でも `SaveOrder` を呼びます。
つなぐ所は、[前のページ](tracker-edit.md)の「表のイベントで保存する」のコードにあります。

### 2. 状態でまとめる・完了を隠す

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerScreen.cs#group)]

- `SetGroupBy` に項目の名前を渡すと、値が同じ行がまとまります。何も渡さないと、まとめるのをやめます。
- `SetFilter` は、条件に合う行だけを残します。

まとめた状態で行を別のまとまりにドラッグすると、その行の「状態」が、移した先の状態に変わります。

### 3. 右クリックのメニューで、まとめて変える

`RowContextMenu` に、メニューの項目を並べます。
項目を選ぶと、次のメソッドが動きます。

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerGrids.cs#menu)]

`SetValue` で値を変えると、編集したときと同じ `CellValueChanged` が起きます。
保存のコードを足す必要はありません。

### 4. 列の幅と順を覚える

`Persistence.Save` は、表の状態を文字列にします。`Restore` は、その文字列から状態を戻します。
`PersistenceParts.Columns` を渡して、列だけを対象にします。

画面を閉じるときに保存します。

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerScreen.cs#layout)]

保存先は、データベースの `settings` テーブルです。

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerRepository.cs#settings)]

起動したときは、`TrackerScreen` のコンストラクターで、データを入れる前に `Restore` を呼びます。

## 結果の画像

「状態でまとめる」をオンにした画面です。まとまりごとに、件数と時間の合計が出ます。

![状態でまとめたタスクの表](../images/wpf/tracker-group.png)

アプリで、次の操作を試してください。

1. 左端のつまみをドラッグして、タスクの順番を変えます。「元に戻す」で戻せます。
2. 「状態でまとめる」をオンにして、「未着手」のタスクを「作業中」のまとまりにドラッグします。状態が「作業中」に変わります。
3. Ctrl キーを押しながらいくつかのタスクをクリックし、右クリックして「「完了」にする」を選びます。
4. 見出しの境目をドラッグして、列の幅を変えます。アプリを閉じて起動し直すと、幅が残っています。

## よく使う設定

| 設定 | 意味 | 既定値 |
|---|---|---|
| `TableOptions.MovableRows` | 行をドラッグで動かせるようにする | `false` |
| `ColumnDefinition.RowHandle` | 行をつかむ列にする | `false` |
| `TableOptions.RowHeader` | 左端に固定する列 | なし |
| `TableOptions.GroupHeader` | まとまりの見出しの文字を決める関数 | なし |
| `TableOptions.RowContextMenu` | 行を右クリックしたときのメニュー | なし |
| `ColumnDefinition.BottomCalc` | 列の下に出す集計。`"sum"`、`"count"` など | なし |
| `TableOptions.ColumnCalcs` | まとめているときに、集計を出す所 | `Group`（まとまりごとに出す） |

くわしくは、[行の移動](../features/move-rows.md)、[グループ化](../features/grouping.md)、[集計行](../features/calculations.md)、[状態の保存と復元](../features/persistence.md)を見てください。

## 注意点

- 値が変わっても、まとまりと絞り込みは自動ではやり直されません。この例では、状態が変わったときに `RefreshView` でやり直しています。
- まとまりは、行の並びの中で最初に出てきた順に並びます。行のない状態のまとまりは出ません。そのため、行のない状態へドラッグで移すことはできません。
- 見出しをクリックして並べ替えても、`sort_index` は変わりません。`RowRange.All` は、見出しの並べ替えに関係なく、元の並びを返すからです。
- 絞り込んでいる間も、保存する順番には隠れた行が含まれます。
- 列の幅と順は、`Restore` を呼んだときの列の定義に合わせて戻ります。列の名前（`Field`）を変えると、その列の設定は戻りません。

## 次に読むもの

- [機能ガイド](../features/index.md)
- [逆引き](../howto.md)
