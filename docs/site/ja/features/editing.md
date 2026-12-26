# 編集

## できること

- セルの値を、表の上で書き換えられます。
- 列ごとに、エディタ（値を入力する部品）の種類を選べます。文字の入力欄、数値の入力欄、一覧から選ぶもの、クリックで切り替えるものがあります。
- 編集できるセルを、列ごとや、セルごとに決められます。
- 編集を始めたとき、値が変わったとき、取り消したときに、イベントで知らせます。
- コードから編集を始めたり、値を変えたりできます。

入力した値のチェックは、[入力チェック](validation.md)で説明します。

## 最小のコード

列の `Editor` にエディタの名前を書くと、その列のセルを編集できます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/EditingExamples.cs#basic)]

`Editor` を書かない列は、編集できません。

## 結果の画像

次の画像は、商品名のセルをクリックして、編集を始めた状態です。

![商品名を編集している表](../images/features/editing-basic.png)

Enter キーを押すと、入力した値が行のデータ（この例では `Product` の `Name`）に入ります。

## よく使う設定

### エディタの種類

`Editor` に使える名前です。

| 名前 | 編集のしかた |
|---|---|
| `"input"` | 1 行の文字の入力欄 |
| `"textarea"` | 複数行の文字の入力欄。Enter キーで改行し、Ctrl+Enter で確定します |
| `"number"` | 数値の入力欄。入力した文字を数値にして、元の値と同じ型（`int`、`decimal` など）で入れます |
| `"list"` | 一覧から選ぶ（ドロップダウン）。選べる値は `EditorParams` で決めます |
| `"tickCross"` | エディタは出ません。クリックするか Space キーを押すと、true と false が切り替わります（`tristate` では空の状態も入ります） |
| `"date"` | 日付の部品。カレンダーから選ぶか、日付を打ちます |
| `"time"` | 時刻（時と分）。WinForms は ↑↓ のボタン付きの部品、WPF と Avalonia は `HH:mm` を打つ入力欄です |
| `"datetime"` | 日付と時刻。WinForms は 1 つの部品、WPF と Avalonia は日付の部品と時刻の入力欄が横に並びます |
| `"star"` | セルの中に星を描きます。星をクリックすると、その数で確定します。←→ キーで増減し、Enter キーで確定します |
| `"progress"` | セルの中に棒を描きます。ドラッグして離すと確定します。←→ キーで 1% ずつ動き、Enter キーか Tab キーで確定します |
| `"range"` | スライダー（WinForms は `TrackBar`、WPF と Avalonia は `Slider`） |

`"select"` と `"autocomplete"` は `"list"` と同じです。`"autocomplete"` では、一覧にない値も入力できます。
一覧にない値も入力できるときは、WinForms と WPF は文字を打てるコンボボックス、Avalonia は `AutoCompleteBox` になります。打った文字で一覧の候補が絞られます。

日付と時刻のエディタが使う部品は次のとおりです。

| エディタ | WinForms | WPF | Avalonia |
|---|---|---|---|
| `"date"` | `DateTimePicker` | `DatePicker` | `CalendarDatePicker` |
| `"time"` | `DateTimePicker`（↑↓ のボタン付き） | 入力欄（`HH:mm`） | 入力欄（`HH:mm`） |
| `"datetime"` | `DateTimePicker` | `DatePicker` と入力欄 | `CalendarDatePicker` と入力欄 |

確定した値は、元の値と同じ形で入ります。

- 値が `DateTime`、`DateTimeOffset`、`TimeSpan`（.NET 8 以降では `DateOnly`、`TimeOnly` も）なら、その型のまま入ります。
  `"date"` で変えるのは日付だけで、時刻は元のまま残ります。`"time"` では日付が元のまま残ります。
- 値が文字なら、`"date"` は `yyyy-MM-dd`、`"time"` は `HH:mm`、`"datetime"` は `yyyy-MM-ddTHH:mm` の形の文字になります。
  ほかの形の文字の列では、`EditorParams` の `format` で形を決めます（下の表）。

ここにない名前を書いても、例外は起きません。ただし、その列は編集できません。
列を作るときに、`System.Diagnostics.Trace` で警告を書きます。Visual Studio のデバッガーの出力ウィンドウで見られます。

### エディタに渡す設定（EditorParams）

