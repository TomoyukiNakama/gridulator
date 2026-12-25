# ページ分け

## できること

- 行を決まった数ずつページに分けて、1 ページずつ表示します。
- 表の下に、ページを移るボタンが出ます。
- 何行目を表示しているかを、表の下に出せます。
- 1 ページの行数を、表の下の一覧から利用者が選べるようにできます。
- コードからページを移ったり、1 ページの行数を変えたりできます。

ページ分けは、表に読み込んだデータを分けるだけです。サーバーからページごとにデータを読み込む機能はありません。

## 最小のコード

[!code-csharp[](../../../../samples/Docs/Shared/Features/PaginationExamples.cs#basic)]

## 結果の画像

![8 行ずつに分けた表の 2 ページ目。下にページのボタンと「Showing 9-16 of 26 rows」が出ている](../images/features/pagination-basic.png)

この画像は、「Next」ボタンを 1 回クリックした後の状態です。

表の下の右側に、ページを移るボタンが並びます。

| ボタン | 動き |
|---|---|
| First | 最初のページに移ります |
| Prev | 前のページに移ります |
| 数字 | そのページに移ります。今のページは赤い字になります |
| Next | 次のページに移ります |
| Last | 最後のページに移ります |

移れないボタン（最初のページでの First や Prev など）は、薄い色になり、押せません。
ボタンの文字は、表示言語で変わります（[表示言語](localization.md)）。

## よく使う設定

### 表全体の設定

| `TableOptions` の設定 | 意味 | 既定値 |
|---|---|---|
| `Pagination` | ページ分けをするか | `false` |
| `PaginationSize` | 1 ページの行数 | `10` |
| `PaginationInitialPage` | 最初に表示するページ。ページ数より大きいときは、最後のページになります | `1` |
| `PaginationButtonCount` | 数字のボタンをいくつまで出すか。今のページが真ん中に来るように出します | `5` |
| `PaginationCounter` | 表の下の左側に出す文字。`"rows"` は「Showing 9-16 of 26 rows」、`"pages"` は「Showing 2 of 4 pages」の形です。ほかの名前では何も出さず、`System.Diagnostics.Trace` で警告を書きます | `null`（出さない） |
| `PaginationSizeSelector` | 利用者が選べる、1 ページの行数の選択肢（下を見てください） | `null`（出さない） |

### 1 ページの行数を利用者が選ぶ

`PaginationSizeSelector` を設定すると、ページのボタンの左に「Page Size」の一覧が出ます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/PaginationExamples.cs#sizeselector)]

![8 行ずつに分けた表。First ボタンの前に「Page Size」と、8 と書かれた箱が出ている](../images/features/pagination-sizeselector.png)

箱をクリックすると、その上に選択肢の一覧が開きます。選択肢をクリックするか、上下の矢印キーで動かして Enter キーを押します。
Esc キーを押すか、一覧の外をクリックすると、何も変えずに閉じます。
利用者が選ぶと、1 ページ目に移り、`PageLoaded` イベントが起きます。

- 一覧の 0 は「All」と出ます。すべての行を 1 ページに出します。
- `PaginationSize` が一覧にないときは、一覧の先頭に足します。
- 空の一覧（`new List<int>()`）では、`PaginationSize` と、その 2 倍、3 倍、4 倍を出します。たとえば 8、16、24、32 です。
- 「Page Size」と「All」の文字は、表示言語で変わります（[表示言語](localization.md)）。

### コードからページを移る

ページの操作は、`GridTable` の `Pages` にあります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/PaginationExamples.cs#code)]

ページが変わるたびに、`PageLoaded` イベントが起きます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/PaginationExamples.cs#event)]

上の 2 つのコードを動かしたときの出力です。

[!code-text[](output/pagination-code.txt)]

| `Pages` のメンバー | 意味 |
|---|---|
| `Page` | 今のページ。最初のページが 1 です |
| `MaxPage` | ページの数 |
| `Size` | 1 ページの行数。0 はすべての行 |
| `SetPage(ページ)` | そのページに移ります。範囲の外なら `false` を返し、ページは変わりません |
| `NextPage()`、`PreviousPage()` | 次のページ、前のページに移ります。移れないときは `false` を返します |
| `SetPageSize(行数)` | 1 ページの行数を変えて、1 ページ目に移ります。0 にすると、すべての行を 1 ページに出します |
| `SetPageToRow(行)` | その行があるページに移ります。行が絞り込みで隠れているときは `false` を返します |
| `SetEnabled(true か false)` | ページ分けを途中で始めたり、やめたりします。始めると 1 ページ目になります |
| `IsEnabled` | ページ分けをしているか |

## 注意点

- 1 ページの行数には、[グループ](grouping.md)の見出しの行、グループの[集計行](calculations.md)、[ツリー表示](data-tree.md)の子の行も 1 行として数えます。
  このため、グループ化した表では、1 ページのデータの行が `PaginationSize` より少なくなります。
- 並べ替えや絞り込みをしても、今のページのままです。ページの数が減って今のページがなくなったときは、最後のページになります。このときは `PageLoaded` が起きません。
- `SetPageSize`（または「Page Size」の一覧）で行数を変えると、1 ページ目に移り、`PageLoaded` が起きます。
- `SetData` で新しいデータを読み込んだときと、`table.Groups.SetGroupBy` でグループ化を変えたときは、1 ページ目に戻ります。このときは `PageLoaded` が起きません。`ReplaceData` ではページは変わりません。
- `PageLoaded` は、表を作ったときには起きません。`SetPage` で今と同じページを指定したときは起きます。
- 表の上と下の集計行は、今のページだけでなく、すべてのページの行で計算します。
- `GetRows(RowRange.Display)` は、今のページの行だけを返します。すべての行がほしいときは `GetRows(RowRange.Active)`（絞り込み後の行）か `GetRows()` を使います。
