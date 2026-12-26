# 行の選択

## できること

- 行をクリックして選びます。選んだ行は色が変わります。
- 選んだ行を、コードから取り出せます。コードから選ぶこともできます。
- 先頭にチェックボックスの列を出せます。
- 選べる行の数や、選べる行を決められます。
- 選んだ行が変わったことを、イベントで知れます。

行の選択は、既定では使えません。`SelectableRows` を `true` にすると使えます。

## 最小のコード

[!code-csharp[](../../../../samples/Docs/Shared/Features/SelectionExamples.cs#basic)]

## 結果の画像

![2 行目と 4 行目を選んだ表](../images/features/selection-basic.png)

この画像は、2 行目と 4 行目をクリックした後の状態です。

## よく使う設定

### マウスとキーボードでの選び方

選び方は `SelectableRowsRangeMode` で決めます。値は `"drag"`（既定）か `"click"` の文字です。

`"drag"` のとき:

| 操作 | 結果 |
|---|---|
| 行をクリック | その行の選択を切り替えます。他の行の選択はそのままです |
| Shift キーを押しながらドラッグ | なぞった行の選択を切り替えます |

`"click"` のとき（エクスプローラーの一覧に近い動きです）:

| 操作 | 結果 |
|---|---|
| 行をクリック | その行だけを選びます。他の行の選択は外れます |
| Ctrl キーを押しながらクリック | その行の選択を切り替えます |
| Shift キーを押しながらクリック | 前にクリックした行からその行までを選びます。他の行の選択は外れます。[固定した行](frozen-rows.md)があるときは、固定した行が先、その後にスクロールする行の順番です |

どちらのときも、次のキーが使えます。

| キー | 結果 |
|---|---|
| Ctrl + A | すべての行を選びます（絞り込んでいるときは、残っている行だけ） |
| Space | 今のセル（フォーカスのあるセル）の行の選択を切り替えます |

### チェックボックスの列

`Formatter` が `"rowSelection"` の列は、行ごとに選択のチェックボックスを出します。
この列には項目名（`Field`）を書きません。

[!code-csharp[](../../../../samples/Docs/Shared/Features/SelectionExamples.cs#checkbox)]

![先頭にチェックボックスの列がある表](../images/features/selection-checkbox.png)

- 行のチェックボックスをクリックすると、その行の選択を切り替えます。`SelectableRowsRangeMode` にかかわらず、他の行の選択はそのままです。
- 見出しのチェックボックスは、すべての行を選んでいるときにチェックが付きます。一部だけのときは「－」になります。
- 見出しのチェックボックスをクリックすると、1 行でも選んでいるときはすべて外します。1 行も選んでいないときは、すべての行を選びます。

### コードから選ぶ

選択の操作は、`GridTable` の `Selection` と、行（`Row`）にあります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/SelectionExamples.cs#code)]

| メンバー | 意味 |
|---|---|
| `Row.Select()`、`Selection.Select(行)` | 1 行を選びます |
| `Row.Deselect()`、`Selection.Deselect(行)` | 1 行の選択を外します |
| `Row.ToggleSelect()`、`Selection.Toggle(行)` | 1 行の選択を切り替えます |
| `Row.IsSelected` | その行を選んでいるか |
| `Selection.SelectRows(行の並び)` | 複数の行を選びます |
| `Selection.DeselectRows(行の並び)` | 複数の行の選択を外します |
| `Selection.SelectAll()` | すべての行を選びます（絞り込んでいるときは、残っている行だけ） |
| `Selection.DeselectAll()` | すべての選択を外します |
| `Selection.SelectedRows` | 選んでいる行。選んだ順に並びます |
| `Selection.GetSelectedData()` | 選んでいる行のデータ。選んだ順に並びます |
| `Selection.IsSelectable(行)` | その行を選べるか |

### 選んだ行が変わったことを知る

選んだ行が変わるたびに、`RowSelectionChanged` イベントが起きます。
`SelectRows` や `DeselectAll` で複数の行をまとめて変えたときは、イベントは 1 回です。

[!code-csharp[](../../../../samples/Docs/Shared/Features/SelectionExamples.cs#event)]

上の 2 つのコードを動かしたときの出力です。

[!code-text[](output/selection-code.txt)]

| `RowSelectionChangedEventArgs` | 意味 |
|---|---|
| `Selected` | 今選んでいるすべての行 |
| `Added` | 今回選ばれた行 |
| `Removed` | 今回選択が外れた行 |

### 選べる数と選べる行

[!code-csharp[](../../../../samples/Docs/Shared/Features/SelectionExamples.cs#options)]

この設定で、上から 6 行を順に選んだときの結果です。
在庫が 0 の「もも」は選べません。4 行目を選んだときに、最初の行が外れます。

[!code-text[](output/selection-options.txt)]

### 表全体の設定

| `TableOptions` の設定 | 意味 | 既定値 |
|---|---|---|
| `SelectableRows` | 行を選べるようにするか | `false` |
| `SelectableRowsMax` | 選べる行の数の上限。`null` は上限なし | `null` |
| `SelectableRowsRollingSelection` | 上限に達した後に選んだとき、最初に選んだ行を外すか。`false` なら、新しい行を選びません | `true` |
| `SelectableRowsCheck` | 行を選べるかを決める関数。`false` を返した行は選べません | なし（すべて選べる） |
| `SelectableRowsRangeMode` | マウスでの選び方（`"drag"` か `"click"`） | `"drag"` |
| `SelectableRowsPersistence` | 絞り込みで隠れた行の選択を残すか。`false` なら、隠れた行の選択を外します | `true` |

選んだ行の色は、`GridTable.Theme` の `RowSelectedBackground` で変えられます。

## 注意点

- `SelectableRows` が `false` のときは、コードから `Select` を呼んでも選びません。例外も起きません。
- `SetData` でデータを入れ直すと、選択はすべて外れます。このとき `RowSelectionChanged` が起きます。
- 行を消すと、その行の選択も外れます。
- 編集できるセルをクリックすると、行を選ぶのと同時に編集も始まります。
- 並べ替えても選択は変わりません。`SelectedRows` は表の並び順ではなく、選んだ順です。
- `SelectableRowsCheck` で選べない行があるとき、見出しのチェックボックスは選べる行だけを選びます。
  このとき見出しのチェックボックスは、チェックではなく「－」になります。もう一度クリックすると、選択を外します。
- 行の選択と [セルの範囲選択](ranges.md) は、同時には使えません。`SelectableRows` が `true` のあいだ、範囲選択は使えません。