[!code-csharp[](../../../../samples/Docs/Shared/Features/EditingExamples.cs#params)]

次の画像は、サイズの列を編集している状態です。値は `"M"` ですが、一覧には「中」と出ます。

![サイズを一覧から選んでいる表](../images/features/editing-params.png)

| 設定の名前 | 使うエディタ | 意味 |
|---|---|---|
| `values` | `"list"` | 選べる値。配列か、値と表示する文字の辞書（`Dictionary<string, object?>`） |
| `valuesLookup` | `"list"` | true にすると、列にある値から一覧を作ります（`values` がないとき） |
| `freetext` | `"list"` | true にすると、一覧にない値も入力できます |
| `format` | `"date"`、`"time"`、`"datetime"` | 値が文字のときの形。`"dd/MM/yyyy"` のような書式、`"iso"`（ISO 8601）、`"x"`（1970 年からのミリ秒）。`yyyy`・`MM`・`dd`・`HH`・`mm`・`ss` が使えます |
| `min`、`max` | `"date"` | 選べる最も早い日と遅い日。`format` と同じ形で書きます |
| `min`、`max` | `"progress"`、`"range"` | 棒の左端と右端、スライダーの最小と最大。既定は 0 と 100。`"progress"` で書かないときは、`"progress"` の formatter の `min`・`max` を使います |
| `step` | `"range"` | スライダーの刻み。既定は 1 |
| `verticalNavigation` | `"date"`、`"time"`、`"datetime"` | ↑↓ キーの使い方。既定の `"editor"` では値を変えます。`"table"` にすると上下のセルに移ります |

`"tickCross"` には `trueValue` と `falseValue`（true と false の代わりに使う値）を渡せます。
たとえば `trueValue` が `"Y"`、`falseValue` が `"N"` なら、セルは `"Y"` と `"N"` で切り替わります。
値が `trueValue` のときだけ、チェックありとみなします。
片方だけ渡したときは、もう片方の状態は true か false になります。

`tristate` を true にすると、`"tickCross"` に 3 つ目の「空」の状態ができます。クリックか Space キーで、チェックあり → チェックなし → 空 → チェックあり の順に変わります。
空の状態は `indeterminateValue`（既定は `null`）として保存します。
値が `null`、空の文字、`indeterminateValue` のセルは、空の状態から始まります。
`null` のセルに何も出さないときは、`FormatterParams` の `allowEmpty` を true にします。

### 編集を始める操作

| 操作 | 動き |
|---|---|
| 編集できるセルをクリックする | 編集を始めます |
| Tab キーか Shift+Tab キーで編集できるセルに移る、またはコントロールの `FocusedCell` を設定する | 編集を始めます（既定の `EditTrigger.Focus` のときだけ） |
| セルを選んで F2 キーか Enter キーを押す | 編集を始めます |
| セルを選んで文字を打つ | 打った文字で値を置き換えて、編集を始めます。`"list"`、`"tickCross"`、`"star"`、`"progress"` の列では始まりません |
| `"tickCross"` のセルで Space キーを押す | true と false（または `trueValue` と `falseValue`）が切り替わります。`tristate` では空の状態も通ります |

クリックの代わりにダブルクリックで始めるには、`TableOptions.EditTriggerEvent` を変えます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/EditingExamples.cs#trigger)]

| `EditTriggerEvent` の値 | 編集を始める操作 |
|---|---|
| `EditTrigger.Focus`（既定） | セルにフォーカスが移ったとき: クリック、Tab キーか Shift+Tab キー、コードからのコントロールの `FocusedCell` の設定 |
| `EditTrigger.Click` | クリックだけ |
| `EditTrigger.DoubleClick` | ダブルクリック |

どの値でも、F2 キー、Enter キー、文字の入力で編集を始められます。
矢印キー、Page Up/Page Down キー、Home/End キーでセルを移っただけでは、編集は始まりません。
`EditTrigger.Focus` でも、`"tickCross"` のセルに移っただけでは値は変わりません。クリックするか、Space キー、F2 キー、Enter キーを押します。

### 編集中のキー操作

| キー | 動き |
|---|---|
| Enter | 確定します。`"textarea"` では改行で、確定は Ctrl+Enter です |
| Esc | 取り消して、元の値に戻します |
| Tab | 確定して、右にある編集できるセルの編集を始めます。行の右端では、次の行に移ります |
| Shift+Tab | 確定して、左にある編集できるセルの編集を始めます |
| ↑、↓ | 確定して、上か下のセルに移ります。そのセルが編集できれば、編集を始めます。`"textarea"` と `"list"` では使えません |

ほかのセルや見出しをクリックしたときと、エディタからフォーカスが離れたときも、確定します。

### 編集できるかどうかを決める

[!code-csharp[](../../../../samples/Docs/Shared/Features/EditingExamples.cs#editable)]

[!code-text[](output/editing-editable.txt)]

| `ColumnDefinition` の設定 | 意味 | 既定値 |
|---|---|---|
| `Editor` | エディタの名前（上の表） | なし（編集できない） |
| `EditorParams` | エディタに渡す設定 | なし |
| `Editable` | 編集できるか。`Editor` を書いた列だけに効きます | null（`Editor` があれば編集できる） |
| `EditableFunction` | セルごとに、編集できるかを返す関数。`Editable` より優先されます | なし |

セルが編集できるかは、`table.Edit.IsEditable(cell)` で調べられます。

### 編集のイベント

[!code-csharp[](../../../../samples/Docs/Shared/Features/EditingExamples.cs#events)]

| イベント | 起きるとき | 引数 |
|---|---|---|
| `table.Edit.CellEditing` | 編集を始めたとき | `e.Cell` |
| `table.CellValueChanged` | セルの値が変わったとき。編集のほか、コード、貼り付け、元に戻すでも起きます | `e.Cell`、`e.OldValue`、`e.NewValue`、`e.Source`（変わった理由） |
| `table.CellEdited` | 編集で値が変わったとき | `CellValueChanged` と同じ |
| `table.Edit.CellEditCancelled` | 編集を取り消したとき | `e.Cell` |
| `table.ValidationFailed` | 入力した値が条件に合わなかったとき（[入力チェック](validation.md)） | `e.Cell`、`e.Value`、`e.Errors` |

`e.Source` は `CellChangeSource` で、`Edit`（編集）、`Api`（コード）、`Paste`（貼り付け）、`History`（元に戻す・やり直し）のどれかです。

### コードから編集する

[!code-csharp[](../../../../samples/Docs/Shared/Features/EditingExamples.cs#code)]

上の 2 つのコードを動かしたときの出力です。

[!code-text[](output/editing-events.txt)]

イベントの順は、`CellEditing`、`CellValueChanged`、`CellEdited` です。
値を変えずに確定したときは、`CellEditing` の後に何も起きません。`CellEdited` も `CellEditCancelled` も起きません。

| メソッドとプロパティ | 意味 |
|---|---|
| `table.Edit.BeginEdit(セル)` | 編集を始めて、画面にエディタを出します。編集できないセルでは false を返します |
| `table.Edit.BeginEdit(セル, 文字)` | 文字を打って始めたのと同じように、編集を始めます |
| `table.Edit.Commit(値)` | 編集中の値を確定します。入力チェックで止められたときは false を返します |
| `table.Edit.Cancel()` | 編集を取り消します |
| `table.Edit.EditingCell` | 編集中のセル。編集していないときは null |
| `cell.SetValue(値)` | エディタを使わずに値を変えます。`CellEdited` は起きず、入力チェックもしません |
| `cell.IsEdited` | 編集で値が変わったことがあるか。`cell.ClearEdited()` で false に戻します |

セルは `row.GetCell("項目名")` で取り出します。

## 注意点

- 項目の型に変換できない文字（`int`・`decimal`・`DateTime` のプロパティや、その型の `DataTable` の列に `abc` など）を入れて確定すると、値は変わりません。
  エディタは開いたままになり、セルに入力エラーの印が付き、エラー `"type"`（`EditModule.TypeError`）で `ValidationFailed` が起きます。
  値を保てないので、`ValidationMode` が何でもこうなります。文字を直すか、Esc でキャンセルしてください。
- 日付の部品は、日付を OS の地域の形式（日本語の Windows なら `2026/12/26`）で出します。セルに出す形（`Formatter` や `format`）とは関係ありません。
- 日付と時刻のエディタで ↑↓ キーを押すと、値が変わります。時刻の入力欄では、カーソルが `:` より前なら時、後なら分が変わります。日付では 1 日ずつ変わります。
  `"datetime"` では、Tab キーで日付から時刻に移ります。時刻で Tab キーを押すと、次のセルに移ります。
- 日付と時刻のエディタを空にして確定すると、値が文字の列には空の文字、それ以外の列には null が入ります。WinForms では、部品の左のチェックを外すと空になります。
- `"star"` の星の数は、列の formatter が `"star"` ならその `stars`、そうでなければ 5 です。星の横（セルの空いた所）をクリックすると 0 になります。
- `"star"` と `"progress"` は、ほかのセルをクリックしたり、表の外にフォーカスが移ったり、↑↓ キーを押したりすると、取り消しになります（値は変わりません）。確定するのはクリック（`"star"`）、ドラッグを離す（`"progress"`）、Enter キー、Tab キーです。
- `"progress"` の値は、`min` から `max` までを 100 に分けた刻みになります（0〜100 なら整数）。元の値と同じ型（`int` など）で入ります。
- 時刻のエディタは秒を出しません。時と分を変えなければ、秒は元のまま残ります。
- `format` を書かずに、決まった形（`yyyy-MM-dd` など）でない文字の列を編集すると、エディタは空で開きます。
- `min` と `max` は `"date"` だけで効きます。
- 数値の列のエディタを空にして確定すると、0 が入ります（値が `int?` などの null にできる型なら null）。
- 編集で値が変わっても、並べ替えと絞り込みはやり直しません。
- 編集できるセルでは、1 回目のクリックでエディタが出て、2 回目のクリックはエディタに届きます。
  それでもダブルクリックすると `CellDoubleClick` と `RowDoubleClick` が起きます。エディタは開いたままです。
  開いているエディタの中でのダブルクリック（単語を選ぶときなど）でも起きます。
- `"tickCross"` の列では、`table.Edit.BeginEdit` を呼んでもエディタは出ません。値は `cell.SetValue` で変えてください。
- 見えていないセルの編集を `BeginEdit` で始めても、エディタは見えません。先にコントロールの `ScrollToRow` で行を表示します。
- Delete キーでセルの値を消す操作はありません。
- 編集した値は、行のデータ（`ItemsSource` や `DataSource` の項目）に直接入ります。
