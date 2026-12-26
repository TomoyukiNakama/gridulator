# 絞り込み（フィルタ）

## できること

- 条件に合う行だけを表示します。条件に合わない行は、隠れるだけで消えません。
- 表を作ったときの絞り込みを決められます。
- コードから、条件を足したり、外したりできます。
- 条件は「項目名・比べ方・値」の組で書きます。自分で書いた関数でも絞り込めます。
- 「A または B」のような組み合わせも書けます。
- 見出しの下に入力欄（ヘッダフィルタ）を出して、利用者に絞り込ませることができます。

## 最小のコード

表を作ったときの絞り込みは、`InitialFilter` で決めます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FilteringExamples.cs#initial)]

`FilterSpec` の 1 つ目は列の項目名（`ColumnDefinition` の 2 つ目の引数）、2 つ目は比べ方、3 つ目は比べる値です。
比べ方の種類は、下の「[比べ方の種類](#比べ方の種類)」の表にあります。

複数の条件を書くと、**すべての条件に合う行**だけが残ります（「かつ」の組み合わせ）。

## 結果の画像

![分類が果物の行だけを表示した表](../images/features/filtering-initial.png)

## よく使う設定

### コードから絞り込む

絞り込みの操作は、`GridTable` の `Filter` にあります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FilteringExamples.cs#code)]

| メソッド | 意味 |
|---|---|
| `SetFilter(項目名, 比べ方, 値)` | 1 つの条件で絞り込みます。それまでのコードの絞り込みは消えます |
| `SetFilter(FilterSpec の並び)` | 複数の条件で絞り込みます。すべての条件に合う行が残ります |
| `SetFilter(関数)` | 関数で絞り込みます（下の「[関数で絞り込む](#関数で絞り込む)」） |
| `AddFilter(項目名, 比べ方, 値)` | 今の絞り込みに条件を足します |
| `RemoveFilter(項目名, 比べ方, 値)` | 3 つとも同じ条件を外します |
| `GetFilters()` | 今のコードの絞り込みを返します。`GetFilters(true)` は見出しの絞り込みも含めます |
| `ClearFilter()` | コードの絞り込みを外します。見出しの絞り込みは残ります |
| `ClearFilter(true)` | コードの絞り込みと、見出しの絞り込みの両方を外します |
| `Refresh()` | 今の条件で、絞り込みをやり直します |
| `SearchRows(項目名, 比べ方, 値)` | 表は変えずに、条件に合う行（`Row`）を返します |
| `SearchData(項目名, 比べ方, 値)` | 表は変えずに、条件に合う行のデータを返します |

`SetFilter`、`AddFilter`、`InitialFilter` に書く値は、項目と同じ型にしなくてもかまいません。
数値の列に文字の `"200"` を書いても、数値として比べます。

### 絞り込んだことを知る

絞り込むたびに、`DataFiltered` イベントが起きます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FilteringExamples.cs#event)]

上の 2 つのコードを動かしたときの出力です。
`SearchData` では、イベントは起きません。

[!code-text[](output/filtering-code.txt)]

`DataFiltered` は、次のときにも起きます。

- 行を足したとき（`AddRow` など）と、データを入れ替えたとき（`SetData`）
- 条件が何も変わらなかったとき（たとえば、ない条件を `RemoveFilter` したとき）

これは Tabulator と同じです。

並べ替えたときと、セルの値が変わったときには起きません。

### 比べ方の種類

比べ方は、名前（文字）で書きます。

| 名前 | 残る行 | 例 |
|---|---|---|
| `"="` | 値が等しい | `("Category", "=", "果物")` |
| `"!="` | 値が等しくない | `("Category", "!=", "果物")` |
| `"<"` | 値より小さい | `("Price", "<", 200)` |
| `"<="` | 値以下 | `("Price", "<=", 200)` |
| `">"` | 値より大きい | `("Price", ">", 400)` |
| `">="` | 値以上 | `("Price", ">=", 400)` |
| `"like"` | 値の文字を含む。大文字と小文字は区別しません | `("Name", "like", "ん")` |
| `"starts"` | 値の文字で始まる。大文字と小文字は区別しません | `("Code", "starts", "P-01")` |
| `"ends"` | 値の文字で終わる。大文字と小文字は区別しません | `("Code", "ends", "0")` |
| `"keywords"` | 空白で区切った言葉の、どれかを含む | `("Name", "keywords", "りんご バナナ")` |
| `"in"` | 値の配列のどれかと等しい | `("Category", "in", new[] { "飲料", "菓子" })` |
| `"regex"` | 正規表現に合う | `("Name", "regex", "^[ァ-ヶー]+$")` |
| `"smart"` | 入力欄向けの書き方（下の説明） | `("Price", "smart", ">400")` |
| `"smarter"` | `"smart"` を `AND` と `OR` でつないだもの | `("Name", "smarter", "りんご OR バナナ")` |

`"keywords"` には、4 つ目の引数（`ParamBag`）で次の設定を渡せます。

- `separator`: 言葉の区切り。既定は空白です。
- `matchAll`: true にすると、すべての言葉を含む行だけが残ります。

`"smart"` は、値の書き方で比べ方が変わります。

| 値 | 残る行 |
|---|---|
| `.` | 値がある |
| `!` | 値がない（null か空の文字） |
| `<100`、`<=100`、`>100`、`>=100` | 数値として比べて、条件に合う |
| `=果物` | 等しい |
| `ん ご`（空白で区切る） | すべての言葉を含む |
| それ以外 | その文字を含む（`"like"` と同じ） |

`"smarter"` の `AND` と `OR` は、大文字で書いてください。左から順に組み合わせます。

### 関数で絞り込む

`SetFilter` に関数を渡すと、行ごとにその関数を呼びます。
true を返した行が残ります。
1 つ目の引数は行のデータ、2 つ目は `SetFilter` の 2 つ目の引数に渡した設定（`ParamBag`）です。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FilteringExamples.cs#function)]

![在庫の金額が 1 万円以上の商品だけを表示した表](../images/features/filtering-function.png)

関数の条件を、ほかの条件と並べるときは、`FilterSpec.FromFunction(関数)` で `FilterSpec` を作ります。

### 「または」で組み合わせる

`FilterSpec.Or(...)` で作った条件は、中の条件の**どれか 1 つ**に合えば満たされます。
ほかの条件と並べると、「かつ」で組み合わさります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FilteringExamples.cs#or)]

![分類が菓子か在庫が 0 で、価格が 200 より安い商品を表示した表](../images/features/filtering-or.png)

### 比べ方を名前で登録する

`FilterModule.Filters` に関数を足すと、自分の比べ方を名前で使えます。
関数の引数は、条件の値、行の値、行のデータ、設定（`ParamBag`）の順です。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FilteringExamples.cs#register)]

[!code-text[](output/filtering-register.txt)]

### 見出しの入力欄で絞り込む（ヘッダフィルタ）

列に `HeaderFilter` を設定すると、見出しの下に入力欄が出ます。
利用者は、ここに入力したり、一覧から選んだりして絞り込みます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FilteringExamples.cs#header)]

次の画像は、分類で「果物」を選び、在庫に「10」と入力した状態です。

![見出しの下に入力欄がある表](../images/features/filtering-header.png)

`HeaderFilter` に使える名前です。

| 名前 | 入力欄 | 比べ方（`HeaderFilterFunc` を書かないとき） |
|---|---|---|
| `"input"` | 文字の入力欄 | `"like"`（含む） |
| `"textarea"` | 文字の入力欄 | `"like"`（含む） |
| `"number"` | 文字の入力欄 | `"="`（等しい） |
| `"list"` | 値の一覧から選ぶ | `"="`（等しい） |
| `"tickCross"` | ✔（true）と ✘（false）から選ぶ。一番上の空の項目を選ぶと絞り込みを外します | `"="`（等しい） |

`"select"` と `"autocomplete"` は `"list"` と同じです。
`"number"` の入力欄は、数字以外の文字も入力できます。

`"list"` の一覧には、ふつうは列にある値がすべて出ます。
一覧を決めるときは、`HeaderFilterParams` の `values` に配列を書きます。
一覧の先頭の空の行を選ぶと、その列の絞り込みが外れます。

| `ColumnDefinition` の設定 | 意味 | 既定値 |
|---|---|---|
| `HeaderFilter` | 入力欄の種類（上の表） | なし（入力欄を出さない） |
| `HeaderFilterPlaceholder` | 入力欄が空のときに出す文字 | `"filter column..."`（`TableOptions.Locale` が `"ja"` なら「絞り込み...」） |
| `HeaderFilterParams` | 入力欄に渡す設定。`values`（一覧の値） | なし |
| `HeaderFilterFunc` | 比べ方の名前（「[比べ方の種類](#比べ方の種類)」の表） | 上の表のとおり |
| `HeaderFilterFunction` | 自分で書いた比べ方。`HeaderFilterFunc` より優先されます | なし |
| `HeaderFilterFuncParams` | 比べ方に渡す設定 | なし |
| `HeaderFilterEmptyCheck` | 入力欄の値を「空」とみなすかを決める関数。空なら、その列の絞り込みを外します | null、空の文字、false は空。`"tickCross"` では true と false 以外が空 |

利用者の操作です。

- 入力欄をクリックすると、入力が始まります。
- 文字の入力欄では、入力が止まってから `HeaderFilterLiveFilterDelay`（既定は 300 ミリ秒）たつと絞り込みます。
- Enter キー、または入力欄の外をクリックすると、入力欄を閉じて、すぐに絞り込みます。
- Esc キーを押すと、入力欄を閉じて、入力を取り消します。入力した文字でもう絞り込んでいても、入力欄を開く前の値に戻ります。
- 一覧の入力欄（`"tickCross"` も同じ）では、選んだときにすぐ絞り込みます。Esc キーを押すと一覧を閉じて、値を選んだ後でも、入力欄を開く前の値に戻ります。

### 見出しの絞り込みをコードから扱う

[!code-csharp[](../../../../samples/Docs/Shared/Features/FilteringExamples.cs#headercode)]

[!code-text[](output/filtering-headercode.txt)]

| メソッド | 意味 |
|---|---|
| `SetHeaderFilterValue(列, 値)` | 入力欄に値を入れたのと同じように絞り込みます。null か空の文字で外れます |
| `GetHeaderFilterValue(列)` | 入力欄の今の値を返します |
| `GetHeaderFilters()` | 見出しの絞り込みを、`FilterSpec` の形で返します |
| `ClearHeaderFilter()` | 見出しの絞り込みをすべて外します |

列は `table.GetColumn("項目名")` で取り出します。

### 表全体の設定

| `TableOptions` の設定 | 意味 | 既定値 |
|---|---|---|
| `InitialFilter` | 表を作ったときの絞り込み | なし |
| `InitialHeaderFilter` | 表を作ったときの、見出しの入力欄の値。キーは項目名 | なし |
| `HeaderFilterLiveFilterDelay` | 文字の入力欄で、入力が止まってから絞り込むまでの時間（ミリ秒） | `300` |

## 注意点

- 絞り込んだ後に行の値が変わっても、絞り込みはやり直しません。条件に合わなくなった行も、表示されたままです。
  やり直すには `table.Filter.Refresh()` を呼びます。
- `ClearFilter()` では、見出しの絞り込みは外れません。両方を外すには `ClearFilter(true)` を使います。
- 存在しない比べ方の名前を書くと、`SetFilter` や `AddFilter` で `ArgumentException` が起きます。
  このとき、それまでの条件も表示も変わりません。
- 設定に書いた名前では、例外は起きません。`System.Diagnostics.Trace` で警告を書き（Visual Studio のデバッガーの出力ウィンドウで見られます）、次のようにします。
  - 存在しない `HeaderFilter` の名前: 入力欄を出しません。
  - 存在しない `HeaderFilterFunc` の名前: [ヘッダフィルタ](#見出しの入力欄で絞り込むヘッダフィルタ) の表の比べ方を使います。
  - `InitialFilter` の中の、存在しない比べ方の条件: その条件だけを使いません。
- `"in"` の値には配列を書きます。`"飲料|菓子"` のような文字を書くと、どの行も残らず、`System.Diagnostics.Trace` で警告を書きます。
- `"in"` は、数を型に関係なく値で比べます。`new[] { 100, 200 }`（`int`）は、`decimal` の列の `100m` に合います。文字と数は別物です。`new[] { "100" }` は数の `100` に合いません。
- 存在しない項目名を書いても例外は起きません。値がないものとして比べます。
- 絞り込みは、表の中で行を隠すだけです。`ItemsSource` や `DataSource` のコレクションの中身は変わりません。
