# 書き出し

## できること

表の行を、CSV、JSON、JSON Lines、HTML の文字か、Excel（xlsx）のファイルにします。

- 書き出すのは、絞り込みと並べ替えの後の行です。好きな行だけを渡すこともできます。
- 列ごとに、書き出すかどうかと、書き出す値の形を決められます。
- 見出し・グループ・計算の行を含めた「書き出す表のデータ」も受け取れます。PDF など、Gridulator が書かない形式は、これを使ってアプリで書きます。

Gridulator が作るのは文字かバイト列です。ファイルへの保存は、アプリのコードで行います。

## 最小のコード

`GridTable.Export` の `ToCsv` で、CSV の文字を作ります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ExportExamples.cs#csv)]

## 結果の画像

次の表（菓子だけに絞り込み、価格の高い順に並べたもの）を書き出します。

![菓子の 5 行を価格の高い順に並べた表](../images/features/export-csv.png)

書き出した CSV です。

[!code-text[](output/export-csv.txt)]

- 1 行目は、列の見出しです。
- 値はすべて `"` で囲みます。値の中の `"` は `""` にします。
- 行は改行（`\n`）で区切ります。最後の行の後に改行は付きません。
- 値は、表示の書式（`Formatter`）をかける前の値です。たとえば価格の列に `money` の書式を付けても、`¥360` ではなく `360` と書き出します。

## よく使う設定

### ファイルに保存する

