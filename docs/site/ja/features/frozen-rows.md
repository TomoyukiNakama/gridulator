# 行の固定

## できること

- 行を表の上に固定できます。固定した行は列の見出しのすぐ下に表示され、表を縦にスクロールしても、同じ位置に残ります。
- 固定した行も、横のスクロールでは列と一緒に動きます。値はいつも列の見出しの下にあります。
- データの中の合計の行や、注意の必要な商品など、大事な行をいつも見せておけます。

## 最小のコード

`TableOptions.FrozenRows` に、固定する行の数を書きます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FrozenRowsExamples.cs#basic)]

## 結果の画像

![商品の表。P-001 と P-002 の行が列の見出しのすぐ下に固定され、その下に線がある。ほかの行はその下にあり、縦のスクロールバーがある](../images/features/frozen-rows-basic.png)

先頭の 2 行（P-001 と P-002）が固定されています。固定した行の下には線が引かれます。
下にスクロールしても、この 2 行は動きません。線より下の行がスクロールします。

## よく使う設定

### オプション

| オプション | 意味 | 既定値 |
|---|---|---|
| `FrozenRows` | データを読み込んだとき、上からこの数の行を固定します。`0` なら固定しません | `0` |
| `FrozenRowsFunction` | `Row` を受け取り、固定する行なら `true` を返す関数 | `null` |
| `FrozenRowsValues` | `FrozenRowsField` の値がこのリストにある行を固定します | `null` |
| `FrozenRowsField` | `FrozenRowsValues` と比べるフィールド | `"id"` |

`FrozenRows`、`FrozenRowsFunction`、`FrozenRowsValues` のうち 2 つ以上を設定したときは、どれか 1 つが選んだ行を固定します。

### 関数で行を選ぶ

`FrozenRowsFunction` は、データを読み込んだときにすべての行について呼ばれます。後から追加した行についても呼ばれます。
次の例は、在庫切れの商品を固定します。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FrozenRowsExamples.cs#function)]

![商品の表。在庫が 0 の 5 つの商品（P-005、P-010、P-015、P-020、P-025）が列の見出しの下に固定されている。その下に P-001 からのほかの商品がある](../images/features/frozen-rows-function.png)

`table.FrozenRows.Rows` で調べた、固定した行です。

[!code-text[](output/frozen-rows-function.txt)]

### フィールドの値で行を選ぶ

`FrozenRowsValues` を使うと、`FrozenRowsField` の値がリストにある行を固定します。
`FrozenRowsFunction` と同じく、データを読み込んだときと、行を追加したときに調べます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FrozenRowsExamples.cs#values)]

固定した行は、リストの順ではなく、データの順に並びます。

[!code-text[](output/frozen-rows-values.txt)]

数値は、型が違っても値が同じなら一致します（例: `5` と `5L`）。
文字列と数値は一致しません（`"5"` は `5` と一致しません）。

### コードから固定する

`Row.Freeze()` で行を固定し、`Row.Unfreeze()` でスクロールする行に戻します。
行が固定されているかどうかは `Row.IsFrozen` で調べられます。

[!code-csharp[](../../../../samples/Docs/Shared/Features/FrozenRowsExamples.cs#freeze)]

[!code-text[](output/frozen-rows-freeze.txt)]

| メンバー | 意味 |
|---|---|
| `Row.Freeze()` | 行を固定します。すでに固定した行の下に加わります。固定済みの行では何もしません |
| `Row.Unfreeze()` | 行をスクロールする行に戻します。戻る位置は今の並べ替えで決まります。固定していない行では何もしません |
| `Row.IsFrozen` | 行が固定されていれば `true` |
| `GridTable.FrozenRows.Rows` | 固定した行。上から順に並びます |
| `GridTable.FrozenRows.HasFrozenRows` | 固定した行が 1 つ以上あれば `true` |

### ほかの機能との関係

- **位置**: 固定した行は、列の見出しの下にあります。上の集計行（[集計行](calculations.md) を見てください）があるときは、その下です。
- **並べ替え・絞り込み・ページ分け**: 固定した行は上に残ります。並べ替えで動かず、絞り込みで隠れず、どのページの行数にも数えません。
- **集計**: 固定した行も、絞り込みの条件に合えば、列の集計に含まれます。
- **クリックとキー**: 固定した行のセルも、ほかの行と同じようにクリック・選択・編集できます。矢印キーで、固定した行とスクロールする行の間を移動できます。
- **範囲の行の順番**: 矢印キー、`SelectableRowsRangeMode = "click"` での Shift キーを押しながらのクリック、`ClipboardPasteAction = "range"` の貼り付けは、どれも同じ順番を使います。固定した行を上から順に、その後にスクロールする行です。
  たとえば、固定した行からスクロールする行まで Shift キーを押しながらクリックすると、最初の行より下の固定した行と、クリックした行までのスクロールする行を選びます。固定した行から始めた貼り付けは、スクロールする行に続きます。
- **列の幅**: 値に合わせて列の幅を決めるときは、固定した行の値も測ります（[列の幅とレイアウト](layout.md)を参照）。

## 注意点

- `FrozenRows`（行の数）は、データを読み込んだときだけ使われます（表を作ったときと、`SetData`、`ReplaceData` のとき）。
  そのときの表示の順（並べ替えと絞り込みの後、今のページ）で先頭の行を固定します。後から追加した行は固定しません。
- データを読み込み直すと、固定した行はすべて解除されます。その後、オプションが新しい行に使われます。
  `Row.Freeze()` で固定した行は、もう一度は固定されません。
- `table.GetRows(RowRange.Display)` は、固定した行を含みません。
- 固定した行は縦にスクロールしません。固定した行が表より高いと、入りきらない行は表示されず、スクロールする行の場所もなくなります。
