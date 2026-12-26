# 表示言語

## できること

- 表が自分で出す文言（ページ分けのボタンなど）を、日本語にします。
- 文言の一部を、自分で決めた文字に変えられます。
- 表を作った後に、言語を切り替えられます。

列の見出しやセルの値は、アプリが渡した文字をそのまま出します。表示言語では変わりません。

## 最小のコード

`TableOptions` の `Locale` に、言語の名前を書きます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/LocalizationExamples.cs#ja)]

この例の表は、分類でグループ化し、6 行ずつページに分け、商品名の列に見出しの絞り込みを付けています。

## 結果の画像

![日本語の文言の表。「絞り込み...」「(8 件)」「表示中 1-5 / 26 行」「最初」「前へ」「次へ」「最後」が出ている](../images/features/localization-ja.png)

`Locale` を書かないときは、英語です。

![英語の文言の表。「filter column...」「(8 items)」「Showing 1-5 of 26 rows」「First」「Prev」「Next」「Last」が出ている](../images/features/localization-default.png)

## よく使う設定

### 使える言語

| `Locale` の値 | 言語 |
|---|---|
| `null`（既定）、`"default"` | 英語 |
| `"ja"` | 日本語 |
| `TableOptions.SystemLocale`（`"system"`） | Windows（OS）の表示言語。`CultureInfo.CurrentUICulture` から決めます。日本語の OS なら日本語、訳のない言語なら英語になります |

- `"ja-JP"` のように `-` の付いた名前は、`-` の前の部分（`"ja"`）を使います。
- 大文字と小文字は区別しません。
- それ以外の名前（`"en"`、`"fr"` など）は、英語になります。

### 表示言語で変わる文言

| キー | 英語 | 日本語 | 出る所 |
|---|---|---|---|
| groups\|item | item | 件 | グループの見出し（行が 1 つのとき） |
| groups\|items | items | 件 | グループの見出し（行が 2 つ以上のとき） |
| pagination\|first | First | 最初 | ページ分けのボタン |
| pagination\|prev | Prev | 前へ | ページ分けのボタン |
| pagination\|next | Next | 次へ | ページ分けのボタン |
| pagination\|last | Last | 最後 | ページ分けのボタン |
| pagination\|first_title | First Page | 最初のページ | ボタンにマウスを置いたときの説明（ツールチップ） |
| pagination\|prev_title | Prev Page | 前のページ | 同上 |
| pagination\|next_title | Next Page | 次のページ | 同上 |
| pagination\|last_title | Last Page | 最後のページ | 同上 |
| pagination\|page_title | Show Page | ページを表示 | 数字のボタンのツールチップ（後ろにページの番号が付きます） |
| pagination\|counter\|showing | Showing | 表示中 | ページ分けの行数の表示 |
| pagination\|counter\|of | of | / | 同上 |
| pagination\|counter\|rows | rows | 行 | 同上 |
| pagination\|counter\|pages | pages | ページ | 同上 |
| pagination\|page_size | Page Size | 表示件数 | 1 ページの行数を選ぶ一覧の名前（`PaginationSizeSelector`） |
| pagination\|all | All | すべて | その一覧の選択肢 0（すべての行を 1 ページに出す） |
| headerFilters\|default | filter column... | 絞り込み... | 見出しの絞り込みの欄の、空のときの薄い文字 |

見出しの絞り込みの薄い文字は、列の `HeaderFilterPlaceholder` を書いたときは、そちらを使います。

この他に `data|loading`、`data|error` のキーもありますが、今の版では画面に出ません。

### 文言を自分で決める

言語ごとの文言は、`LocalizeModule.Languages` にあります（`LocalizeModule` は `Gridulator.Modules` 名前空間にあります）。
言語の名前をキーにした辞書で、値は「キー → 文言」の辞書です。
ここに新しい言語を足すと、その名前を `Locale` に書けます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/LocalizationExamples.cs#custom)]

![ページ分けのボタンが ≪ ‹ › ≫ の記号になった表](../images/features/localization-custom.png)

- 足した言語にないキーは、英語の文言を使います。日本語をもとにするときは、この例のように日本語の辞書を写してから変えてください。
- `Languages` は、アプリ全体で 1 つです。変えると、すべての表に効きます。表を作る前に変えてください。

### 表を作った後に切り替える

`GridTable` の `Localize` で切り替えます。切り替えると、すぐに表の文言が変わります。

| `Localize` のメンバー | 意味 |
|---|---|
| `SetLocale(言語の名前)` | 言語を切り替えます。名前の扱いは `Locale` と同じです |
| Locale | 今の言語の名前。英語のときは `"default"` |
| LocaleChanged | `SetLocale` で言語を切り替えたときに起きるイベント |
| `Text(キー)` | 今の言語の文言 |
| Culture | 今の言語に合う `CultureInfo`。英語（`"default"`）のときと、.NET がその名前のカルチャを作れないときは `null`。.NET 8 以降では、`"xx"` のように実在しないが形の正しい名前でもカルチャが作られ、`null` にならないことがある |

`Culture` は、文字の列の並べ替えで `SorterParams` の `locale` を `true` にしたときに、比べ方の言語として使います（[並べ替え](sorting.md)）。

## 注意点

- `Locale` を書かないと、パソコンの言語が日本語でも英語になります。パソコンの言語に合わせるときは `Locale = TableOptions.SystemLocale`、いつも日本語にするときは `Locale = "ja"` を書いてください。
- `TableOptions.SystemLocale` は、表を作ったとき（または `SetLocale` を呼んだとき）の言語を読みます。あとで Windows の言語を変えても、表は変わりません。
- 表示言語は、数値や日付の表示の形を変えません。
