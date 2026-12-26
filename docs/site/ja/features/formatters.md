# 表示の書式

## できること

- セルの値を、そのままではなく、見やすい形にして表示できます。この仕組みを書式（formatter）と呼びます。
- 金額を `¥1,200` の形にする、日時の形を決める、true と false を印で出す、などの書式が組み込まれています。
- 数値を棒グラフや星の数で表すなど、図形で表示する書式もあります。
- 関数を書いて、セルごとに文字や色を決められます。

書式が変えるのは表示だけです。行のデータの値は変わりません。並べ替えや絞り込みは、元の値で行います。

## 最小のコード

列の `Formatter` に書式の名前を書きます。書式の設定は `FormatterParams` に書きます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FormattersExamples.cs#basic)]

`FormatterParams` は `ParamBag` です。`ParamBag` は、名前と値の組を入れる辞書です。
`With(名前, 値)` で組を足し、続けて書けます。

## 結果の画像

![価格は ¥360 の形、発売日は 2020/02/17 の形、販売中止は緑のチェックか赤いバツで出た表](../images/features/formatters-basic.png)

## よく使う設定

### 列ごとの設定

| `ColumnDefinition` の設定 | 意味 | 既定値 |
|---|---|---|
| `Formatter` | 書式の名前（下の表） | なし（`"plaintext"` と同じ） |
| `FormatterParams` | 書式に渡す設定 | なし |
| `FormatterFunction` | 自分で書いた書式。`Formatter` より優先されます | なし |

### 文字で表す書式

| 名前 | 表示 | 主な `FormatterParams` |
|---|---|---|
| `"plaintext"` | 値を文字にして出します。`Formatter` を書かないときもこれです | |
| `"money"` | 金額の形にします。数値でない値は、そのまま出します | `symbol`（通貨の記号）、`symbolAfter`（true で記号を後ろに）、`precision`（小数のけた数。既定は 2）、`thousand`（3 けたの区切り。既定は `","`。false で区切らない）、`decimal`（小数点。既定は `"."`）、`negativeSign`（負の数の印。既定は `"-"`。true でかっこで囲む） |
| `"datetime"` | 日時の形を決めて出します | `outputFormat`（出す形。既定は `dd/MM/yyyy HH:mm:ss`）、`inputFormat`（値が文字のときの形。既定は `yyyy-MM-dd HH:mm:ss`。`"iso"` も使えます）、`invalidPlaceholder`（日時として読めない値のときに出す文字） |
| `"datetimediff"` | 基準の日時との差を出します（値 − 基準。小数は切り捨て） | `date`（基準の日時。既定は今）、`unit`（`"days"`、`"hours"` など。既定は `"days"`）、`suffix`（true で単位の名前を後ろに付ける）、`inputFormat` |
| `"lookup"` | 値を、`FormatterParams` に書いた文字に置き換えます。ない値は空になります | 値（文字にしたもの）と、出す文字の組 |
| `"link"` | 下線付きのリンクの形で出します | `urlPrefix`（値の前に付けて URL にする）、`url`（決まった URL）、`urlField`（URL を取り出す項目名）、`label`（決まった文字）、`labelField`（出す文字を取り出す項目名） |
| `"textarea"` | 文字を、セルの幅で折り返して出します | |
| `"html"` | HTML のタグを取り除き、文字だけを出します。`&amp;` などは文字に戻します | |
| `"array"` | 配列やリストの要素をつないで出します | `delimiter`（区切り。既定は `","`）、`valueMap`（要素の中の、出す項目名） |
| `"json"` | 値を JSON の形で出します | `multiline`（既定は true で、複数行にする）、`indent`（字下げ。既定はタブ） |
| `"rownum"` | 行の番号を出します。値は使いません。表示している順に 1 から数えます | |
| `"adaptable"` | 今の版では `"plaintext"` と同じです | |

