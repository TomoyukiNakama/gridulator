# セルの範囲選択

## できること

表計算ソフトのように、長方形のセルの範囲を選びます。

- マウスのドラッグや、Shift キーと矢印キーで範囲を選びます。Ctrl キーを押しながら選ぶと、範囲をいくつも選べます。
- 選んだ範囲を Ctrl+C でコピーし、Ctrl+V で範囲に貼り付けます。Delete キーで範囲の値を消すこともできます。
- 列の見出しや行番号の列で、列全体や行全体を選べます。
- 範囲の右下の点をドラッグして、値を隣のセルに広げられます。
- 範囲を、コードから作ったり読んだり、範囲だけを書き出したりできます。範囲が変わったことを、イベントで知れます。

範囲選択は、既定では使えません。`SelectableRange` を 1 以上にすると使えます。

## 最小のコード

[!code-csharp[](../../../../samples/Docs/Shared/Features/RangeExamples.cs#basic)]

## 結果の画像

![2 つの範囲を選んだ表](../images/features/range-basic.png)

この画像は、2 行目の商品名から 4 行目の価格までをドラッグし、Ctrl キーを押しながら 6〜7 行目の在庫をドラッグした後の状態です。

- 範囲の中のセルは色が変わり、範囲は青い線で囲まれます。
- 太い線で囲まれたセルが**アクティブセル**です。アクティブセルは、最後に選んだ範囲（**アクティブな範囲**）の、選び始めたセルです。Enter キーや文字の入力で編集するのは、このセルです。
- 範囲がかかる列は、見出しの色が変わります。

## よく使う設定

### マウスとキーボードでの選び方

| 操作 | 結果 |
|---|---|
| セルをクリック | そのセルだけの範囲になります。ほかの範囲は消えます |
| ドラッグ | 押したセルから、マウスの下のセルまでが範囲になります。表の外までドラッグすると、表がスクロールします |
| Shift キーを押しながらクリック | アクティブな範囲を、クリックしたセルまで広げます |
| Ctrl キーを押しながらクリック、ドラッグ | 範囲を足します。足した範囲がアクティブな範囲になります |
| 矢印キー | アクティブセルを 1 つ動かします。範囲は 1 つのセルになります |
| Shift + 矢印キー | アクティブな範囲を 1 セル広げます（狭めます） |
| Ctrl + 矢印キー | 値の入ったセルの続きの端まで飛びます。空のセルの隣からは、次に値の入ったセルまで飛びます |
| Ctrl + Shift + 矢印キー | Ctrl + 矢印キーで飛ぶ先まで、範囲を広げます |
| Page Up / Page Down、Home / End | 1 画面分、または行の先頭・最後へ動きます。Shift キーを押すと範囲を広げます。Ctrl + Home / End は先頭・最後の行です |
| Tab / Shift + Tab | 右・左のセルへ動きます。右端で Tab を押すと、表の外へフォーカスが移ります |
| Enter、F2 | アクティブセルの編集を始めます |

- 編集中に Enter キーで確定すると、下のセルへ動きます。Tab キーで右へ動きながら入力した後なら、Tab キーを押し始めた列の、次の行へ戻ります。Shift + Enter キーなら上へ動きます。
- 編集中に Tab キー、↑↓ キーで確定すると、範囲がその向きに動きます。次のセルの編集は始まりません。

### 見出しで列や行を選ぶ

`SelectableRangeColumns` と `SelectableRangeRows` を `true` にすると、見出しで列全体や行全体を選べます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/RangeExamples.cs#headers)]

次は、行見出し（左端の行番号の列）を 2 行目から 4 行目までドラッグした後の状態です。選んだ行の行見出しは青くなります。

![2〜4 行目の全体を選んだ表](../images/features/range-headers.png)

| 操作 | 結果 |
|---|---|
| 列の見出しをクリック | その列の全体（すべての行）を選びます。選んだ列の見出しは青くなります |
| 列の見出しの上をドラッグ | 押した列から、マウスの下の列までを選びます |
| 行見出しのセルをクリック、ドラッグ | その行の全体（行見出しの後のすべての列）を選びます |
| 行見出しの列の見出しをクリック | すべてのセルを選びます（`SelectableRangeColumns` も `true` のとき） |
| Shift キー、Ctrl キーを押しながら | セルと同じく、範囲を広げる、範囲を足す、になります |

- `SelectableRangeRows` が `true` のとき、表示している最初の列が行見出しになります。`RowHeader` で足した列がなければ、ふつうのデータの列が行見出しになります。範囲は行見出しの列から始まりません。
- 行全体を選んだ後の Shift + ←→、列全体を選んだ後の Shift + ↑↓ では、範囲は変わりません。
- 列全体を選んでいるあいだに、選んだ列の 1 つの幅を変えると、選んだ列がすべて同じ幅になります。
- `MovableColumns` が `true` のとき、選んである列の見出しをドラッグすると、列を動かします。動かした列が選ばれます。
- コードからは `SelectColumns`、`SelectRows`、`SelectAll` で選べます。

### コピー、貼り付け、消去

[!code-csharp[](../../../../samples/Docs/Shared/Features/RangeExamples.cs#paste)]

次は、2〜5 行目の在庫を選んで、「10」を貼り付けた後の状態です。

![在庫の 4 つのセルに 10 を貼り付けた表](../images/features/range-paste.png)

[!code-text[](output/range-paste.txt)]

- **Ctrl+C:** アクティブな範囲を、タブ区切りの文字でコピーします。見出しの行は入りません。表計算ソフトにそのまま貼り付けられます。
- **Ctrl+V:** アクティブな範囲に貼り付けます。
  - 範囲が 1 つのセルのときは、そのセルを左上にして、貼り付ける表の大きさのまま入れます。
  - 範囲が 2 つ以上のセルのときは、範囲いっぱいに入れます。貼り付ける表が範囲より小さいときは、値をくり返します（1 つの値なら、範囲のすべてのセルに同じ値が入ります）。
  - 文字はセルの値の型（数値や日付）に変えて入れます。変えられない文字のセルは、元の値のままです。
- **Delete、Backspace:** `SelectableRangeClearCells` が `true` のとき、アクティブな範囲の値を `SelectableRangeClearCellsValue` にします。
- `History` が `true` なら、貼り付けや消去を 1 回の「元に戻す」（Ctrl+Z）で範囲ごと戻せます。

### 範囲を書き出す

[書き出し](export.md) の `ExportOptions.Range` を `ExportRowRange.Range` にすると、アクティブな範囲の行と列だけを書き出します。

[!code-csharp[](../../../../samples/Docs/Shared/Features/RangeExamples.cs#export)]

[!code-text[](output/range-export.txt)]

- 行見出しの列（`RowHeader`）を書き出す設定にしているときは、その列を先頭に足します。外すには `ExportOptions.RowHeaders` を `false` にします。
- 列のグループの見出しは書きません。
- 範囲がないときは、行を書き出しません。CSV と JSON（`ToCsv`、`ToJson`）には、この設定はありません。

### フィルハンドルで値を広げる

`SelectableRangeFill` を `true` にすると、アクティブな範囲の右下に小さな点（**フィルハンドル**）が出ます。表計算ソフトと同じく、この点をドラッグすると、範囲の値を隣のセルに広げます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/RangeExamples.cs#fill)]

![2〜3 行目の分類を選び、右下に点が出た表](../images/features/range-fill.png)

- 上下左右のどれか 1 つの向きにだけ広げます。マウスが縦と横の両方にはみ出したときは、遠く離れた向きです（同じなら縦）。
- ドラッグ中は、広げる先が点線で囲まれます。マウスを離すと値が入り、広げた全体が 1 つの範囲になります。
- 範囲の値を、模様のようにくり返して入れます。たとえば「1、2」の 2 つのセルを下へ広げると「1、2、1、2…」、上へ広げると「…2、1、2、1、2」です。数を 1 つずつ増やすことはしません。
- 編集できないセル（`Editor` のない列など）には入れません。`History` が `true` なら、1 回の「元に戻す」で戻せます。値が変わると `RangeEdited` が起きます。

### 設定の一覧

| `TableOptions` の設定 | 意味 | 既定値 |
|---|---|---|
| `SelectableRange` | 同時に選べる範囲の数。超えると、いちばん古い範囲が消えます。`int.MaxValue` なら上限なし。`0` は範囲選択を使いません | `0` |
| `SelectableRangeClearCells` | Delete キーと Backspace キーで、アクティブな範囲の値を消します | `false` |
| `SelectableRangeClearCellsValue` | 消したセルに入れる値 | `null` |
| `SelectableRangeInitializeDefault` | データを読み込んだとき、最初のセルを範囲にします。`false` なら、利用者が選ぶまで範囲はありません | `true` |
| `SelectableRangeColumns` | 列の見出しのクリックで、列全体を選びます | `false` |
| `SelectableRangeRows` | 表示している最初の列を行見出しにして、そのセルのクリックで行全体を選びます | `false` |
| `SelectableRangeFill` | 範囲の右下にフィルハンドルを出します | `false` |
| `RowHeader` | 左端に足す行見出しの列の設定（[列の設定](columns.md#行見出しの列)）。`null` なら足しません | `null` |

範囲の色は `GridTheme` の `RangeBorder`（枠の線）、`RangeHeaderHighlightBackground` と `RangeHeaderHighlightText`（範囲がかかる列の見出しと行見出し）、`RangeHeaderSelectedBackground` と `RangeHeaderSelectedText`（全体を選んだ列の見出しと行見出し）で変えられます。範囲の中のセルの色は、行を選んだときと同じ `RowSelectedBackground` です。

### コードから範囲を扱う

範囲の操作は `GridTable.SelectRange` にあります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/RangeExamples.cs#api)]

[!code-text[](output/range-api.txt)]

| `SelectRangeModule` のメンバー | 意味 |
|---|---|
| `Ranges` | 選んでいる範囲（古い順） |
| `ActiveRange`、`ActiveCell` | アクティブな範囲と、アクティブセル |
| `AddRange(start, end)` | 範囲を足して、アクティブな範囲にします |
| `ResetRanges()` | すべての範囲を消して、最初のセルを範囲にします |
| `SelectColumns(first, last)`、`SelectRows(first, last)`、`SelectAll()` | 列全体、行全体、すべてのセルを選びます。ほかの範囲は消えます |
| `GetRangesData()` | すべての範囲の値 |
| `GetRanges(cell)`、`GetRanges(row)`、`GetRanges(column)` | そのセル・行・列にかかる範囲 |
| `RangeAdded`、`RangeChanged`、`RangeRemoved` | 範囲ができた、大きさや位置が変わった、消えたときのイベント |
| `RangeEdited` | `SetData` か `Fill` で範囲の値が変わったときのイベント |

範囲（`CellRange`）のおもなメンバーです。

| `CellRange` のメンバー | 意味 |
|---|---|
| `Top`、`Bottom`、`Left`、`Right` | 範囲の上下左右の位置（0 から数える） |
| `StartCell`、`EndCell` | 選び始めたセルと、その反対の角のセル |
| `GetCells()`、`GetRows()`、`GetColumns()`、`GetData()` | 範囲のセル、行、列、値 |
| `SetBounds(start, end)`、`SetStartBound`、`SetEndBound` | 範囲を動かします |
| `SetData(values)`、`Fill(value)` | 範囲に値を入れます。編集できないセル（`Editor` のない列など）は変えません |
| `ClearValues()` | 範囲の値を `SelectableRangeClearCellsValue` にします |
| `Remove()` | 範囲を消します |

## 注意点

- 範囲選択と行の選択（`SelectableRows`）は、同時には使えません。`SelectableRows` が `true` のあいだ、範囲選択は使えません。
- 範囲は、セルそのものではなく、行と列の**位置**を覚えます。並べ替えや絞り込みで行の並びが変わると、範囲は同じ位置の、別の行のセルにかかります。新しいデータを読み込むと、範囲は最初のセルに戻ります。
- 行の位置は、キーボードで動く順に数えます。固定した行が先で、その後に今のページの行です。グループの見出しと集計の行は数えません。
- 範囲選択を使うと、フォーカスのあるセル（`FocusedCell`）はいつもアクティブセルです。コードで `FocusedCell` を変えると、そのセルだけの範囲になります。
- Shift キーや Ctrl キーを押しながらのクリックと、ドラッグの終わりでは、編集を始めません。
- Delete キー（`ClearValues()`）と貼り付けは、編集できないセルの値も変えます。編集できるセルだけを変えたいときは、コードから `SetData` か `Fill` を使ってください。
- 消えた範囲（`IsRemoved` が `true`）のメソッドを呼ぶと、`InvalidOperationException` になります。
- 列の見出しのクリックは、列を選んだうえで、並べ替えもします。`SelectableRangeColumns` を使う表では、列の `HeaderSort` を `false` にしてください。
- フィルハンドルの色は、範囲の枠と同じ `RangeBorder` です。フィルハンドルを表の外までドラッグすると、範囲のドラッグと同じく表がスクロールします。
