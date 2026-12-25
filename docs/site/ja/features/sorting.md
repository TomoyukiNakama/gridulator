# 並べ替え

## できること

- 見出しをクリックして、その列で並べ替えます。もう一度クリックすると、逆の順になります。
- Shift キーか Ctrl キーを押しながら別の見出しをクリックすると、複数の列で並べ替えます。
- 表を作ったときの並び順を決められます。
- コードから並べ替えたり、並べ替えをやめたりできます。
- 列ごとに、並べ替え方（数値、文字、日付など）や、自分で書いた比べ方を使えます。

並べ替えは、何も設定しなくても使えます。

## 最小のコード

表を作ったときの並び順は、`InitialSort` で決めます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/SortingExamples.cs#initial)]

`SortSpec` の 1 つ目は列の項目名（`ColumnDefinition` の 2 つ目の引数）、2 つ目は向きです。
`SortDirection.Asc` は小さい順（昇順）、`SortDirection.Desc` は大きい順（降順）です。

複数の列を書くときは、**後に書いた列ほど優先されます**。
この例では、まず分類で並べ、分類が同じ行を価格で並べます。

## 結果の画像

![分類の昇順、同じ分類の中は価格の高い順に並べた表](../images/features/sorting-initial.png)

並べ替えている列の見出しには、向きを表す三角が出ます。

## よく使う設定

### コードから並べ替える

並べ替えの操作は、`GridTable` の `Sort` にあります。

[!code-csharp[](../../../../samples/Docs/Shared/Features/SortingExamples.cs#code)]

| メソッド | 意味 |
|---|---|
| `SetSort(項目名, 向き)` | 1 つの列で並べ替えます。それまでの並べ替えは消えます |
| `SetSort(SortSpec の並び)` | 複数の列で並べ替えます。後のものほど優先されます |
| `GetSorters()` | 今の並べ替えを返します。後のものほど優先されます |
| `ClearSort()` | 並べ替えをやめて、データの元の順に戻します |

### 並べ替えたことを知る

並べ替えるたびに、`DataSorted` イベントが起きます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/SortingExamples.cs#event)]

上の 2 つのコードを動かしたときの出力です。
`ClearSort()` の後も、並べ替えなしの状態でイベントが起きます。

[!code-text[](output/sorting-code.txt)]

### 列ごとの設定

[!code-csharp[](../../../../samples/Docs/Shared/Features/SortingExamples.cs#columns)]

| `ColumnDefinition` の設定 | 意味 | 既定値 |
|---|---|---|
| `HeaderSort` | 見出しのクリックで並べ替えるか | `true` |
| `HeaderSortStartingDir` | 最初のクリックの向き | `SortDirection.Asc` |
| `HeaderSortTristate` | 3 回目のクリックで並べ替えをやめるか | `false` |
| `Sorter` | 並べ替え方の名前（下の表） | なし（最初の行の値から決める） |
| `SorterParams` | 並べ替え方に渡す設定 | なし |
| `SorterFunction` | 自分で書いた比べ方。`Sorter` より優先されます | なし |

![列ごとの並べ替えを設定した表。コードの列には三角が出ない](../images/features/sorting-columns.png)

`HeaderSort = false` にしても、コードからは並べ替えられます。

`Sorter` に使える名前です。

| 名前 | 並べ方 | 主な `SorterParams` |
|---|---|---|
| `"number"` | 数値として | `thousandSeparator`、`decimalSeparator`（文字の数値の区切り） |
| `"string"` | 文字として。大文字と小文字は区別しません | `locale`（並べ方の言語） |
| `"alphanum"` | 文字と数字の混ざった値を、数字の部分は数値として（`A2` が `A10` より前） | |
| `"boolean"` | true と false | |
| `"exists"` | 値があるかないか | |
| `"date"` | 日付 | `format`（文字の日付の形。既定は `dd/MM/yyyy`） |
| `"time"` | 時刻 | `format`（既定は `HH:mm`） |
| `"datetime"` | 日時 | `format`（既定は `dd/MM/yyyy HH:mm:ss`。`"iso"` も使えます） |
| `"array"` | 配列 | |

`Sorter` を書かないときは、最初の行の値から並べ替え方を決めます。
数値なら `"number"`、true や false なら `"boolean"`、それ以外は `"string"` か `"alphanum"` です。
値が `DateTime` や `DateTimeOffset` のときは `"datetime"`、`TimeSpan` のときは `"number"` になります。
そのため、日時の列は `Sorter` を書かなくても正しく並べ替えられます。
日時を文字で持っているときは、`Sorter = "datetime"`（または `"date"`）を書き、`format` に文字の形を書いてください。

### 値のない行の位置

値のない行（null や空の文字）は、昇順では先頭に、降順では末尾に来ます。
`SorterParams` の `alignEmptyValues` で変えられます。

- `"top"`: 向きにかかわらず先頭に置きます。
- `"bottom"`: 向きにかかわらず末尾に置きます。

### 自分で比べ方を書く

`SorterFunction` には、2 つの値を比べる関数を書きます。
`a` が前なら負の数、`b` が前なら正の数、同じなら 0 を返します。
昇順として書きます。降順のときは、Gridulator が逆にします。

[!code-csharp[](../../../../samples/Docs/Shared/Features/SortingExamples.cs#function)]

![分類を決めた順に並べた表](../images/features/sorting-function.png)

### 表全体の設定

| `TableOptions` の設定 | 意味 | 既定値 |
|---|---|---|
| `InitialSort` | 表を作ったときの並べ替え | なし |
| `ColumnHeaderSortMulti` | Shift キーか Ctrl キーを押しながらのクリックで、複数の列で並べ替えるか | `true` |
| `SortOrderReverse` | 複数の列の優先順を逆にする（先に書いたものほど優先） | `false` |

## 注意点

- 複数の列で並べ替えるとき、`InitialSort`、`SetSort`、`GetSorters` はどれも**後のものほど優先**です。
- 存在しない `Sorter` の名前を書いても、例外は起きません。`Sorter` を書かないときと同じように並べ替えます（先頭の行の値から並べ方を選びます）。
  列を作るときに、`System.Diagnostics.Trace` で警告を書きます。Visual Studio のデバッガーの出力ウィンドウで見られます。
- 並べ替えた後に行の値が変わっても、並べ替えはやり直しません。行は今の位置のまま描き直されます。
- 並べ替えは、表の中の行の順を変えるだけです。`ItemsSource` や `DataSource` のコレクションの順は変わりません。
- 見出しのクリックで並べ替えるのは、列の幅を変える所（見出しの右端）以外をクリックしたときです。
