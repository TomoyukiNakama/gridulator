# 作業管理の画面を作る (2): 編集してデータベースに保存する

[前のページ](tracker-display.md)で作った画面で、タスクを編集、追加、削除し、そのたびにデータベースへ保存します。

## できること

- セルを編集すると、すぐデータベースに保存する
- 名前が空、期限が開始より前、のような値を受け付けない
- タスクと作業記録を追加、削除する
- 元に戻す・やり直しの結果も、データベースに保存する
- 保存に失敗したら、データベースの内容で表を読み直す

## 最小のコード

### 1. 書き込む SQL を用意する

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerRepository.cs#write)]

`SaveTask` は、番号（`Id`）が 0 なら追加し、そうでなければ更新します。
更新では `deleted_at` を空に戻します。このため、消したタスクを元に戻すときにも同じメソッドが使えます。

### 2. 表のイベントで保存する

「保存」ボタンは作りません。表の変化を知らせるイベントで保存します。

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerScreen.cs#save)]

イベントは、画面での操作のほか、元に戻す・やり直しでも起きます。

| イベント | 起きるとき | 保存の内容 |
|---|---|---|
| `CellValueChanged` | セルの値が変わった。編集、`SetValue`、元に戻す・やり直し | そのタスクを更新する |
| `RowAdded` | 行が増えた。追加、「削除」を元に戻した | タスクを追加する、または消した印を外す |
| `RowDeleted` | 行が消えた。削除、「追加」を元に戻した | 消した印を付ける |

このため、元に戻す処理のための SQL を別に書く必要はありません。

### 3. 失敗に備える

イベントが起きた時点で、表の値はもう変わっています。
データベースに書けなかったときは、表とデータベースの内容がずれます。
そこで、データベースから読み直します。

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerScreen.cs#try)]

`_post` は、今の処理が終わった後に動かすためのものです。WPF では `Dispatcher.BeginInvoke`、WinForms では `BeginInvoke`、Avalonia では `Dispatcher.UIThread.Post` を渡しています。

### 4. 追加と削除

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerScreen.cs#actions)]

`AddRow` は、足した行（`Row`）を返します。
画面では、その行が見える所まで動かし、名前の編集を始めます。

#### WPF

[!code-csharp[](../../../../samples/Docs/Tracker/Gridulator.Docs.Tracker.Wpf/MainWindow.xaml.cs#buttons)]

#### WinForms

削除、元に戻す、やり直しのボタンは、前のページの「画面に置く」のコードでつないであります。

[!code-csharp[](../../../../samples/Docs/Tracker/Gridulator.Docs.Tracker.WinForms/MainForm.cs#buttons)]

#### Avalonia

[!code-csharp[](../../../../samples/Docs/Tracker/Gridulator.Docs.Tracker.Avalonia/MainWindow.axaml.cs#buttons)]

### 5. 作業記録の合計をタスクに入れる

作業記録の表も、同じ形で保存します。
保存した後、時間の合計をタスクの「実績」に入れます。
`TaskItem` が変更を知らせるので、タスクの表のセルも描き直されます。

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerScreen.cs#workLogs)]

作業記録の表の設定です。

[!code-csharp[](../../../../samples/Docs/Tracker/Shared/TrackerGrids.cs#workLogs)]

## 結果の画像

「状態」のセルをダブルクリックして、一覧から選んでいる所です。

![状態を編集しているタスクの表](../images/wpf/tracker-edit.png)

アプリで、次の操作を試してください。

1. 「状態」をダブルクリックして「完了」に変えます。左の表の「進み具合」が増えます。
2. 「元に戻す」を押すか、タスクの表で Ctrl+Z キーを押します。状態と進み具合が戻ります。
3. 「期限」を「開始」より前の日にします。エディタは閉じず、確定できません。Esc キーで取り消します。
4. タスクを 1 つ選んで削除し、「元に戻す」を押します。タスクが元の位置に戻ります。
5. アプリを閉じて、もう一度起動します。変えた内容が残っています。

## よく使う設定

| 設定 | 意味 | 既定値 |
|---|---|---|
| `TableOptions.EditTriggerEvent` | 編集を始める操作。`DoubleClick` にすると、クリックは行の選択だけになります | `Focus`（クリックで始まる） |
| `TableOptions.History` | 元に戻す・やり直しを使う | `false` |
| `ColumnDefinition.Editor` | 編集のしかた。`"input"`、`"number"`、`"list"`、`"date"` など | なし（編集できない） |
| `ColumnDefinition.Validators` | 値の条件の名前。`"required"`、`"min:0"` など | なし |
| `ColumnDefinition.ValidatorFunctions` | 値の条件を決める関数。`true` を返すと受け付けます | なし |

くわしくは、[編集](../features/editing.md)、[入力チェック](../features/validation.md)、[元に戻す・やり直し](../features/history.md)を見てください。

## 注意点

- 入力チェックは、確定しようとしたセルだけを調べます。この例では「開始」を「期限」より後の日に変えることはできてしまいます。両方で防ぐには、「開始」の列にも `ValidatorFunctions` を書きます。
- 履歴に残るのは、表での操作だけです。`TaskItem` のプロパティをコードで変えても、履歴には残りません。「実績」の変化が「元に戻す」の対象にならないのは、このためです。
- 履歴は表ごとに別です。画面の「元に戻す」ボタンは、タスクの表だけを戻します。作業記録は、その表で Ctrl+Z キーを押して戻します。
- 別のプロジェクトを選ぶと、`SetData` でタスクの履歴が消えます。前のプロジェクトでの操作は元に戻せません。
- いくつかの行をまとめて削除しても、履歴には 1 行ずつ残ります。全部を戻すには、行の数だけ「元に戻す」を押します。
- 消したタスクは、データベースに残り続けます。本当に消す処理は、この例にはありません。

## 次に読むもの

- [作業管理の画面を作る (3): 並べ替える・まとめる・列の幅を覚える](tracker-group.md)
