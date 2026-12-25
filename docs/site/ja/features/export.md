# 書き出し

## できること

表の行を、CSV か JSON の文字にします。

- 書き出すのは、絞り込みと並べ替えの後の行です。好きな行だけを渡すこともできます。
- 列ごとに、書き出すかどうかと、書き出す値の形を決められます。

Gridulator が作るのは文字だけです。ファイルへの保存は、アプリのコードで行います。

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

### 列ごとの設定

[!code-csharp[](../../../../samples/Docs/Shared/Features/ExportExamples.cs#columns)]

[!code-text[](output/export-columns.txt)]

| `ColumnDefinition` の設定 | 意味 | 既定値 |
|---|---|---|
| `Download` | CSV と JSON に書き出すか。`null` は、表示していて項目名がある列だけ書き出します。`true` は、隠していても必ず書き出します。`false` は書き出しません。クリップボードのコピーでも `false` の列は除きます | `null` |
| `TitleDownload` | CSV の見出しに `Title` の代わりに使う文字。JSON のキーは項目名のままです | `null`（`Title` を使う） |
| `Accessor` | 書き出す値を変える関数。3 つ目の引数 `type` は、CSV と JSON では `"download"`、クリップボードでは `"clipboard"` です | なし |
| `AccessorParams` | `Accessor` の 4 つ目の引数に渡す設定 | なし |

- 隠している列（`Visible = false` や `Column.Hide()`）は、CSV にも JSON にも書き出しません。ただし `Download = true` の列は書き出します。
- 項目名のない列は、書き出しません。ただし `Download = true` の列は書き出します。そのとき CSV の値は空になり、JSON にはキーを出しません。
- `Download = true` にしても、隠している列はクリップボードのコピーには入りません。
- `Accessor` を書かないと、日時は `2020-02-17T00:00:00.0000000` の形になります。表の表示と同じ形にしたいときは、上の例のように `Accessor` で文字にします。

## 注意点

- JSON（`ToJson`）は、CSV と同じ列を書き出します。キーは見出しではなく、項目名です。
- Excel（xlsx）、PDF、HTML への書き出しは、未対応です。
- ファイルを読み込んで表にする機能（インポート）は、未対応です。
- 表示の書式（`Formatter`）は、書き出しには使いません。書き出す値の形は `Accessor` で決めます。

次は、在庫の列を `Download = false` に、価格の列を `Visible = false` にした表を書き出した結果です。

[!code-text[](output/export-json-columns.txt)]