`outputFormat` と `inputFormat` は、.NET の日時の書式（`yyyy/MM/dd` など）と同じ書き方です。
値が `DateTime` や `DateTimeOffset` のときは、`inputFormat` は要りません。

次の例は、`link`、`lookup`、`array`、`rownum` を使います。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FormattersExamples.cs#text)]

![No. の列に 1 から 3、サイトの列に青い下線のリンク、状態の列に受付・対応中・完了、タグの列に「新規 / 急ぎ」などが出た表](../images/features/formatters-text.png)

リンクをクリックしても、Gridulator はブラウザーを開きません。
代わりに、コントロール（WinForms / WPF / Avalonia の `GridControl`）の `LinkClicked` イベントが起きます。
イベントの 2 つ目の引数が URL の文字です。開くかどうかは、アプリで決めます。

### 図形で表す書式

| 名前 | 表示 | 主な `FormatterParams` |
|---|---|---|
| `"tickCross"` | true は緑のチェック、それ以外は赤いバツで出します。`"true"`、`"1"`、`1` も true とみなします | `allowEmpty`（true で、null と空の文字は何も出さない）、`allowTruthy`（true で、0 や空でない値をすべて true とみなす）、`trueValue`（この値だけを true とみなす）、`crossElement`（false でバツを出さない） |
| `"star"` | 数値を星の数で出します | `stars`（星の数。既定は 5） |
| `"progress"` | 数値を横棒の長さで出します | `min`（既定は 0）、`max`（既定は 100）、`color`（棒の色）、`legend`（true で値を棒の上に書く。文字ならその文字）、`legendColor`、`legendAlign`（`"left"`、`"center"`、`"right"`） |
| `"traffic"` | 数値を色の丸で出します。null は何も出しません | `min`（既定は 0）、`max`（既定は 100）、`color`（既定は小さい値から `"red"`、`"orange"`、`"green"`） |
| `"toggle"` | スイッチの形で出します。表示だけで、クリックしても値は変わりません | `onValue`（オンとみなす値。既定は true）、`onTruthy`（true で、0 や空でない値をオンとみなす）、`onColor`、`offColor` |
| `"color"` | 値を色として、セルを塗ります | |
| `"image"` | 値をファイルのパスか URL として、画像を出します | `urlPrefix`、`urlSuffix`（値の前後に付ける文字）、`width`、`height` |
| `"buttonTick"` | いつもチェックを出します。値は使いません | |
| `"buttonCross"` | いつもバツを出します。値は使いません | |
| `"handle"` | 3 本線の印を出します。値は使いません。行をつかむ列に使います（[行の移動](move-rows.md)） | |
| `"responsiveCollapse"` | 隠した列の一覧を開け閉めする丸いボタン（＋／－）を出します。値は使いません（[列の幅とレイアウト](layout.md#表の幅に入らない列を隠す)） | |
| `"rowSelection"` | 行を選ぶチェックボックスを出します。`TableOptions.SelectableRows = true` のとき、クリックで行を選べます | |

色は、`"red"` のような名前、`"#rrggbb"`、`"rgb(r, g, b)"` で書きます。
`progress` と `traffic` の `color` に色の配列を書くと、`min` から `max` までを配列の数で等分し、値の位置の色を使います。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FormattersExamples.cs#shapes)]

![進み具合の棒、評価の星、危険度の色の丸、稼働のスイッチ、色で塗ったセルが並んだ表](../images/features/formatters-shapes.png)

### 自分で書式を書く

`FormatterFunction` に、セルを受け取って表示の内容を返す関数を書きます。
関数の引数は、セル（`Cell`）と、`FormatterParams` の設定（`ParamBag`）です。
セルの値は `cell.Value`、同じ行のほかの値は `cell.Row.GetValue(項目名)` で読めます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FormattersExamples.cs#function)]

![在庫が 0 の行に、赤い太字で「品切れ」と出た表](../images/features/formatters-function.png)

関数は、HTML の文字ではなく、表示の内容を表す `CellContent` を返します。
文字を出すときは、`CellContent.FromText(文字)` か `TextContent` を使います。

| `TextContent` の設定 | 意味 |
|---|---|
| `Foreground` | 文字の色（`GridColor`） |
| `Bold` / `Italic` / `Underline` | 太字 / 斜体 / 下線 |
| `Wrap` | セルの幅で折り返す |
| `Url` | リンクにする。クリックで `LinkClicked` が起きます |
| `Background` | セルの背景の色。`CellContent` のどの種類にもあります |

色は `GridColor.Parse("#d32f2f")` や `GridColor.FromRgb(211, 47, 47)` で作ります。
図形を出したいときは、上の表の書式が返すものと同じ `CellContent` を返せます（`TickCrossContent`、`StarContent`、`ProgressContent` など。名前空間は `Gridulator.Rendering`）。

### 書式を名前で登録する

`FormatModule.Formatters` に関数を足すと、組み込みの書式と同じように、名前で使えます。
いくつもの列や表で同じ書式を使うときに便利です。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FormattersExamples.cs#register)]

値が `0.1234` の行と null の行を、この書式で出したときの文字です。

[!code-text[](output/formatters-register.txt)]

同じ名前で登録すると、組み込みの書式を置き換えます。

## 注意点

- HTML は使えません。HTML を返す書式（Tabulator の書式など）は、そのままでは動きません。`CellContent` を返すように書き直してください。
- 存在しない `Formatter` の名前を書いても、エラーにはなりません。`"plaintext"` と同じ表示になります。
  列を作るときに、`System.Diagnostics.Trace` で警告を書きます。Visual Studio のデバッガーの出力ウィンドウで見られます。
- `"textarea"` や複数行の `"json"` で折り返した文字と、`"image"` の画像に合わせて、その行が高くなります。ほかの行は普通の高さのままです。
  `TableOptions.RowHeight` を設定すると、どの行もその高さになり、入る分だけが見えます。
- `"image"` は、次のものから画像を読みます。PC の中のファイルのパス（相対パスは今のフォルダーから）、`file://` の URI、`http://` と `https://` の URL、base64 の `data:` URI。
  - `http://` と `https://` の画像は、裏でダウンロードします。終わるまでセルは空で、終わると画像が出ます。
  - 画像が読めないときは、パスや URL の文字を灰色で出します。
  - 画像は表ごとに 1 回だけ読みます。ファイルや URL の先の画像が変わっても、読み直しません。
- `"image"` の `width` と `height` は数（ピクセル）です。片方だけ書くと、もう片方は画像の縦横の比に合わせます。どちらも書かないと、画像そのままの大きさで出します。
  行は画像に合わせて高くなります。`TableOptions.RowHeight` を設定したときは、セルに入らない画像を、縦横の比を保ったまま小さくします。
- `"datetime"` の `outputFormat` の中の `a` は、午前・午後（.NET の `tt`）に置き換わります。`a` を文字として出したいときは、`'a'` のように `'` で囲んでください。
- `"datetime"` で、日時として読めない値は空になります（`invalidPlaceholder` を書かないとき）。
- `"rownum"` の番号は表示している順なので、並べ替えや絞り込みで変わります。
- 編集できるセルでは、クリックで編集が始まるため、リンクをクリックしても `LinkClicked` は起きません。
- `"handle"` は印を出すだけです。行をドラッグで動かすには、列に `RowHandle = true` も書きます（[行の移動](move-rows.md)）。
- 列の幅を値に合わせて決めるときは、書式を通した後の文字の幅で測ります。図形の書式は、決まった幅（星 1 つで 16 など）で測ります。
- 書式の関数は、描くたびに呼ばれます。重い処理は書かないでください。
- `FormatModule.Formatters` は、アプリ全体で 1 つです。表を作る前に登録してください。
