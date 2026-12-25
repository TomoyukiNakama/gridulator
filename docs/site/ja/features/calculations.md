# 集計行

## できること

- 列の値の合計、平均、最大などを、集計行（集計の結果を出す行）に出します。
- 集計行は、表の上（見出しのすぐ下）と表の下に出せます。どちらも、縦にスクロールしても動きません。
- 集計の方法を、関数で自分で書けます。
- グループ化した表では、グループごとにも集計します。
- 絞り込みや編集で値が変わると、計算し直します。

## 最小のコード

列（`ColumnDefinition`）の `TopCalc` に書くと上の集計行に、`BottomCalc` に書くと下の集計行に出ます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/CalculationsExamples.cs#basic)]

## 結果の画像

![上に価格の平均、下に商品の数、価格の最大、在庫の合計を出した表](../images/features/calculations-basic.png)

集計を書いていない列の欄は、空になります。

## よく使う設定

### 組み込みの集計

`TopCalc` と `BottomCalc` には、次の名前を書けます。

| 名前 | 結果 |
|---|---|
| `"avg"` | 平均。小数 2 桁に丸めた文字を返します |
| `"max"` | 最大 |
| `"min"` | 最小 |
| `"sum"` | 合計 |
| `"count"` | 値のある行の数（`null` と空の文字は数えません） |
| `"unique"` | 違う値の数 |
| `"concat"` | 値をつなげた文字 |

`"avg"`、`"max"`、`"min"`、`"sum"` は、値を数値として計算します。**値が `null` の行は 0 として計算します。**
値が 100、250、250、`null` の 4 行のときの結果です。

[!code-text[](output/calculations-builtin.txt)]

平均は 600 ÷ 4、最小は `null` を 0 とした結果です。
値のない行を除いて計算したいときは、下の「自分で集計の関数を書く」の方法を使ってください。

`TopCalcParams`、`BottomCalcParams` の `precision` で、小数の桁数を決められます。

| 名前 | `precision` の既定値 | `precision` を書いたとき |
|---|---|---|
| `"avg"` | 2 | その桁で丸めます。0 なら整数です |
| `"max"`、`"min"`、`"sum"` | なし（丸めない） | その桁数の文字にします（例: 1 なら `468.0`） |

下の「名前を付けて登録する」の例で、平均を整数に丸めています。

### 自分で集計の関数を書く

`TopCalcFunction`、`BottomCalcFunction` には、集計の関数を書きます。
名前（`TopCalc`、`BottomCalc`）より優先されます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/CalculationsExamples.cs#function)]

![価格の合計を円の形で、在庫が 0 の商品の数を出した表](../images/features/calculations-function.png)

| `CalcFunc` の引数 | 意味 |
|---|---|
| `values` | 集計する行の、この列の値 |
| `data` | 集計する行のデータ |
| `parameters` | `TopCalcParams`、`BottomCalcParams` に書いた設定 |

返した値は、そのまま文字にして集計行に出ます。

### 名前を付けて登録する

よく使う関数には名前を付けて、`ColumnCalcsModule.Calculations` に登録できます（`ColumnCalcsModule` は `Gridulator.Modules` 名前空間にあります）。
登録した名前は、組み込みの集計と同じように、`TopCalc`、`BottomCalc` に書けます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/CalculationsExamples.cs#register)]

[!code-csharp[](../../../../samples/Docs/Shared/Features/CalculationsExamples.cs#params)]

上のコードを動かしたときの、下の集計行の値です。

[!code-text[](output/calculations-params.txt)]

`Calculations` は、アプリ全体で 1 つです。登録した名前は、すべての表で使えます。
組み込みの名前と同じ名前で登録すると、組み込みの集計を置き換えます。

### グループごとの集計

[グループ化](grouping.md)した表では、グループの中にも集計行を出します。
グループの集計は、そのグループの行だけで計算します。

[!code-csharp[](../../../../samples/Docs/Shared/Features/CalculationsExamples.cs#group)]

![分類ごとに、グループの最後に在庫の合計を出した表](../images/features/calculations-group.png)

`TopCalc` の集計行はグループの見出しのすぐ下に、`BottomCalc` の集計行はグループの最後に出ます。

集計行をどこに出すかは、`ColumnCalcs` で決めます。

| `ColumnCalcsMode` | 表の上と下 | グループの中 |
|---|---|---|
| `Both`（既定） | 出す | 出す |
| `Table` | 出す | 出さない |
| `Group` | グループ化していないときだけ出す。`SetGroupBy()` でグループ化をやめると、また出ます | 出す |
| `None` | 出さない | 出さない |

### 集計の値をコードから読む

[!code-csharp[](../../../../samples/Docs/Shared/Features/CalculationsExamples.cs#read)]

上のコードを動かしたときの出力です。

[!code-text[](output/calculations-read.txt)]

| メンバー | 意味 |
|---|---|
| `Calcs.TopRow`、`Calcs.BottomRow` | 表の上と下の集計行（`CalcRow`）。なければ `null` |
| `GroupRow.TopCalc`、`GroupRow.BottomCalc` | グループの集計行。なければ `null` |
| `CalcRow.GetValue(列)` | その列の集計の値。集計がなければ `null` |
| `CalcRow.Values` | 列と値の組 |
| `Calcs.Recalculate()` | 集計を計算し直します |

### 列の設定

| `ColumnDefinition` の設定 | 意味 | 既定値 |
|---|---|---|
| `TopCalc` | 上の集計行の集計の名前 | なし |
| `TopCalcFunction` | 上の集計行の集計の関数。`TopCalc` より優先されます | なし |
| `TopCalcParams` | 上の集計行の集計に渡す設定 | なし |
| `BottomCalc` | 下の集計行の集計の名前 | なし |
| `BottomCalcFunction` | 下の集計行の集計の関数。`BottomCalc` より優先されます | なし |
| `BottomCalcParams` | 下の集計行の集計に渡す設定 | なし |

集計行の背景の色は、`GridTable.Theme` の `CalcBackground` で変えられます。

## 注意点

- 表の上と下の集計は、絞り込んだ後に残っているすべての行で計算します。ページ分けしているときも、今のページだけでなく、すべてのページの行で計算します。
- 値は、編集したとき、`UpdateRow` などで変えたとき、データの項目のプロパティが変わったときに計算し直します。
- 集計行の値には、列の `Formatter` を使いません。値をそのまま文字にして出します。形を整えたいときは、集計の関数で文字にして返してください。
- 列の幅は、集計行の文字を考えずに決まります。集計の文字が切れるときは、列の `Width` を広げてください。
- 存在しない集計の名前を書くと、その欄は空になります。例外は起きません。
- 何段にもグループ化したときは、一番内側のグループにだけ集計行が出ます。
- 閉じたグループの集計行は出ません。
- [ツリー表示](data-tree.md)の子の行は、集計に入りません。