[!code-csharp[](../../../../samples/Docs/Shared/Features/ExportExamples.cs#file)]

[!code-text[](output/export-file.txt)]

`bom: true` にすると、文字の先頭に BOM（`EF BB BF`。UTF-8 であることを表す印）が付きます。
日本語の CSV を Excel で開くときに、文字化けしなくなります。

保存する場所は、アプリで決めます。
利用者に選ばせるときは、UI の「名前を付けて保存」ダイアログ（WPF と WinForms は `SaveFileDialog`、Avalonia は `StorageProvider.SaveFilePickerAsync`）を使います。

### ToCsv の引数

| 引数 | 意味 | 既定値 |
|---|---|---|
| `rows` | 書き出す行 | `null`（絞り込みを通った行を、並べ替えた順で） |
| `delimiter` | 値の区切り文字。タブ区切りにするなら `"\t"` | `","` |
| `bom` | 先頭に BOM を付けるか | `false` |

### JSON

`ToJson` で、JSON の配列の文字を作ります。
1 つの行が 1 つのオブジェクトになり、キーは列の項目名です。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ExportExamples.cs#json)]

[!code-text[](output/export-json.txt)]

| 引数 | 意味 | 既定値 |
|---|---|---|
| `rows` | 書き出す行 | `null`（絞り込みを通った行を、並べ替えた順で） |
| `indent` | 改行と字下げ（タブ）を入れて読みやすくするか。`false` なら 1 行にします | `true` |

数値と true / false は、JSON の数値と真偽値になります。日時は文字（`"2020-02-17T00:00:00.0000000"` の形）になります。

### JSON Lines

`ToJsonLines` は、1 行に 1 つの JSON オブジェクトを書きます（JSON Lines という形式）。
列とキーは `ToJson` と同じです。引数の `rows` も `ToJson` と同じです。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ExportExamples.cs#jsonl)]

[!code-text[](output/export-jsonl.txt)]

### Excel（xlsx）

`ToXlsx` で、Excel のファイルの中身（バイト列）を作ります。
ほかのライブラリは要りません。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ExportExamples.cs#xlsx)]

[!code-text[](output/export-xlsx.txt)]

- 値は型のまま書きます。数値は数値、`true` / `false` は Excel の TRUE / FALSE、日付と時刻は Excel の日付になります。それ以外は文字です。
- 1 行目は見出しです。列のグループ（[列](columns.md)）があると見出しは 2 行以上になり、グループの見出しはセルを結合します。
- 行をグループに分けていると、グループの見出しの行も書きます。計算の行（[計算](calculations.md)）も書きます。
- 列の幅は、表の列の幅に合わせます。
- 表示の書式（`Formatter`）は使いません。色や罫線も付けません。日付の表示形式だけを付けます。
- 保存先が `Stream` のとき（Avalonia の `StorageProvider` など）は、`WriteXlsx(stream)` で直接書けます。`stream` は閉じません。

| 引数 | 意味 | 既定値 |
|---|---|---|
| `options` | 書き出す行と、含めるもの（下の `ExportOptions`） | `null`（すべて既定） |
| `sheetName` | シートの名前。1〜31 文字で、`: \ / ? * [ ]` は使えません。使えない名前は `ArgumentException` になります | `"Sheet1"` |

### HTML

`ToHtml` で、HTML の `<table>` の文字を作ります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ExportExamples.cs#html)]

[!code-text[](output/export-html.txt)]

- セルには、画面と同じ形の文字（表示の書式をかけた文字）を書きます。`<` や `&` は `&lt;` や `&amp;` に置き換えます。
- 書式をかける前の値を書くときは、`new ExportOptions { FormatCells = false }` を渡します。
- 列のグループは `colspan` と `rowspan` で表します。グループの見出しと計算の行も書きます。
- スタイル（色や罫線）は書きません。行には `tabulator-print-table-row`（グループの行は `tabulator-print-table-group`、計算の行は `tabulator-print-table-calcs`）のクラスが付くので、スタイルシートで見た目を決められます。
- `<table>` だけを返します。ファイルにするときは、`<html>` や `<meta charset="utf-8">` をアプリで足します。

### 書き出す表のデータ（PDF などに使う）

`GetExportList` は、xlsx と HTML に書き出すのと同じ行とセルを返します。
PDF のように Gridulator が書かない形式は、これを好きなライブラリに渡して作ります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ExportExamples.cs#list)]

[!code-text[](output/export-list.txt)]

`ExportRow` は 1 つの行です。

| プロパティ | 意味 |
|---|---|
| `Kind` | 行の種類。`Header`（見出し）、`Group`（グループの見出し）、`Calc`（計算）、`Row`（データ） |
| `Cells` | セル。1 つの列に 1 つの枠があり、`i` 番目の枠は `i` 番目の列です。ほかのセルにまたがって覆われた枠は `null` です |
| `Source` | 元の行（`Row`、`GroupRow`、`CalcRow`）。見出しの行は `null` |
| `Indent` | 深さ。グループの行はグループの階層、データの行はツリーの階層。それ以外は 0 |

`ExportCell` は 1 つのセルです。

| プロパティ | 意味 |
|---|---|
| `Value` | 値。見出しは題名、グループはグループの値、計算は計算の結果、データは `Accessor`（`type` は `"download"`）を通した値 |
| `Text` | 画面と同じ形の文字。データは列の書式、計算は計算の書式をかけた文字 |
| `Column` | 列。グループの行のセルは `null` |
| `ColumnSpan` / `RowSpan` | 横・縦にいくつのセルにまたがるか。列のグループの見出しやグループの行は 2 以上になります |

### ExportOptions

`GetExportList`、`ToHtml`、`ToXlsx` に渡す設定です。

| 設定 | 意味 | 既定値 |
|---|---|---|
| `Range` | 書き出す行。`Active`（絞り込みを通ったすべてのページの行）、`Display`（今のページの行）、`Selected`（選んだ行）、`All`（絞り込みに関係なくすべての行）、`Range`（[セルの範囲選択](ranges.md)のアクティブな範囲の行と列） | `Active` |
| `RowHeaders` | 行見出しの列（`TableOptions.RowHeader`）を含めるか。行見出しの列も、ほかの列と同じく、項目名（`Field`）があるか `Download` が `true` のときだけ書き出します | `true` |
| `ColumnHeaders` | 見出しの行を含めるか | `true` |
| `ColumnGroups` | 列のグループの見出しを含めるか。`false` なら、列の題名の 1 行だけにします | `true` |
| `RowGroups` | グループの見出しの行を含めるか | `true` |
| `ColumnCalcs` | 計算の行を含めるか | `true` |
| `DataTree` | ツリーの子の行を含めるか。`false` なら一番上の行だけにします | `true` |
| `FormatCells` | `ToHtml` で、書式をかけた文字を書くか。`false` なら値を書きます | `true` |

- `Active` と `Display` では、閉じたグループの中の行は書き出しません。画面と同じです。
- 固定した行（[行の固定](frozen-rows.md)）は、先頭に書き出します。

### 列ごとの設定

[!code-csharp[](../../../../samples/Docs/Shared/Features/ExportExamples.cs#columns)]

[!code-text[](output/export-columns.txt)]

| `ColumnDefinition` の設定 | 意味 | 既定値 |
|---|---|---|
| `Download` | 書き出すか（CSV、JSON、xlsx、HTML のすべて）。`null` は、表示していて項目名がある列だけ書き出します。`true` は、隠していても必ず書き出します。`false` は書き出しません。クリップボードのコピーでも `false` の列は除きます | `null` |
| `TitleDownload` | CSV の見出しに `Title` の代わりに使う文字。JSON のキーは項目名のままです | `null`（`Title` を使う） |
| `Accessor` | 書き出す値を変える関数。3 つ目の引数 `type` は、書き出しでは `"download"`、クリップボードでは `"clipboard"` です | なし |
| `AccessorParams` | `Accessor` の 4 つ目の引数に渡す設定 | なし |

- 隠している列（`Visible = false` や `Column.Hide()`）は、CSV にも JSON にも書き出しません。ただし `Download = true` の列は書き出します。
- 項目名のない列は、書き出しません。ただし `Download = true` の列は書き出します。そのとき CSV の値は空になり、JSON にはキーを出しません。
- `Download = true` にしても、隠している列はクリップボードのコピーには入りません。
- `Accessor` を書かないと、日時は `2020-02-17T00:00:00.0000000` の形になります。表の表示と同じ形にしたいときは、上の例のように `Accessor` で文字にします。

## 注意点

- JSON（`ToJson`）は、CSV と同じ列を書き出します。キーは見出しではなく、項目名です。
- PDF への書き出しは、Gridulator ではしません。`GetExportList` の結果を、PDF のライブラリに渡して作ります。
- CSV、JSON、JSON Lines は、データの行だけを書きます。グループの見出しと計算の行は書きません。
- 表示の書式（`Formatter`）は、HTML の書き出しにだけ使います。CSV、JSON、xlsx に書き出す値の形は `Accessor` で決めます。
- ファイルを読み込んで表にするときは、[取り込み](import.md)を見てください。

次は、在庫の列を `Download = false` に、価格の列を `Visible = false` にした表を書き出した結果です。

[!code-text[](output/export-json-columns.txt)]
