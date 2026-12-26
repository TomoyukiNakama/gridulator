# 取り込み

## できること

CSV か JSON の文字を読み、表のデータを置き換えます。

- CSV の 1 行目が見出しなら、見出しの名前で、値を入れる列を決めます。
- 表のデータがクラス（たとえば `Product`）のときは、同じクラスのオブジェクトを作り、文字をプロパティの型（数値や日付）に変えて入れます。
- 読めなかったときは、表のデータを変えずに、理由をイベントで知らせます。

ファイルを開くのは、アプリのコードで行います。Gridulator は、読んだ文字を受け取ります。

## 最小のコード

`GridTable.Import` の `Import` に、CSV の文字を渡します。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ImportExamples.cs#csv)]

## 結果の画像

26 行あった商品の表が、CSV の 2 行に置き換わります。

![CSV から取り込んだ 2 行の表](../images/features/import-csv.png)

取り込んだ行のデータです。

[!code-text[](output/import-csv.txt)]

- 値を `"` で囲むと、値の中に `,` や改行を書けます。値の中の `"` は `""` と書きます。
- CSV にない列（分類と在庫）は、クラスの初期値（空の文字や 0）のままです。
- 価格の `"150"` は、`Price` プロパティの型の `decimal` に変わります。型に変えられない文字（数値の列の `"abc"` など）は、その値だけ入れずに初期値のままにします。

## よく使う設定

### ファイルから取り込む

[!code-csharp[](../../../../samples/Docs/Shared/Features/ImportExamples.cs#file)]

次は、壊れた JSON のファイルを読んだときの結果です。

[!code-text[](output/import-file.txt)]

- 利用者にファイルを選ばせるときは、UI の「開く」ダイアログ（WPF と WinForms は `OpenFileDialog`、Avalonia は `StorageProvider.OpenFilePickerAsync`）を使います。
- `Import` は、表のデータを置き換えたら `true` を返します。読めなかったときと、確かめる関数（下の `ImportDataValidator`）が断ったときは `false` を返し、`ImportError` イベントで理由を知らせます。このとき表のデータは変わりません。
- 置き換えた後に、`Imported` イベントが起きます。引数は新しいデータのオブジェクトです。

### Import の引数

| 引数 | 意味 | 既定値 |
|---|---|---|
| `content` | ファイルの文字 | なし |
| `format` | `"csv"` か `"json"`。`ImportModule.Importers` に足した名前も使えます。知らない名前は `ArgumentException` になります | `"csv"` |

### 読み方

- **CSV:** 値は `,` で区切り、行は改行（CR、LF、CRLF のどれでも）で区切ります。値はすべて文字として読みます。空の行と、先頭の BOM は読み飛ばします。
- **JSON:** オブジェクトの配列（`[{"Code":"N-001"}, ...]`）を読みます。キーは列の項目名です。数値と true / false は、JSON の値のまま読みます。配列でないときは読めません。
- **値の割り当て（CSV と、配列の配列の JSON）:**
  - 1 行目のすべての値が、どれかの列の題名（`Title`）なら、1 行目は見出しです。値は、見出しが名前を示す列に入ります。題名でなく項目名（`Field`）でも同じです。
  - そうでないときは、値を左から順に列へ入れます（隠した列も数えます）。1 行目の最初の値が最初の列の題名なら、1 行目は読み飛ばします。
  - `TableOptions.AutoColumns` が `true` のときは、1 行目を項目名にして、列も作ります。
- 値を配列で持っているときは、`ImportArray` に渡せます。CSV と同じように読みます。

### 値を直す、取り込む前に確かめる

[!code-csharp[](../../../../samples/Docs/Shared/Features/ImportExamples.cs#options)]

[!code-text[](output/import-options.txt)]

| `TableOptions` の設定 | 意味 | 既定値 |
|---|---|---|
| `ImportHeaderTransform` | CSV の見出しを直す関数。引数は見出しと、見出しの行全体。戻り値が新しい見出しです | なし |
| `ImportValueTransform` | CSV の値を直す関数。引数は値と、その行全体。戻り値が新しい値です | なし |
| `ImportDataValidator` | 取り込む前に、すべての行（項目名と値の辞書）を確かめる関数。`null` を返すと取り込み、文字を返すとそれを理由にして取り込みません | なし |

`ImportHeaderTransform` と `ImportValueTransform` は、JSON のオブジェクトの配列には使いません。

## 注意点

- 取り込みは、表のデータを置き換えます（`SetData` と同じ）。今の行に足すことはできません。
- 辞書のデータの表（クラスではない表）では、CSV の値は文字のまま入ります。数値や true / false にしたいときは、`ImportValueTransform` で変えます。
- Excel（xlsx）のファイルは読めません。
- ファイルを選ぶ画面は、Gridulator にはありません。ファイルはアプリで開きます。
