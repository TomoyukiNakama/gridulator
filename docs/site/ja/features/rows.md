# 行の追加・削除・更新（コードから）

## できること

コードから、表の行を操作します。

- 行を足します。末尾、先頭、ある行の隣を選べます。
- 行の値を変えます。1 行ずつでも、まとめてでもできます。ある行は更新し、ない行は足すことも 1 回でできます。
- 行を消します。データをすべて入れ替えたり、空にしたりもできます。
- 行やデータを取り出します。すべての行、絞り込んだ後の行、表示している順の行を選べます。
- 足した行が見えるところまでスクロールします。

操作は、`Load` が返した表（`GridTable`）のメソッドで行います。
1 つの行は `Row` で表します。`Row.Data` は、その行のデータ（自分のクラスのオブジェクトや `Dictionary`）そのものです。

## 最小のコード

まず、行を見分ける項目を `Index` で決めておきます。
`Index` は、その行だけが持つ値の項目名です。ここでは商品のコード（`Code`）にします。

[!code-csharp[](../../../../samples/Docs/Shared/Features/RowsExamples.cs#options)]

行を足します。

[!code-csharp[](../../../../samples/Docs/Shared/Features/RowsExamples.cs#add)]

- `top: true` で先頭に、`top: false` で末尾に足します。書かないときは `TableOptions.AddRowPos` に従います。
- `AddData` は、`top: true` のときも、渡した順に行を並べます。戻り値の行も、渡した順です。
- `relativeTo` に行を渡すと、その行の隣に足します。先頭に足す指定（`top: true`、または `top` を書かずに `AddRowPos` が `Top`）なら前に、それ以外は後ろに足します。
- `GetRow(値)` は、`Index` の項目がその値の行を返します。見つからないときは `null` です。

## 結果の画像

![先頭に新商品D、E、B が並び、みかんの後に新商品C が入った表](../images/features/rows-add.png)

`AddData` で足した 2 行（新商品D、E）は、渡した順のまま先頭に並びます。
新商品C は、みかん（P-002）のすぐ後に入っています。
新商品A は末尾にあるので、この画像には写っていません。

## よく使う設定

### 値を変える

[!code-csharp[](../../../../samples/Docs/Shared/Features/RowsExamples.cs#update)]

[!code-text[](output/rows-update.txt)]

- 変える値は、項目名と値の `Dictionary` で渡します。渡さなかった項目は変わりません。
- 値は、プロパティの型に変換してから入れます。上の例の `"250"`（文字）は、`decimal` の 250 になります。
- `UpdateData` は、それぞれの `Dictionary` の中の `Index` の項目（ここでは `Code`）で行を探します。
  見つからなかったものは無視します。戻り値は、変えた行の一覧です。
- 1 つのセルだけを変えるときは、`Cell.SetValue(値)` も使えます（`row.GetCell("Price")!.SetValue(500)`）。

### ある行は更新し、ない行は足す

`UpdateOrAddData` は `UpdateData` と同じように行を更新します。どの行にも当たらなかったものは、新しい行として足します。

[!code-csharp[](../../../../samples/Docs/Shared/Features/RowsExamples.cs#upsert)]

[!code-text[](output/rows-replace.txt)]

- 行は、`UpdateData` と同じく `Index` の項目で探します。`Index` の項目がないものは、いつも足します。
- 新しい行のデータは、`CreateDataObject` と同じように、今の行と同じクラス（ここでは `Product`）で作ります。
  文字の値は、プロパティの型に変換します（`"150"` は `decimal` の 150 になります）。
  変換できない値は飛ばし、そのプロパティは新しいオブジェクトの最初の値のままです。
  更新する行では、`UpdateRow` と同じく、変換できない値は例外になります。
- 新しい行は `TableOptions.AddRowPos` の位置（既定は最後）に足します。
  1 行ずつ足すので、`AddRowPosition.Top` のときは、新しい行が逆の順で先頭に並びます。
- 戻り値は、更新した行と足した行です。渡した順に並びます。

### 消す・入れ替える

[!code-csharp[](../../../../samples/Docs/Shared/Features/RowsExamples.cs#delete)]

[!code-csharp[](../../../../samples/Docs/Shared/Features/RowsExamples.cs#setdata)]

[!code-text[](output/rows-delete.txt)]

| メソッド | 意味 |
|---|---|
| `DeleteRow(行)`、`Row.Delete()` | 1 行消します |
| `SetData(データ)` | 今の行をすべて消し、渡したデータで作り直します。表は先頭までスクロールし、ページ分けは 1 ページ目に戻ります |
| `ReplaceData(データ)` | `SetData` と同じです。ただし、スクロール位置と今のページはそのままです |
| `ClearData()` | すべての行を消します。表が変えられるコレクションを追いかけているときは、コレクションも空にします（下を見てください） |

`ReplaceData` は、データベースなどからデータを時々読み直すときに便利です。使う人は、見ていた場所を見失いません。

[!code-csharp[](../../../../samples/Docs/Shared/Features/RowsExamples.cs#replacedata)]

- `SetData` でも `ReplaceData` でも、今の並べ替え、絞り込み、グループ分けが新しい行に効きます。
- どちらも、すべての行を作り直します。`Index` で行を対応づけないので、行の選択と元に戻す履歴は消えます。
  ほかの行を残したいときは、`UpdateData` か `UpdateOrAddData` を使ってください。
- `ReplaceData` の後に今のページがなくなった（行が減った）ときは、最後のページを表示します。
- `TableOptions.AutoColumns = true` のとき、`SetData` は列が 1 つもなければ列を作ります。`ReplaceData` は列を作りません。

### 行とデータを取り出す

[!code-csharp[](../../../../samples/Docs/Shared/Features/RowsExamples.cs#get)]

[!code-text[](output/rows-get.txt)]

| メソッド・プロパティ | 返すもの |
|---|---|
| `GetRows(RowRange.All)` | すべての行。読み込んだ順（足した行は、足した位置）です。引数を書かないときもこれです |
| `GetRows(RowRange.Active)` | 絞り込みを通った行。並べ替えた順です |
| `GetRows(RowRange.Display)` | 表示している順の行。ページ分けのときは今のページだけ、グループ分けのときは開いているグループの行です |
| `GetData(activeOnly)` | 行のデータの一覧。`activeOnly: true` で、絞り込みを通ったものだけを並べ替えた順で返します |
| `GetDataCount(activeOnly)` | 行の数。`activeOnly: true` で、絞り込みを通った行の数です |
| `GetRow(値)` | `Index` の項目がその値の行。なければ `null` |
| `Row.Index` | その行の `Index` の項目の値 |
| `Row.Position` | 表示の順番（1 から）。表示していない行は 0 |
| `Row.GetValue(項目名)` | その行の値 |

### 足した行までスクロールする

スクロールは、表ではなくコントロール（`GridControl`）のメソッドで行います。
WinForms、WPF、Avalonia のどれでも、書き方は同じです。

[!code-csharp[](../../../../samples/Docs/Gridulator.Docs.Wpf/Features/RowsFeatureWindow.cs#scroll)]

| `ScrollPosition` | 行をどこに出すか |
|---|---|
| `Nearest`（既定） | 見えていなければ、見える所まで最小限スクロールします |
| `Top` | 一番上 |
| `Center` | 真ん中 |
| `Bottom` | 一番下 |

絞り込みで外れている行や、別のページの行など、表示していない行を渡したときは、何もしません。

### 行の変化を知らせるイベント

[!code-csharp[](../../../../samples/Docs/Shared/Features/RowsExamples.cs#events)]

行を足し、値を変え、消したときの出力です。

[!code-text[](output/rows-events.txt)]

| イベント | 起きるとき |
|---|---|
| `RowAdded` | 行を足したとき（`AddRow`、`AddData`、`UpdateOrAddData`、貼り付け、コレクションへの追加） |
| `RowUpdated` | `UpdateRow`、`UpdateData`、`UpdateOrAddData`、`Row.Update` で値を変えたとき。連動しているコレクションの項目の値が変わったときも起きます |
| `RowDeleted` | 行を消したとき |
| `DataChanged` | データが変わるたび（読み込み、追加、変更、削除、編集） |
| `DataLoaded` | `SetData`、`ReplaceData`、`ClearData` でデータを読み込んだとき |
| `CellValueChanged` | `Cell.SetValue`、編集、範囲の貼り付け（`ClipboardPasteAction = "range"`）でセルの値が変わったとき。`UpdateRow` では起きません |

### 連動しているコレクションへの反映

`ItemsSource`（WinForms では `DataSource`）や `TableOptions.Data` に `ObservableCollection` などを渡しているときは、
`AddRow` と `DeleteRow` の結果がコレクションにも入ります。
`UpdateRow` の値は、項目のオブジェクトに直接入ります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/RowsExamples.cs#writeback)]

[!code-text[](output/rows-writeback.txt)]

`SetData` と `ReplaceData` は、コレクションを変えません。
表は新しいデータに切り替わり、それまでのコレクションを追いかけなくなります。
新しいデータが `ObservableCollection` などのときは、それからはそのコレクションを追いかけます。
`ClearData` は、表が変えられるコレクション（読み取り専用でない `ObservableCollection`、`BindingList`、`DataView`）なら、コレクションを空にして、そのまま追いかけます。
`UpdateOrAddData` で足した行は、`AddRow` と同じくコレクションにも入ります。
詳しくは [データ連動](binding.md) を見てください。

### 表全体の設定

| `TableOptions` の設定 | 意味 | 既定値 |
|---|---|---|
| `Index` | 行を見分ける項目の名前。`GetRow`、`UpdateData`、`UpdateOrAddData`、貼り付けの `"update"` で使います | `"id"` |
| `AddRowPos` | `top` を書かないときに、行を足す位置（`AddRowPosition.Bottom` か `Top`）。`UpdateOrAddData` と貼り付けでも使います | `AddRowPosition.Bottom` |

## 注意点

- `Index` の既定は `"id"` です。データに `id` という項目がないときは、`Index` を設定してください。
  設定しないと、どの行の `Index` も `null` になり、`GetRow` や `UpdateData` で行を見つけられません。
  `GetRow(null)` は、いつも `null` を返します。
- `GetRows()` は、どの `RowRange` でも一覧の写しを返します。`foreach` で回しながら行を消せます。
- 並べ替えや絞り込みをしているときは、足した行もその並べ替えと絞り込みに従います。
  `top: true` で足しても、画面の先頭に出るとは限りません。
- `UpdateRow`、`UpdateData`、`UpdateOrAddData` で値を変えても、並べ替えと絞り込みはやり直しません。
