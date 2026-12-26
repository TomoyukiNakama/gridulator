# 列の定義

## できること

- 表に出す列を、`ColumnDefinition` で 1 つずつ決めます。
- 列ごとに、見出しの文字、値を取り出す項目、幅、文字のそろえ方、表示するかどうかなどを決められます。
- 入れ子になったデータ（プロパティの中のプロパティ）の値を、列に出せます。
- 見出しを 2 段以上に組んで、関係のある列をまとめられます（列グループ）。
- 列を書かずに、データから列を作らせることもできます。

## 最小のコード

`TableOptions.Columns` に、`ColumnDefinition` を表示する順に並べます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ColumnsExamples.cs#basic)]

`ColumnDefinition` の 1 つ目の引数は見出しの文字（`Title`）です。
2 つ目の引数は項目名（`Field`）です。項目名は、行のデータから値を取り出すときの名前です。

- データがクラスのときは、プロパティの名前を書きます。大文字と小文字が違っても見つかります。
- データが `Dictionary<string, object?>` のときは、キーを書きます。

## 結果の画像

![コード、商品名、分類、価格の 4 列の表。分類は中央にそろい、在庫の列は出ていない](../images/features/columns-basic.png)

`Visible = false` の在庫の列は出ていません。

## よく使う設定

### 列ごとの設定

| `ColumnDefinition` の設定 | 意味 | 既定値 |
|---|---|---|
| `Title` | 見出しの文字。null のときは `Field` を出します | なし |
| `Field` | 値を取り出す項目名 | なし |
| `Visible` | 列を表示するか | `true` |
| `Width` | 列の幅。数値は DIP（画面の拡大率が 100% のときの 1 ピクセルを 1 とする長さ）、`"20%"` のような文字は表の幅に対する割合です | なし（見出しと値に合わせる） |
| `MinWidth` | 列の幅の最小値 | `40` |
| `MaxWidth` | 列の幅の最大値 | なし |
| `HozAlign` | 値の横のそろえ方（`Left`、`Center`、`Right`） | `HorizontalAlign.Left` |
| `VertAlign` | 値の縦のそろえ方（`Top`、`Middle`、`Bottom`）。行が文字より高いときに効きます | `VerticalAlign.Middle` |
| `HeaderHozAlign` | 見出しの文字の横のそろえ方 | `HorizontalAlign.Left` |
| `Resizable` | 利用者が、見出しの右端をドラッグして幅を変えられるか | `true` |
| `Tag` | アプリが自由に使える値。表は使いません | なし |

幅の決まり方とドラッグでの幅の変更は、[列の幅とレイアウト](layout.md) で説明します。
並べ替え、書式、ツールチップなどの設定は、それぞれのページで説明します。

隠した列は、コードから表示できます。`GridTable` の `GetColumn` で列を探し、`Show` を呼びます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ColumnsExamples.cs#show)]

### 入れ子の項目

項目名を `.` で区切ると、プロパティの中のプロパティの値を出せます。
次の例では、`Customer` クラスの `Address` プロパティの中にある値を出します。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ColumnsExamples.cs#nested-data)]

[!code-csharp[](../../../../samples/Docs/Shared/Features/ColumnsExamples.cs#nested)]

![取引先、都道府県、市区町村の 3 列の表](../images/features/columns-nested.png)

辞書のデータでも同じように書けます。値が辞書の中の辞書にあるときも、`.` で区切ります。
途中の値が null のときは、セルは空になります。

区切りの文字は、`TableOptions.NestedFieldSeparator` で変えられます（既定値は `"."`）。
`null` にすると、項目名を区切りません。キーに `.` を含む辞書のデータを使うときは、`null` にしてください。

### 列グループ

`Field` を書かずに `Columns` に子の列を並べると、列グループになります。
列グループは、子の列の上に見出しを 1 段足して、子の列をまとめます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ColumnsExamples.cs#groups)]

![商品（コード、商品名）、分類、販売（価格、在庫）の 2 段の見出しの表](../images/features/columns-groups.png)

列グループの中に、さらに列グループを入れることもできます。見出しの段の数は、一番深い列に合わせて決まります。
グループに入っていない列（この例の分類）の見出しは、すべての段にまたがります。
列グループの見出しの文字は、ほかの見出しと同じく左にそろいます。変えたいときは、列グループに `HeaderHozAlign` を付けてください（この例の販売は中央にそろえています）。

### 行見出しの列

`TableOptions.RowHeader` に列の設定を渡すと、表の左端に**行見出し**の列を足します。行見出しの列は、列の見出しと同じ背景色で描きます。行番号を出す `"rownum"` の書式とよく組み合わせます（[セルの範囲選択](ranges.md#見出しで列や行を選ぶ) に例があります）。

- 行見出しの列はいつも先頭です。ドラッグで動かせず、ほかの列をその前に動かすこともできません。
- `GetColumns()` には含まれます。見分けるには `Column.IsRowHeader` を使います。
- [保存と復元](persistence.md) では保存しません。

### データから列を作る

`TableOptions.AutoColumns` を `true` にして `Columns` を空にすると、最初の行のデータから列を作ります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/ColumnsExamples.cs#auto)]

![Code、Name、Category、Price、Stock、Discontinued、ReleaseDate の列が並んだ表](../images/features/columns-auto.png)

作られる列は次のとおりです。

- クラスのときは、読み取れる public なプロパティが 1 つずつ列になります。辞書のときは、キーが 1 つずつ列になります。
- 見出しの文字と項目名は、どちらもプロパティの名前（またはキー）です。
- 数値の列は右にそろえ、数値として並べ替えます。
- `bool` の列は中央にそろえ、チェックとバツの印（[表示の書式](formatters.md) の `tickCross`）で出します。
- `DateTime` と `DateTimeOffset` の列は、日時として並べ替えます（`"datetime"`）。値は `2020-02-17` のように、時刻があるときは `2020-02-17 13:45:30` のように、値ごとに出します。`TimeSpan` の列は、長さで並べ替えます（`"number"`）。
- それ以外の列には、特別な設定をしません。

WPF と Avalonia の `ItemsSource`、WinForms の `DataSource` に表（`GridTable`）を作らずにデータを渡したときも、同じ方法で列を作ります。

## 注意点

- `AutoColumns` が働くのは、`Columns` が空のときだけです。`Columns` に 1 つでも列を書くと、列は作られません。
- `AutoColumns` で作った列は、見出しが英語のプロパティ名のままです。見出しや幅を決めたいときは、`Columns` を書いてください。
- `AutoColumns` で作った `DateTime` と `DateTimeOffset` の列の日付の形は、表示だけのものです。クリップボードへのコピーとダウンロード（CSV と JSON）は値そのものを使います（CSV とクリップボードには `2020-02-17T00:00:00.0000000` のような形で書きます）。`DateTimeOffset` は、時差を出さずに表示します。
  別の形で出したいときは、列を `Columns` に書き、`Formatter = "datetime"` を付けてください。書式を付けずに `Columns` に書いた `DateTime` の列は、`2020-02-17T00:00:00.0000000` のような形で表示されます。
- 列グループの見出しは、クリックしても並べ替えません。幅も、子の列の幅の合計で決まり、直接は変えられません。
- `Field` が同じ列を 2 つ書くと、`GetColumn` などで項目名から列を探すときは、前の列が見つかります。
